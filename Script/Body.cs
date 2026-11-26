using Godot;
using System.Collections.Generic;

// A simple person made of capsules, spheres and boxes, standing on its origin and facing -Z.
// Children are smaller with bigger heads. Animate() swings the arms and legs as it walks;
// Wave() raises the right arm. Indoors a body can sit on the floor (and eat) or lie down; lying,
// the caller turns the whole body.
public partial class Body : Node3D
{
    public struct Look
    {
        public float Height;          // metres
        public float HeadScale;       // 1 for adults, bigger for children
        public Color Skin, Shirt, Pants, Hair;
        public bool LongHair;
        public bool Skirt;
        public bool Belly;            // expecting a baby
    }

    static readonly Dictionary<Color, StandardMaterial3D> Materials = new();

    public enum Pose { Stand, Sit, Lie }

    public Look Current { get; private set; }
    public Pose CurrentPose = Pose.Stand;
    public bool Eating;
    public float LegLength { get; private set; }

    Node3D root, legL, legR, armL, armR;
    MeshInstance3D belly;
    float phase;
    float swing;
    float waveAmount;
    bool waving;

    public static StandardMaterial3D Material(Color c)
    {
        if (!Materials.TryGetValue(c, out var m))
        {
            m = new StandardMaterial3D
            {
                AlbedoColor = c, Roughness = 1f,
                // Flat bands of light and shade, no shine: reads as pixel art at low resolution.
                DiffuseMode = BaseMaterial3D.DiffuseModeEnum.Toon, SpecularMode = BaseMaterial3D.SpecularModeEnum.Disabled
            };
            Materials[c] = m;
        }
        return m;
    }

    // Height of a person by age (years): newborn 0.5 m, grown woman 1.62 m, grown man 1.74 m.
    public static float HeightForAge(float age, bool male)
    {
        float adult = male ? 1.74f : 1.62f;
        if (age < 1f) return Mathf.Lerp(0.5f, 0.75f, age);
        if (age < 3f) return Mathf.Lerp(0.75f, 0.95f, (age - 1f) / 2f);
        if (age < 12f) return Mathf.Lerp(0.95f, 1.5f, (age - 3f) / 9f);
        return Mathf.Lerp(1.5f, adult, Mathf.Clamp((age - 12f) / 6f, 0f, 1f));
    }

    public static float HeadScaleForAge(float age) => Mathf.Lerp(1.7f, 1f, Mathf.Clamp(age / 14f, 0f, 1f));

    public void Build(Look look)
    {
        Current = look;
        root?.QueueFree();
        root = new Node3D { Name = "Root" };
        AddChild(root);

        float H = look.Height;
        float hs = look.HeadScale;
        // A big-headed child keeps its height: the body shrinks to make room for the head.
        float headR = 0.062f * H * hs;
        float bodyH = H - headR * 2f - 0.02f * H;
        float legLen = bodyH * 0.55f;
        LegLength = legLen;
        float torsoLen = bodyH * 0.42f;
        float shoulderY = legLen + torsoLen;
        float torsoW = 0.23f * H * Mathf.Lerp(1f, 1.15f, hs - 1f);
        float torsoD = 0.13f * H;
        float limbR = 0.035f * H;

        var skin = Material(look.Skin);
        var shirt = Material(look.Shirt);
        var pants = Material(look.Pants);
        var hair = Material(look.Hair);

        // Torso.
        Add(root, new CapsuleMesh { Radius = torsoW * 0.5f, Height = torsoLen + torsoW * 0.3f, RadialSegments = 12 }, shirt,
            new Vector3(0f, legLen + torsoLen * 0.5f, 0f), new Vector3(1f, 1f, torsoD / torsoW));
        if (look.Skirt)
            Add(root, new CylinderMesh { TopRadius = torsoW * 0.45f, BottomRadius = torsoW * 0.8f, Height = legLen * 0.6f, RadialSegments = 14 }, pants,
                new Vector3(0f, legLen * 0.72f, 0f));
        belly = Add(root, new SphereMesh { Radius = torsoW * 0.42f, Height = torsoW * 0.84f }, shirt,
            new Vector3(0f, legLen + torsoLen * 0.25f, -torsoD * 0.45f));
        belly.Visible = look.Belly;

        // Head, face and hair.
        float headY = shoulderY + 0.02f * H + headR;
        Add(root, new SphereMesh { Radius = headR, Height = headR * 2f, RadialSegments = 16, Rings = 8 }, skin, new Vector3(0f, headY, 0f));
        var eye = Material(new Color(0.08f, 0.06f, 0.05f));
        foreach (float side in new[] { -1f, 1f })
            Add(root, new SphereMesh { Radius = headR * 0.12f, Height = headR * 0.24f }, eye,
                new Vector3(side * headR * 0.38f, headY + headR * 0.1f, -headR * 0.9f));
        Add(root, new SphereMesh { Radius = headR * 1.08f, Height = headR * 1.5f, RadialSegments = 16, Rings = 8 }, hair,
            new Vector3(0f, headY + headR * 0.32f, headR * 0.12f));
        if (look.LongHair)
            Add(root, new BoxMesh { Size = new Vector3(headR * 1.9f, headR * 2.4f, headR * 0.6f) }, hair,
                new Vector3(0f, headY - headR * 0.7f, headR * 0.75f));

        // Legs and arms hang from pivots at the hips and shoulders.
        legL = Limb(new Vector3(-torsoW * 0.25f, legLen, 0f), legLen, limbR * 1.15f, pants, skin, true);
        legR = Limb(new Vector3(torsoW * 0.25f, legLen, 0f), legLen, limbR * 1.15f, pants, skin, true);
        float armLen = bodyH * 0.42f;
        armL = Limb(new Vector3(-torsoW * 0.5f - limbR, shoulderY - limbR, 0f), armLen, limbR, shirt, skin, false);
        armR = Limb(new Vector3(torsoW * 0.5f + limbR, shoulderY - limbR, 0f), armLen, limbR, shirt, skin, false);
    }

    public void SetBelly(bool visible)
    {
        if (belly != null)
            belly.Visible = visible;
    }

    public void Wave(bool on) => waving = on;

    // Walks at speed (m/s); standing still the limbs settle back.
    public void Animate(float speed, float dt)
    {
        if (root == null)
            return;
        if (CurrentPose != Pose.Stand)
        {
            HoldStill(dt);
            return;
        }
        float stride = Mathf.Max(Current.Height * 0.9f, 0.4f);
        phase += dt * speed / stride * Mathf.Pi;
        float target = Mathf.Clamp(speed / 3f, 0f, 1f) * 0.65f;
        swing = Mathf.Lerp(swing, target, 1f - Mathf.Exp(-8f * dt));
        float s = Mathf.Sin(phase) * swing;

        legL.Rotation = new Vector3(s, 0f, 0f);
        legR.Rotation = new Vector3(-s, 0f, 0f);
        armL.Rotation = new Vector3(-s * 0.8f, 0f, -0.06f);

        waveAmount = Mathf.Lerp(waveAmount, waving ? 1f : 0f, 1f - Mathf.Exp(-6f * dt));
        float wave = Mathf.Sin(Time.GetTicksMsec() * 0.012f) * 0.35f;
        armR.Rotation = new Vector3(Mathf.Lerp(s * 0.8f, 0f, waveAmount), 0f, Mathf.Lerp(0.06f, 2.6f + wave, waveAmount));

        root.Position = new Vector3(0f, Mathf.Abs(Mathf.Sin(phase)) * swing * 0.05f * Current.Height, 0f);
    }

    // Sitting on the floor with legs forward, the right hand going to the mouth while eating;
    // lying with everything straight.
    void HoldStill(float dt)
    {
        float t = Time.GetTicksMsec() * 0.001f;
        if (CurrentPose == Pose.Sit)
        {
            legL.Rotation = new Vector3(1.45f, 0f, -0.12f);
            legR.Rotation = new Vector3(1.45f, 0f, 0.12f);
            armL.Rotation = new Vector3(0.7f, 0f, -0.1f);
            float lift = Eating ? Mathf.Max(0f, Mathf.Sin(t * 2.6f + Current.Height * 7f)) : 0f;
            armR.Rotation = new Vector3(Mathf.Lerp(0.7f, 2.4f, lift), 0f, 0.1f);
            root.Position = new Vector3(0f, -LegLength * 0.88f, 0f);
        }
        else
        {
            legL.Rotation = legR.Rotation = Vector3.Zero;
            armL.Rotation = new Vector3(0f, 0f, -0.08f);
            armR.Rotation = new Vector3(0f, 0f, 0.08f);
            // Breathing.
            root.Position = new Vector3(0f, Mathf.Sin(t * 1.4f + Current.Height * 5f) * 0.006f, 0f);
        }
    }

    Node3D Limb(Vector3 pivot, float length, float radius, Material cloth, Material end, bool foot)
    {
        var node = new Node3D { Position = pivot };
        root.AddChild(node);
        Add(node, new CapsuleMesh { Radius = radius, Height = length, RadialSegments = 10 }, cloth, new Vector3(0f, -length * 0.5f, 0f));
        if (foot)
            Add(node, new BoxMesh { Size = new Vector3(radius * 2.2f, radius * 1.2f, radius * 3.6f) }, Material(new Color(0.22f, 0.15f, 0.1f)),
                new Vector3(0f, -length + radius * 0.6f, -radius * 0.9f));
        else
            Add(node, new SphereMesh { Radius = radius * 1.1f, Height = radius * 2.2f }, end, new Vector3(0f, -length, 0f));
        return node;
    }

    static MeshInstance3D Add(Node3D parent, Mesh mesh, Material material, Vector3 position, Vector3? scale = null)
    {
        var m = new MeshInstance3D { Mesh = mesh, Position = position, Scale = scale ?? Vector3.One, MaterialOverride = material };
        parent.AddChild(m);
        return m;
    }
}
