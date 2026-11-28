using Godot;

// Beams of sunlight slanting down through gaps in the leaves where the path runs through woods,
// each ending in a soft pool of light on the ground. Drawn additively in front of the man, so he
// walks through them. Climb2D sets Strength (sun up, sky clear), Slant (from where the sun is)
// and Tint (the sun's colour) each frame; the beams brighten and fade slowly on their own.
public partial class LightShafts : Node2D
{
    public Climb2D World;
    public float Strength;                               // 0 none .. ~0.7 bright
    public float Slant;                                  // metres sideways per metre down
    public Color Tint = Colors.White;

    readonly System.Collections.Generic.List<(float s, float width, float phase)> shafts = new();

    public override void _Ready() => Material = new CanvasItemMaterial { BlendMode = CanvasItemMaterial.BlendModeEnum.Add };

    public void Place()
    {
        shafts.Clear();
        var rng = new RandomNumberGenerator { Seed = 41 };
        foreach (var (start, end) in World.Forests)
            for (float s = start + 3f; s < end - 3f; s += rng.RandfRange(1.3f, 3.4f))
                shafts.Add((s, rng.RandfRange(0.3f, 1.0f), rng.RandfRange(0f, Mathf.Tau)));
    }

    public override void _Draw()
    {
        if (Strength < 0.005f || World.Camera == null)
            return;
        float t = Time.GetTicksMsec() / 1000f;
        float camS = World.Camera.GetScreenCenterPosition().X / Climb2D.Ppm;
        Texture2D glow = ArtLibrary.Glow();
        foreach (var (s, w, phase) in shafts)
        {
            if (Mathf.Abs(s - camS) > 22f)
                continue;
            float dense = World.Forest(s);
            if (dense < 0.25f)
                continue;
            float a = Strength * dense * (0.55f + 0.45f * Mathf.Sin(t * 0.45f + phase)) * (0.8f + 0.2f * Mathf.Sin(t * 1.7f + phase * 3f));
            float top = World.SurfaceHeight(s) + 3.6f;              // among the crowns, at the top of the view
            float sb = s + Slant * (top - World.SurfaceHeight(s));
            float hb = World.SurfaceHeight(sb) - 0.05f;
            var pts = new[] { At(s - w / 2f, top), At(s + w / 2f, top), At(sb + w * 0.8f, hb), At(sb - w * 0.8f, hb) };
            var top0 = new Color(Tint, a);
            var bottom = new Color(Tint, a * 0.3f);
            DrawPolygon(pts, new[] { top0, top0, bottom, bottom });
            // A thinner, brighter core.
            float c = w * 0.25f;
            DrawPolygon(new[] { At(s - c, top), At(s + c, top), At(sb + c * 1.4f, hb), At(sb - c * 1.4f, hb) },
                new[] { new Color(Tint, a * 0.6f), new Color(Tint, a * 0.6f), new Color(Tint, 0f), new Color(Tint, 0f) });
            // Where it lands: a flat pool of light on the path.
            float pw = (w * 1.8f + 0.4f) * Climb2D.Ppm;
            Vector2 p = At(sb, hb);
            DrawTextureRect(glow, new Rect2(p.X - pw / 2f, p.Y - 3f, pw, 6f), false, new Color(Tint, a * 1.6f));
        }
    }

    static Vector2 At(float s, float h) => new(s * Climb2D.Ppm, -h * Climb2D.Ppm);
}
