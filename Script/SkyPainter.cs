using Godot;

// The sky and the far grey layers, drawn in screen space.
public partial class SkyPainter : Node2D
{
    public Climb2D World;
    public DayCycle Day;

    public override void _Draw()
    {
        if (Day == null)
            return;
        Vector2 size = GetViewportRect().Size;
        Vector2 cam = World.Camera.GetScreenCenterPosition();
        float horizon = size.Y * 0.62f;

        // Gradient in 4-px bands, top colour to the horizon.
        for (float y = 0; y < size.Y; y += 4f)
        {
            float k = Mathf.Clamp(y / horizon, 0f, 1f);
            DrawRect(new Rect2(0, y, size.X, 4), Day.SkyTop.Lerp(Day.Haze, k * k));
        }

        // Stars at night, twinkling.
        if (Day.Darkness > 0.3f && Day.Overcast < 0.7f)
        {
            var rng = new RandomNumberGenerator { Seed = 3 };
            for (int i = 0; i < 70; i++)
            {
                float x = rng.RandfRange(0, size.X), y = rng.RandfRange(0, horizon);
                float tw = Mathf.Sin((float)Time.GetTicksMsec() * 0.003f + i) * 0.3f + 0.7f;
                DrawRect(new Rect2(Mathf.Round(x), Mathf.Round(y), 1, 1), new Color(1f, 1f, 0.95f, Day.Darkness * tw * (1f - Day.Overcast)));
            }
        }

        // Sun by day, moon by night: across from left to right, rising from behind the ridges.
        Vector2 Arc(float t) => new(Mathf.Lerp(24f, size.X - 24f, t), horizon + 18f - Mathf.Sin(Mathf.Clamp(t, 0f, 1f) * Mathf.Pi) * (horizon - 6f));
        if (Day.SunProgress > -0.1f && Day.SunProgress < 1.1f && Day.Overcast < 0.8f)
        {
            Vector2 p = Arc(Day.SunProgress);
            Disc(p, 10, new Color(Day.SunColor, 0.25f));
            Disc(p, 7, Day.SunColor);
        }
        if (Day.Darkness > 0.3f && Day.Overcast < 0.8f)
        {
            Vector2 p = Arc(Day.MoonProgress);
            Disc(p, 6, new Color(0.92f, 0.93f, 1f, Day.Darkness));
            Disc(p + new Vector2(3, -2), 5, Day.SkyTop.Lerp(Day.Haze, Mathf.Clamp(p.Y / horizon, 0f, 1f)));
        }

        // Far grey layers: distant ridge, nearer ridge, forest line. Paler the farther.
        Color grey = new Color(Day.Haze.Luminance, Day.Haze.Luminance, Day.Haze.Luminance).Lerp(Day.Haze, 0.35f);
        // Painted layers from Art/ (bg_far, bg_mid, bg_forest) if there are any, else drawn ones.
        if (!Layer("bg_far", size, cam, horizon, 0.04f, grey * 0.9f + new Color(0.1f, 0.1f, 0.1f, 0f)))
            Ridge(size, cam, horizon, 0.04f, grey * 0.9f, 70f, 0.004f, 1);
        if (!Layer("bg_mid", size, cam, horizon + 20f, 0.1f, grey * 0.8f + new Color(0.08f, 0.08f, 0.08f, 0f)))
            Ridge(size, cam, horizon, 0.1f, grey * 0.72f, 50f, 0.008f, 2);
        if (!Layer("bg_forest", size, cam, horizon + 40f, 0.22f, grey * 0.65f + new Color(0.05f, 0.05f, 0.05f, 0f)))
            Forest(size, cam, horizon, 0.22f, grey * 0.55f);
    }

    // A wide painted strip (Art/<name>.png) tiled across the view, its bottom near `baseY`,
    // sliding at `factor` of the camera's speed and tinted by the sky. False if there is none.
    bool Layer(string name, Vector2 size, Vector2 cam, float baseY, float factor, Color tint)
    {
        // About 60 % of the view tall, shrunk to that size once so it stays crisp.
        Texture2D tex = ArtLibrary.TryGet(name, Mathf.RoundToInt(size.Y * 0.6f));
        if (tex == null)
            return false;
        Vector2 ts = tex.GetSize();
        float scale = 1f;
        float w = ts.X * scale, h = ts.Y * scale;
        float top = baseY + 30f - h - cam.Y * factor * 0.5f;
        float start = -Mathf.PosMod(cam.X * factor, w);
        for (float x = start; x < size.X; x += w)
            DrawTextureRect(tex, new Rect2(Mathf.Round(x), Mathf.Round(top), Mathf.Ceil(w) + 1, h), false, new Color(tint, 1f));
        DrawRect(new Rect2(0, Mathf.Round(top + h) - 1, size.X, size.Y), new Color(tint, 1f) * new Color(0.7f, 0.7f, 0.7f));
        return true;
    }

    void Disc(Vector2 c, int r, Color color)
    {
        for (int y = -r; y <= r; y++)
        {
            int half = (int)Mathf.Sqrt(r * r - y * y);
            DrawRect(new Rect2(Mathf.Round(c.X) - half, Mathf.Round(c.Y) + y, half * 2 + 1, 1), color);
        }
    }

    // A mountain ridge silhouette that slides by at `factor` of the camera's speed.
    void Ridge(Vector2 size, Vector2 cam, float horizon, float factor, Color color, float height, float freq, int seed)
    {
        var noise = World.Noise;
        float lift = cam.Y * factor * 0.5f;
        for (int x = 0; x < size.X; x += 2)
        {
            float wx = x + cam.X * factor;
            float n = noise.GetNoise2D(wx * freq * 10f, seed * 100f) * 0.5f + 0.5f;
            float n2 = Mathf.Abs(noise.GetNoise2D(wx * freq * 40f, seed * 300f));
            float top = horizon - n * height - n2 * height * 0.3f - lift + 30f;
            DrawRect(new Rect2(x, Mathf.Round(top), 2, size.Y - top), color);
        }
    }

    // A line of pine silhouettes.
    void Forest(Vector2 size, Vector2 cam, float horizon, float factor, Color color)
    {
        float lift = cam.Y * factor * 0.5f;
        float baseY = horizon + 40f - lift;
        DrawRect(new Rect2(0, Mathf.Round(baseY), size.X, size.Y - baseY), color);
        float offset = Mathf.PosMod(cam.X * factor, 14f);
        for (float x = -offset - 14f; x < size.X + 14f; x += 14f)
        {
            int idx = (int)Mathf.Floor((x + cam.X * factor) / 14f);
            float h = 16f + (Mathf.Abs(idx * 7919 % 11)) * 2f;
            for (int y = 0; y < h; y++)
            {
                float half = (y / h) * 6f;
                DrawRect(new Rect2(Mathf.Round(x + 7 - half), Mathf.Round(baseY - h + y), Mathf.Round(half * 2) + 1, 1), color);
            }
        }
    }
}
