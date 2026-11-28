using Godot;
using System.Collections.Generic;
using System.Linq;

// Inside the family's house, the only way the house is ever seen. Three moments of each day:
//   Morning  before dawn the man gets up from the sleeping platform; his wife is already at the
//            hearth, the little ones still asleep
//   Supper   everyone sits on the mat round the low tray and eats
//   Night    all asleep on the platform, the fire burning low
// The rice jars by the wall show how much food the family has, the woodpile by the hearth how
// much warmth. The room is built away from the valley, under the world, with its own camera spot.
public partial class HouseInterior : Node3D
{
    public enum Moment { Morning, Supper, Night }

    static readonly Vector3 Origin = new(0f, -300f, 0f);
    static readonly Vector3 TrayCentre = new(0.4f, 0f, 0.3f);
    static readonly float[] SleepSlots = { -2.1f, -1.1f, -0.1f, 0.9f };
    const float PlatformTop = 0.46f;

    class Actor
    {
        public string Who;
        public Node3D Pivot;
        public Body Body;
        public Vector3 SpeechAt;
    }

    public Moment Current { get; private set; }

    Node3D camera;                                       // where the pixel eye sits indoors
    OmniLight3D fireLight, lampLight, moonLight;
    CpuParticles3D fire;
    StandardMaterial3D windowMat, flameMat;
    Node3D woodpile, jars, supperDishes, lamp, actorsRoot;
    readonly List<Actor> cast = new();
    readonly List<Node3D> blankets = new();
    Actor man;
    Transform3D manLying, manStanding;
    float clock;
    float hour;

    public void Build()
    {
        Position = Origin;
        Visible = false;

        // Plain colours, or the pictures from Art/room_*.png where they exist (ComfyUI_Prompts.md
        // section 10): textures on the timber, stones and mats, a painting over each wall and the floor.
        var floor = Body.Material(new Color(0.42f, 0.28f, 0.17f));
        var wall = Body.Material(new Color(0.62f, 0.48f, 0.32f));
        var beam = Surface(new Color(0.3f, 0.19f, 0.11f), "room_wood", 1.5f);
        var stone = Surface(new Color(0.45f, 0.44f, 0.43f), "room_stone", 1.2f);
        var straw = Surface(new Color(0.78f, 0.66f, 0.42f), "room_mat", 1.2f);

        // Room 9 x 7 m, 3.2 m high: floor, walls, ceiling and beams.
        Box(new Vector3(9f, 0.1f, 7f), new Vector3(0f, -0.05f, 0f), floor);
        Box(new Vector3(9f, 0.1f, 7f), new Vector3(0f, 3.25f, 0f), beam);
        Box(new Vector3(9f, 3.2f, 0.1f), new Vector3(0f, 1.6f, -3.55f), wall);
        Box(new Vector3(9f, 3.2f, 0.1f), new Vector3(0f, 1.6f, 3.55f), wall);
        Box(new Vector3(0.1f, 3.2f, 7f), new Vector3(-4.55f, 1.6f, 0f), wall);
        Box(new Vector3(0.1f, 3.2f, 7f), new Vector3(4.55f, 1.6f, 0f), wall);
        for (int i = -1; i <= 1; i++)
            Box(new Vector3(9f, 0.22f, 0.22f), new Vector3(0f, 3.0f, i * 2.2f), beam);
        foreach (float x in new[] { -4.4f, 4.4f })
            foreach (float z in new[] { -3.4f, 3.4f })
                Box(new Vector3(0.24f, 3.2f, 0.24f), new Vector3(x, 1.6f, z), beam);
        // The paintings, a few millimetres inside the walls and over the floor. The back wall's
        // picture is used for the front wall too, the side wall's for both sides.
        Painting("room_wall_back", new Vector2(9f, 3.2f), new Vector3(0f, 1.6f, -3.494f), 0f);
        Painting("room_wall_back", new Vector2(9f, 3.2f), new Vector3(0f, 1.6f, 3.494f), Mathf.Pi);
        Painting("room_wall_side", new Vector2(7f, 3.2f), new Vector3(-4.494f, 1.6f, 0f), Mathf.Pi * 0.5f);
        Painting("room_wall_side", new Vector2(7f, 3.2f), new Vector3(4.494f, 1.6f, 0f), -Mathf.Pi * 0.5f);
        Painting("room_floor", new Vector2(9f, 7f), new Vector3(0f, 0.004f, 0f), 0f, floor: true);

        // Sleeping platform with straw mat and pillows.
        Box(new Vector3(2.2f, 0.45f, 4.2f), new Vector3(-3.2f, 0.225f, -0.6f), beam);
        Box(new Vector3(2.1f, 0.03f, 4.1f), new Vector3(-3.2f, 0.455f, -0.6f), straw);
        foreach (float z in SleepSlots)
            Box(new Vector3(0.35f, 0.12f, 0.6f), new Vector3(-4.05f, 0.53f, z), Body.Material(new Color(0.9f, 0.88f, 0.8f)));

        // Window on the back wall, door on the right.
        windowMat = new StandardMaterial3D { AlbedoColor = Colors.Black, EmissionEnabled = true, Emission = new Color(0.5f, 0.55f, 0.8f), EmissionEnergyMultiplier = 1f };
        Box(new Vector3(1.4f, 1f, 0.05f), new Vector3(-1.0f, 1.75f, -3.48f), windowMat);
        // The view out (painted in greys): it glows in the window's colour of the moment.
        if (ArtLibrary.RoomPainting("room_window", 512) is Texture2D view)
        {
            windowMat.EmissionTexture = view;
            windowMat.EmissionOperator = BaseMaterial3D.EmissionOperatorEnum.Multiply;   // tinted, not added
            windowMat.TextureFilter = BaseMaterial3D.TextureFilterEnum.LinearWithMipmaps;
            AddChild(new MeshInstance3D { Mesh = new QuadMesh { Size = new Vector2(1.4f, 1f) }, Position = new Vector3(-1.0f, 1.75f, -3.45f), MaterialOverride = windowMat });
        }
        Box(new Vector3(0.06f, 1f, 0.08f), new Vector3(-1.0f, 1.75f, -3.45f), beam);
        Box(new Vector3(1.4f, 0.06f, 0.08f), new Vector3(-1.0f, 1.75f, -3.45f), beam);
        Box(new Vector3(0.08f, 2.1f, 1.1f), new Vector3(4.47f, 1.05f, 1.6f), Body.Material(new Color(0.25f, 0.15f, 0.09f)));

        // Altar shelf on the back wall: a red box, incense, a little glow.
        Box(new Vector3(1.1f, 0.08f, 0.4f), new Vector3(0.9f, 1.9f, -3.3f), beam);
        Box(new Vector3(0.5f, 0.35f, 0.25f), new Vector3(0.9f, 2.12f, -3.35f), Body.Material(new Color(0.7f, 0.15f, 0.12f)));
        var incense = new StandardMaterial3D { AlbedoColor = new Color(1f, 0.5f, 0.2f), EmissionEnabled = true, Emission = new Color(1f, 0.4f, 0.1f), EmissionEnergyMultiplier = 2f };
        for (int i = -1; i <= 1; i++)
            Box(new Vector3(0.015f, 0.25f, 0.015f), new Vector3(1.3f + i * 0.04f, 2.06f, -3.25f), incense);

        // Things hung on the walls, where there are pictures of them: the altar's backdrop, corn
        // drying in the smoke over the hearth, tools in the corner by the platform, herbs over it
        // and the spare basket past it.
        Piece("room_altar", 1.0f, new Vector3(0.9f, 2.4f, -3.48f), 0f);
        Piece("room_corn", 1.0f, new Vector3(2.9f, 2.3f, -3.48f), 0f);
        Piece("room_tools", 1.3f, new Vector3(-3.5f, 1.65f, -3.48f), 0f);
        Piece("room_herbs", 0.6f, new Vector3(-4.48f, 2.3f, -1.0f), Mathf.Pi * 0.5f);
        Piece("room_basket", 0.75f, new Vector3(-4.48f, 1.4f, 2.4f), Mathf.Pi * 0.5f);

        // Hearth in the back right corner: stones, a pot, a fire that flickers.
        AddChild(new MeshInstance3D { Mesh = new CylinderMesh { TopRadius = 0.65f, BottomRadius = 0.7f, Height = 0.3f }, MaterialOverride = stone, Position = new Vector3(2.9f, 0.15f, -2.5f) });
        AddChild(new MeshInstance3D { Mesh = new SphereMesh { Radius = 0.32f, Height = 0.5f }, MaterialOverride = Body.Material(new Color(0.12f, 0.11f, 0.1f)), Position = new Vector3(2.9f, 0.85f, -2.5f) });
        foreach (float a in new[] { 0.3f, 2.4f, 4.4f })
            AddChild(new MeshInstance3D
            {
                Mesh = new CylinderMesh { TopRadius = 0.03f, BottomRadius = 0.03f, Height = 1.2f }, MaterialOverride = beam,
                Position = new Vector3(2.9f + Mathf.Cos(a) * 0.4f, 0.6f, -2.5f + Mathf.Sin(a) * 0.4f),
                Rotation = new Vector3(Mathf.Sin(a) * -0.3f, 0f, Mathf.Cos(a) * 0.3f)
            });
        flameMat = new StandardMaterial3D { AlbedoColor = new Color(1f, 0.6f, 0.2f, 0.85f), Transparency = BaseMaterial3D.TransparencyEnum.Alpha, ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, VertexColorUseAsAlbedo = true };
        fire = new CpuParticles3D
        {
            Position = new Vector3(2.9f, 0.35f, -2.5f), Amount = 28, Lifetime = 0.7f, Direction = Vector3.Up, Spread = 20f,
            InitialVelocityMin = 0.5f, InitialVelocityMax = 1.0f, Gravity = new Vector3(0f, 0.8f, 0f),
            EmissionShape = CpuParticles3D.EmissionShapeEnum.Sphere, EmissionSphereRadius = 0.18f,
            ScaleAmountMin = 0.7f, ScaleAmountMax = 1.3f, Mesh = new SphereMesh { Radius = 0.09f, Height = 0.18f, RadialSegments = 6, Rings = 3 },
            MaterialOverride = flameMat,
            ColorRamp = new Gradient { Colors = new[] { new Color(1f, 0.9f, 0.4f), new Color(1f, 0.35f, 0.1f, 0f) }, Offsets = new[] { 0f, 1f } }
        };
        AddChild(fire);
        fireLight = new OmniLight3D { Position = new Vector3(2.7f, 1.0f, -2.2f), OmniRange = 9f, LightColor = new Color(1f, 0.6f, 0.3f), LightEnergy = 1.6f, ShadowEnabled = true };
        AddChild(fireLight);

        // Woodpile (warmth) by the hearth, rice jars (food) along the back wall.
        woodpile = new Node3D { Position = new Vector3(4.05f, 0f, -1.4f) };
        AddChild(woodpile);
        for (int row = 0; row < 4; row++)
            for (int i = 0; i < 4; i++)
                woodpile.AddChild(new MeshInstance3D
                {
                    Mesh = new CylinderMesh { TopRadius = 0.11f, BottomRadius = 0.11f, Height = 0.7f, RadialSegments = 7 },
                    MaterialOverride = Body.Material(new Color(0.46f + 0.03f * i, 0.3f, 0.17f)),
                    Position = new Vector3(0f, 0.11f + row * 0.21f, i * 0.23f), Rotation = new Vector3(0f, 0f, Mathf.Pi * 0.5f)
                });
        jars = new Node3D();
        AddChild(jars);
        for (int i = 0; i < 5; i++)
        {
            var jar = new Node3D { Position = new Vector3(-i * 0.5f, 0f, 0f) };
            jar.AddChild(new MeshInstance3D { Mesh = new SphereMesh { Radius = 0.22f, Height = 0.5f }, MaterialOverride = Body.Material(new Color(0.55f, 0.32f, 0.2f)), Position = new Vector3(0f, 0.25f, 0f) });
            jar.AddChild(new MeshInstance3D { Mesh = new CylinderMesh { TopRadius = 0.1f, BottomRadius = 0.12f, Height = 0.12f }, MaterialOverride = Body.Material(new Color(0.5f, 0.3f, 0.18f)), Position = new Vector3(0f, 0.52f, 0f) });
            jars.AddChild(jar);
        }
        jars.Position = new Vector3(-0.7f, 0f, -3.15f);

        // The floor mat and the low round tray for meals.
        Box(new Vector3(2.8f, 0.02f, 2.4f), TrayCentre + new Vector3(0f, 0.01f, 0f), straw);
        AddChild(new MeshInstance3D { Mesh = new CylinderMesh { TopRadius = 0.4f, BottomRadius = 0.45f, Height = 0.17f }, MaterialOverride = beam, Position = TrayCentre + new Vector3(0f, 0.095f, 0f) });
        AddChild(new MeshInstance3D { Mesh = new CylinderMesh { TopRadius = 0.6f, BottomRadius = 0.6f, Height = 0.05f }, MaterialOverride = Surface(new Color(0.55f, 0.32f, 0.16f), "room_wood", 1.5f), Position = TrayCentre + new Vector3(0f, 0.2f, 0f) });
        supperDishes = new Node3D { Position = TrayCentre + new Vector3(0f, 0.225f, 0f) };
        AddChild(supperDishes);
        var bowl = Body.Material(new Color(0.93f, 0.92f, 0.88f));
        var rice = Body.Material(new Color(0.98f, 0.97f, 0.93f));
        for (int i = 0; i < 6; i++)
        {
            float a = i * Mathf.Tau / 6f;
            var p = new Vector3(Mathf.Cos(a) * 0.38f, 0.04f, Mathf.Sin(a) * 0.38f);
            supperDishes.AddChild(new MeshInstance3D { Mesh = new CylinderMesh { TopRadius = 0.08f, BottomRadius = 0.05f, Height = 0.07f }, MaterialOverride = bowl, Position = p });
            supperDishes.AddChild(new MeshInstance3D { Mesh = new SphereMesh { Radius = 0.065f, Height = 0.06f, IsHemisphere = true }, MaterialOverride = rice, Position = p + new Vector3(0f, 0.035f, 0f) });
        }
        supperDishes.AddChild(new MeshInstance3D { Mesh = new CylinderMesh { TopRadius = 0.16f, BottomRadius = 0.13f, Height = 0.14f }, MaterialOverride = Body.Material(new Color(0.35f, 0.5f, 0.3f)), Position = new Vector3(0f, 0.07f, 0f) });
        supperDishes.AddChild(new MeshInstance3D { Mesh = new SphereMesh { Radius = 0.14f, Height = 0.12f, IsHemisphere = true }, MaterialOverride = Body.Material(new Color(0.4f, 0.65f, 0.3f)), Position = new Vector3(0f, 0.14f, 0f) });

        // Oil lamp on the tray.
        lamp = new Node3D { Position = TrayCentre + new Vector3(0.25f, 0.225f, -0.2f) };
        AddChild(lamp);
        lamp.AddChild(new MeshInstance3D { Mesh = new CylinderMesh { TopRadius = 0.04f, BottomRadius = 0.06f, Height = 0.1f }, MaterialOverride = Body.Material(new Color(0.6f, 0.45f, 0.2f)), Position = new Vector3(0f, 0.05f, 0f) });
        lamp.AddChild(new MeshInstance3D
        {
            Mesh = new SphereMesh { Radius = 0.025f, Height = 0.07f },
            MaterialOverride = new StandardMaterial3D { AlbedoColor = new Color(1f, 0.8f, 0.3f), EmissionEnabled = true, Emission = new Color(1f, 0.75f, 0.3f), EmissionEnergyMultiplier = 3f },
            Position = new Vector3(0f, 0.14f, 0f)
        });
        lampLight = new OmniLight3D { Position = TrayCentre + new Vector3(0.25f, 0.6f, -0.2f), OmniRange = 6f, LightColor = new Color(1f, 0.75f, 0.45f), LightEnergy = 1.2f };
        AddChild(lampLight);

        moonLight = new OmniLight3D { Position = new Vector3(-1.0f, 1.8f, -2.6f), OmniRange = 6f, LightColor = new Color(0.55f, 0.65f, 1f), LightEnergy = 0.9f };
        AddChild(moonLight);

        actorsRoot = new Node3D { Name = "Cast" };
        AddChild(actorsRoot);

        camera = new Node3D { Name = "CameraSpot" };
        AddChild(camera);
        PlaceCamera(Moment.Morning);
    }

    public bool Active => Visible;

    // Sets the room for a moment of the day with the family as they are now.
    public void Show(Moment moment, Family family, Body.Look manLook, float hourNow)
    {
        Current = moment;
        hour = hourNow;
        clock = 0f;
        Visible = true;
        PixelView.Follow(camera, 58f);
        foreach (var a in cast)
            a.Pivot.QueueFree();
        cast.Clear();
        foreach (var b in blankets)
            b.QueueFree();
        blankets.Clear();

        SetStocks(family.Food, family.Warmth);
        PlaceCamera(moment);
        moonLight.Visible = moment == Moment.Night;
        supperDishes.Visible = moment == Moment.Supper;
        lamp.Visible = moment != Moment.Night;
        lampLight.Visible = moment != Moment.Night;
        lampLight.LightEnergy = moment == Moment.Morning ? 0.7f : 1.3f;

        man = AddActor("You", manLook);
        var wife = family.Wife;
        var children = family.Members.Where(m => m.Role != FamilyMember.Kind.Wife).ToList();
        var baby = children.FirstOrDefault(c => c.IsBaby);

        switch (moment)
        {
            case Moment.Morning:
            {
                manLying = LyingAt(SleepSlots[0]);
                manStanding = new Transform3D(Basis.FromEuler(new Vector3(0f, -Mathf.Pi * 0.5f - 0.3f, 0f)), new Vector3(-1.5f, 0f, -1.7f));
                Pose(man, manLying, Body.Pose.Lie);
                var w = AddActor(wife.PersonName, wife.MakeLook());
                Pose(w, Standing(new Vector3(2.1f, 0f, -1.8f), new Vector3(2.9f, 0f, -2.5f)), Body.Pose.Stand);
                int slot = 1;
                foreach (var c in children)
                {
                    var a = AddActor(c.PersonName, c.MakeLook());
                    if (c == baby)
                        HoldBaby(a, w);
                    else if (c.Age < 7f && slot < SleepSlots.Length)
                        Sleep(a, SleepSlots[slot++]);
                    else
                        Pose(a, Standing(TrayCentre + new Vector3(-0.6f, 0f, 0.9f), TrayCentre), Body.Pose.Stand);
                }
                break;
            }
            case Moment.Supper:
            {
                // Round the tray: the man facing the room, his wife on his left, the children opposite.
                var seats = new List<float> { 225f, 150f, 300f, 15f, 80f };
                Seat(man, seats[0]);
                var w = AddActor(wife.PersonName, wife.MakeLook());
                Seat(w, seats[1]);
                int s = 2;
                foreach (var c in children)
                {
                    var a = AddActor(c.PersonName, c.MakeLook());
                    if (c == baby) HoldBaby(a, w, true);
                    else Seat(a, seats[Mathf.Min(s++, seats.Count - 1)]);
                }
                break;
            }
            case Moment.Night:
            {
                Sleep(man, SleepSlots[0]);
                var w = AddActor(wife.PersonName, wife.MakeLook());
                Sleep(w, SleepSlots[1]);
                int slot = 2;
                foreach (var c in children)
                {
                    var a = AddActor(c.PersonName, c.MakeLook());
                    if (slot < SleepSlots.Length) Sleep(a, SleepSlots[slot++]);
                    else Sleep(a, SleepSlots[1] + 0.45f);
                }
                Say("You", "Z z z", 100f);
                break;
            }
        }
    }

    // The whole room by morning and night; at supper turned so the meal sits on the right of the
    // screen, clear of the evening's tale on the left.
    void PlaceCamera(Moment moment)
    {
        var (from, at) = moment == Moment.Supper
            ? (new Vector3(2.8f, 1.8f, 2.4f), new Vector3(-0.38f, 0.3f, 1.2f))
            : (new Vector3(3.3f, 2.3f, 3.1f), new Vector3(-0.7f, 0.6f, -0.9f));
        camera.Transform = new Transform3D(Basis.Identity, from).LookingAt(at, Vector3.Up);
    }

    public void Leave()
    {
        Visible = false;
    }

    public void Say(string who, string text, float seconds = 4f)
    {
        var a = cast.FirstOrDefault(c => c.Who == who);
        if (a != null)
            Hud.Say3D(a.Pivot, a.SpeechAt, text, seconds);
    }

    // Rice jars: one per 20 food. Logs: one per 5 warmth. The fire burns lower with little wood.
    public void SetStocks(float food, float warmth)
    {
        for (int i = 0; i < jars.GetChildCount(); i++)
            ((Node3D)jars.GetChild(i)).Visible = i < Mathf.CeilToInt(food / 20f);
        for (int i = 0; i < woodpile.GetChildCount(); i++)
            ((Node3D)woodpile.GetChild(i)).Visible = i < Mathf.CeilToInt(warmth / 5f);
    }

    public override void _Process(double delta)
    {
        if (!Visible)
            return;
        float dt = (float)delta;
        clock += dt;
        float t = clock;

        float flicker = Mathf.Sin(t * 13f) * 0.12f + Mathf.Sin(t * 7.3f) * 0.1f + Mathf.Sin(t * 23f) * 0.05f;
        float base_ = Current == Moment.Night ? 0.6f : 1.6f;
        fireLight.LightEnergy = base_ + flicker * base_;
        fire.Amount = Current == Moment.Night ? 10 : 28;

        // Window: dawn blue turning pink in the morning, deep blue at night.
        windowMat.Emission = Current == Moment.Morning
            ? new Color(0.35f, 0.4f, 0.75f).Lerp(new Color(0.95f, 0.6f, 0.5f), Mathf.Clamp(t / 8f, 0f, 1f))
            : new Color(0.06f, 0.08f, 0.22f);

        // The man getting up: lying a moment, then rising beside the platform, then a stretch.
        if (Current == Moment.Morning && man != null)
        {
            if (t < 1.2f)
                Pose(man, manLying, Body.Pose.Lie);
            else if (t < 2.6f)
            {
                float k = Mathf.SmoothStep(0f, 1f, (t - 1.2f) / 1.4f);
                man.Body.CurrentPose = Body.Pose.Stand;
                man.Pivot.Transform = manLying.InterpolateWith(manStanding, k);
            }
            else
            {
                man.Pivot.Transform = manStanding;
                man.Body.Wave(t < 4f);
            }
        }

        foreach (var a in cast)
            a.Body.Animate(0f, dt);
    }

    Actor AddActor(string who, Body.Look look)
    {
        var pivot = new Node3D();
        actorsRoot.AddChild(pivot);
        var body = new Body();
        pivot.AddChild(body);
        body.Build(look);
        var a = new Actor { Who = who, Pivot = pivot, Body = body, SpeechAt = new Vector3(0f, look.Height + 0.2f, 0f) };
        cast.Add(a);
        return a;
    }

    static void Pose(Actor a, Transform3D at, Body.Pose pose)
    {
        a.Pivot.Transform = at;
        a.Body.CurrentPose = pose;
    }

    // Lying on the platform, head to the wall, face up.
    static Transform3D LyingAt(float z) =>
        new(Basis.FromEuler(new Vector3(Mathf.Pi * 0.5f, -Mathf.Pi * 0.5f, 0f)), new Vector3(-2.25f, PlatformTop + 0.12f, z));

    void Sleep(Actor a, float z)
    {
        Pose(a, LyingAt(z), Body.Pose.Lie);
        a.SpeechAt = new Vector3(0f, a.Body.Current.Height * 0.85f, -0.35f);   // over the head, lying
        var blanket = new MeshInstance3D
        {
            Mesh = new BoxMesh { Size = new Vector3(Mathf.Min(1.2f, a.Body.Current.Height * 0.72f), 0.12f, 0.72f) },
            MaterialOverride = Surface(new Color(0.85f, 0.55f, 0.42f), "room_blanket", 1f),
            Position = new Vector3(-2.25f - a.Body.Current.Height * 0.36f, PlatformTop + 0.2f, z)
        };
        AddChild(blanket);
        blankets.Add(blanket);
    }

    void Seat(Actor a, float degrees)
    {
        float r = Mathf.DegToRad(degrees);
        var p = TrayCentre + new Vector3(Mathf.Cos(r), 0f, Mathf.Sin(r)) * 1.0f;
        Pose(a, Standing(p + new Vector3(0f, 0.02f, 0f), TrayCentre), Body.Pose.Sit);
        a.Body.Eating = true;
        a.SpeechAt = new Vector3(0f, a.Body.Current.Height * 0.7f, 0f);
    }

    static void HoldBaby(Actor babyActor, Actor mother, bool sitting = false)
    {
        // In her arms (standing) or on her lap (sitting), lying across.
        Transform3D m = mother.Pivot.Transform;
        float y = sitting ? 0.35f : 1.0f;
        Vector3 p = m.Origin + m.Basis * new Vector3(0.25f, y, -0.3f);
        var basis = m.Basis * Basis.FromEuler(new Vector3(0f, 0f, Mathf.Pi * 0.5f));
        Pose(babyActor, new Transform3D(basis, p), Body.Pose.Lie);
    }

    // Standing at p facing toward `look` (both in room coordinates).
    static Transform3D Standing(Vector3 p, Vector3 look)
    {
        Vector3 d = look - p;
        return new Transform3D(Basis.FromEuler(new Vector3(0f, Mathf.Atan2(-d.X, -d.Z), 0f)), p);
    }

    // ---------- Pictures from Art/ ----------

    static readonly Dictionary<string, StandardMaterial3D> Surfaces = new();

    // The texture Art/<art>.png repeated every `metres` (mirrored, so it always meets itself), or
    // the plain colour without it. Laid on by triplanar mapping: it needs no UVs, so it fits any
    // box or cylinder the same way.
    static StandardMaterial3D Surface(Color plain, string art, float metres)
    {
        string key = $"{art}:{metres}";
        if (Surfaces.TryGetValue(key, out var m))
            return m;
        var tex = ArtLibrary.RoomTexture(art, 256);
        if (tex == null)
            return Body.Material(plain);
        m = Lit(tex);
        m.Uv1Triplanar = true;
        m.Uv1Scale = Vector3.One / metres;
        return Surfaces[key] = m;
    }

    // A painting over a whole wall (a quad facing into the room, turned `turn` about the upright)
    // or over the floor (`floor`: lying flat, its top edge to the back wall). Nothing without the picture.
    void Painting(string art, Vector2 size, Vector3 position, float turn, bool floor = false)
    {
        var tex = ArtLibrary.RoomPainting(art, 1024);
        if (tex == null)
            return;
        Mesh mesh = floor ? new PlaneMesh { Size = size } : new QuadMesh { Size = size };
        AddChild(new MeshInstance3D { Mesh = mesh, Position = position, Rotation = new Vector3(0f, turn, 0f), MaterialOverride = Lit(tex) });
    }

    // A cut-out picture `height` m tall hung flat on a wall at `position`, facing into the room.
    void Piece(string art, float height, Vector3 position, float turn)
    {
        var tex = ArtLibrary.RoomPiece(art, 256);
        if (tex == null)
            return;
        var m = Lit(tex);
        m.Transparency = BaseMaterial3D.TransparencyEnum.AlphaScissor;
        m.AlphaScissorThreshold = 0.5f;
        var size = new Vector2(height * tex.GetWidth() / tex.GetHeight(), height);
        AddChild(new MeshInstance3D { Mesh = new QuadMesh { Size = size }, Position = position, Rotation = new Vector3(0f, turn, 0f), MaterialOverride = m });
    }

    // Like Body.Material (flat bands of light, no shine), with a picture on it.
    static StandardMaterial3D Lit(Texture2D tex) => new()
    {
        AlbedoTexture = tex, Roughness = 1f, TextureFilter = BaseMaterial3D.TextureFilterEnum.LinearWithMipmaps,
        DiffuseMode = BaseMaterial3D.DiffuseModeEnum.Toon, SpecularMode = BaseMaterial3D.SpecularModeEnum.Disabled
    };

    void Box(Vector3 size, Vector3 position, Material material) =>
        AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = size }, Position = position, MaterialOverride = material });
}
