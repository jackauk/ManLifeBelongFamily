using Godot;

// A strip of ground: the path itself, the bank behind it, or the ledge in front.
public partial class GroundBand : Node2D
{
    public enum Layer { Bank, Path, Ledge }
    public Climb2D World;
    public Layer Kind;
    public string Season = "spring";

    Texture2D tile;

    public override void _Draw()
    {
        // Painted earth (Art/ground_tile.png) for the path itself, as a 4 m pixel tile.
        tile = Kind == Layer.Path ? ArtLibrary.TryGet("ground_tile", Mathf.RoundToInt(64 * ArtLibrary.Px)) : null;
        TextureRepeat = TextureRepeatEnum.Enabled;
        float bottom = 60f * Climb2D.Ppm;
        // The path is drawn finer so its holes have straight walls.
        float step = Kind == Layer.Path ? 0.25f : 1f;
        if (Kind == Layer.Path)
            foreach (var (start, end) in World.Holes)
            {
                // The back wall of the hole: dark earth from the path's edge down to the bottom.
                Vector2 tl = World.ToWorld(start, World.SurfaceHeight(start));
                Vector2 tr = World.ToWorld(end, World.SurfaceHeight(end));
                Vector2 br = World.ToWorld(end, World.SurfaceHeight(end) - Climb2D.HoleDepth);
                Vector2 bl = World.ToWorld(start, World.SurfaceHeight(start) - Climb2D.HoleDepth);
                DrawColoredPolygon(new[] { tl, tr, br, bl }, new Color(0.16f, 0.11f, 0.08f));
                DrawColoredPolygon(new[] { tl, tr, tr + new Vector2(0, 3), tl + new Vector2(0, 3) }, new Color(0.1f, 0.07f, 0.05f));
            }
        foreach (var (from, to) in World.Spans(12f))
            for (float s = from; s < to; s += step)
            {
                float h0 = Height(s + 0.01f), h1 = Height(s + step - 0.01f);
                Vector2 a = World.ToWorld(s, h0), b = World.ToWorld(s + step, h1);
                Color top = Grass(h0), body = Soil(h0);
                if (Kind == Layer.Bank) { top = top.Darkened(0.22f); body = top.Darkened(0.28f); }   // grassy hillside behind
                if (Kind == Layer.Ledge) { top = top.Darkened(0.1f); body = top.Darkened(0.2f); }    // grassy ledge in front
                if (World.InDeepForest(s)) { top = top.Lerp(new Color(0.2f, 0.27f, 0.18f), 0.6f); body = body.Darkened(0.35f); }   // moss and old leaves
                var quad = new[] { a, b, new Vector2(b.X, bottom), new Vector2(a.X, bottom) };
                if (Kind == Layer.Ledge)
                {
                    DrawThicket(a, b, bottom, top);
                    continue;
                }
                if (tile != null)
                {
                    // Painted ground from Art/ground_tile.png, tinted darker for the bank and ledge.
                    Vector2 ts = tile.GetSize();
                    var uv = new[] { a / ts, b / ts, new Vector2(b.X, bottom) / ts, new Vector2(a.X, bottom) / ts };
                    DrawColoredPolygon(quad, body.Lerp(Colors.White, 0.55f), uv, tile);
                }
                else
                    DrawColoredPolygon(quad, body);
                // The top edge: a grass band 3 px thick with a darker line under it.
                DrawColoredPolygon(new[] { a, b, b + new Vector2(0, 3), a + new Vector2(0, 3) }, top);
                DrawColoredPolygon(new[] { a + new Vector2(0, 3), b + new Vector2(0, 3), b + new Vector2(0, 4), a + new Vector2(0, 4) }, top.Darkened(0.35f));
                // Speckle of stones in the soil.
                if (step >= 1f && ((int)s * 7919) % 5 == 0)
                    DrawRect(new Rect2(a.X + 5, a.Y + 9 + ((int)s % 3) * 4, 2, 1), body.Lightened(0.2f));
            }
        DrawBlades();
        if (Kind == Layer.Bank)
        {
            DrawDetours();
            DrawOldPath();
        }
    }

    // At the fork (Climb2D.ForkS), the old path to the deep forest: a narrow, overgrown trail of
    // dark earth leaving the path, climbing onto the bank and vanishing into a dark gap in the trees.
    void DrawOldPath()
    {
        float from = Climb2D.ForkS - 1.8f, to = Climb2D.ForkS + 1.4f;
        var earth = new Color(0.33f, 0.25f, 0.17f);
        for (float s = from; s < to; s += 0.25f)
        {
            float k0 = (s - from) / (to - from), k1 = (s + 0.25f - from) / (to - from);
            float t0 = World.SurfaceHeight(s) + (World.BankHeight(s) + 0.15f - World.SurfaceHeight(s)) * Mathf.SmoothStep(0f, 1f, k0);
            float t1 = World.SurfaceHeight(s + 0.25f) + (World.BankHeight(s + 0.25f) + 0.15f - World.SurfaceHeight(s + 0.25f)) * Mathf.SmoothStep(0f, 1f, k1);
            Vector2 a = World.ToWorld(s, t0), b = World.ToWorld(s + 0.25f, t1);
            Vector2 pa = World.ToWorld(s, World.SurfaceHeight(s)), pb = World.ToWorld(s + 0.25f, World.SurfaceHeight(s + 0.25f));
            DrawColoredPolygon(new[] { a, b, pb, pa }, earth.Darkened(0.3f));
            DrawColoredPolygon(new[] { a, b, b + new Vector2(0, 2), a + new Vector2(0, 2) }, earth);
        }
        // Where it goes in among the trees: a gap of darkness, darkest at its heart.
        float s0 = Climb2D.ForkS + 1f, h0 = World.BankHeight(s0);
        for (int i = 0; i < 4; i++)
        {
            float w = 0.9f - i * 0.18f, top = 2.4f - i * 0.35f;
            var gap = new[] { World.ToWorld(s0 - w, h0), World.ToWorld(s0 - w * 0.8f, h0 + top), World.ToWorld(s0 + w * 0.8f, h0 + top), World.ToWorld(s0 + w, h0) };
            DrawColoredPolygon(gap, new Color(0.05f, 0.08f, 0.06f, 0.35f + i * 0.2f));
        }
    }

    // The ledge in front is not bare ground but a thicket: a leafy pixel tile tinted with the
    // grass colour, lit along the top and sinking into shade a couple of metres down, with a
    // bumpy leafy edge instead of a straight line.
    void DrawThicket(Vector2 a, Vector2 b, float bottom, Color top)
    {
        Texture2D leaves = Thicket();
        Vector2 ts = leaves.GetSize();
        float fade = 2f * Climb2D.Ppm;
        // Under snow: white on top, dark evergreen showing through lower down.
        Color lit = top.Lightened(0.05f), shadow = Season == "winter" ? new Color(0.3f, 0.38f, 0.36f) : top.Darkened(0.45f);
        Vector2 down = new(0, fade);
        DrawPolygon(new[] { a, b, b + down, a + down }, new[] { lit, lit, shadow, shadow },
            new[] { a / ts, b / ts, (b + down) / ts, (a + down) / ts }, leaves);
        var low = new[] { a + down, b + down, new Vector2(b.X, bottom), new Vector2(a.X, bottom) };
        DrawColoredPolygon(low, shadow, new[] { low[0] / ts, low[1] / ts, low[2] / ts, low[3] / ts }, leaves);
        // Bumps of leaves along the top, 1-4 px high, every 3 px.
        for (float x = a.X; x < b.X; x += 3f)
        {
            float y = Mathf.Round(Mathf.Lerp(a.Y, b.Y, (x - a.X) / Mathf.Max(1f, b.X - a.X)));
            uint k = unchecked((uint)((int)x + 50000) * 2246822519u);
            k ^= k >> 15;
            int hgt = 1 + (int)(k % 4);
            DrawRect(new Rect2(x, y - hgt, 3, hgt + 1), top);
            DrawRect(new Rect2(x, y - hgt - 1, 3, 1), top.Darkened(0.5f));
            DrawRect(new Rect2(x + (k >> 8) % 2, y - hgt, 1, 1), top.Lightened(0.2f));
        }
    }

    static Texture2D thicket;

    // A seamless tile of undergrowth in greys (tinted when drawn): ragged leaf clumps of mixed
    // sizes, each lit on top with a soft shadow under it, plus loose single leaves and stems,
    // over a dark tangle - irregular so it does not read as a pattern.
    static Texture2D Thicket()
    {
        if (thicket != null)
            return thicket;
        int n = Mathf.RoundToInt(64 * ArtLibrary.Px);
        var img = Image.CreateEmpty(n, n, false, Image.Format.Rgba8);
        img.Fill(new Color(0.5f, 0.5f, 0.5f));
        var rng = new RandomNumberGenerator { Seed = 19 };
        void Put(int x, int y, float v) => img.SetPixel(Mathf.PosMod(x, n), Mathf.PosMod(y, n), new Color(v, v, v));
        // The dark tangle underneath: a speckle of shadow.
        for (int i = 0; i < n * n / 5; i++)
            Put(rng.RandiRange(0, n - 1), rng.RandiRange(0, n - 1), rng.Randf() < 0.5f ? 0.4f : 0.6f);
        // Clumps, ragged-edged, mostly small with a few big ones.
        for (int i = 0; i < n * 3 / 2; i++)
        {
            int cx = rng.RandiRange(0, n - 1), cy = rng.RandiRange(0, n - 1);
            int r = rng.Randf() < 0.2f ? rng.RandiRange(5, 8) : rng.RandiRange(2, 4);
            float squash = rng.RandfRange(0.6f, 1f);
            for (int y = -r; y <= r + 1; y++)
                for (int x = -r - 1; x <= r + 1; x++)
                {
                    float d = (x * x) / (float)(r * r) + (y * y) / (r * r * squash * squash);
                    float edge = 1f + rng.RandfRange(-0.25f, 0.15f);
                    if (d <= edge)
                    {
                        float v = y < -r * squash * 0.4f ? 0.95f : y > r * squash * 0.35f ? 0.66f : 0.8f;
                        if (rng.Randf() < 0.15f) v += rng.Randf() < 0.5f ? -0.12f : 0.1f;
                        Put(cx + x, cy + y, v);
                    }
                    else if (y > 0 && d <= edge + 0.6f)
                        Put(cx + x, cy + y, 0.4f);           // shadow under the clump
                }
        }
        // Loose leaves and little stems on top.
        for (int i = 0; i < n * 2; i++)
        {
            int x = rng.RandiRange(0, n - 1), y = rng.RandiRange(0, n - 1);
            Put(x, y, 1f);
            Put(x + 1, y, 0.85f);
            if (rng.Randf() < 0.3f) Put(x, y + 1, 0.45f);
        }
        return thicket = ImageTexture.CreateFromImage(img);
    }

    // Grass standing along the top edge, a pixel wide: short and sparse on the path's back edge,
    // a little taller on the bank, a thick fringe up to 10 px on the ledge in front (with flowers
    // in spring and summer) so the soil under his feet rarely shows. None under snow, and it gives
    // out where the grass turns to rock.
    void DrawBlades()
    {
        if (Season == "winter")
            return;
        var (tall, density, darken) = Kind switch
        {
            Layer.Ledge => (9, 0.95f, 0.1f),
            Layer.Bank => (4, 0.6f, 0.22f),
            _ => (3, 0.45f, 0f),
        };
        Color[] flowers = { new(0.98f, 0.9f, 0.4f), new(0.95f, 0.95f, 0.95f), new(0.95f, 0.6f, 0.75f), new(0.7f, 0.6f, 0.95f) };
        tall = Mathf.RoundToInt(tall * ArtLibrary.Px);
        float every = 2f / Climb2D.Ppm;                  // a blade every 2 px or so
        foreach (var (from, to) in World.Spans(12f))
            for (float s = from; s < to; s += every)
            {
                if (Kind == Layer.Path && World.NearHole(s, 0.15f))
                    continue;
                uint k = unchecked((uint)(Mathf.RoundToInt(s / every) + 100000) * 2654435761u);
                k ^= k >> 13;
                float r1 = (k & 255) / 255f, r2 = ((k >> 8) & 255) / 255f;
                float h = Height(s);
                float grassy = 1f - Mathf.SmoothStep(42f, 50f, h);
                if (r1 > density * grassy)
                    continue;
                int len = 1 + (int)(r2 * r2 * tall + r2 * 2f);
                Vector2 p = World.ToWorld(s, h);
                Color c = Grass(h).Darkened(darken);
                c = ((k >> 16) & 3) switch { 0 => c.Lightened(0.18f), 1 => c.Darkened(0.2f), _ => c };
                DrawRect(new Rect2(p.X, p.Y - len, 1, len + 1), c);
                // Longer blades bend over at the tip.
                if (len > 4)
                    DrawRect(new Rect2(p.X + (((k >> 18) & 1) == 0 ? -1 : 1), p.Y - len, 1, 1), c.Lightened(0.1f));
                if (Kind == Layer.Ledge && Season != "autumn" && len > 3 && ((k >> 20) & 15) == 0)
                    DrawRect(new Rect2(p.X, p.Y - len - 1, 2, 2), flowers[(k >> 24) & 3]);
            }
    }

    // The worn side trail around each hole, on the bank behind the path: bare earth with a lip.
    void DrawDetours()
    {
        var dirt = new Color(0.55f, 0.42f, 0.28f);
        foreach (var hole in World.Holes)
        {
            float from = hole.Start - Climb2D.DetourReach, to = hole.End + Climb2D.DetourReach;
            for (float s = from; s < to; s += 0.25f)
            {
                Vector2 a = World.ToWorld(s, World.DetourHeight(s, hole)), b = World.ToWorld(s + 0.25f, World.DetourHeight(s + 0.25f, hole));
                Vector2 pa = World.ToWorld(s, World.SurfaceHeight(s)), pb = World.ToWorld(s + 0.25f, World.SurfaceHeight(s + 0.25f));
                DrawColoredPolygon(new[] { a, b, pb, pa }, dirt.Darkened(0.25f));
                DrawColoredPolygon(new[] { a, b, b + new Vector2(0, 2), a + new Vector2(0, 2) }, dirt);
                DrawColoredPolygon(new[] { a - new Vector2(0, 1), b - new Vector2(0, 1), b, a }, dirt.Darkened(0.45f));
            }
        }
    }

    float Height(float s) => Kind switch { Layer.Bank => World.BankHeight(s), Layer.Ledge => World.LedgeHeight(s), _ => World.GroundHeight(s) };

    Color Grass(float h)
    {
        if (Season == "winter") return new Color(0.9f, 0.92f, 0.97f);
        var rock = new Color(0.55f, 0.52f, 0.5f);
        Color meadow = Season switch
        {
            "spring" => new Color(0.4f, 0.66f, 0.26f),
            "autumn" => new Color(0.66f, 0.56f, 0.24f),
            _ => new Color(0.32f, 0.58f, 0.22f),
        };
        Color grass = meadow.Lerp(new Color(0.6f, 0.58f, 0.32f), Mathf.Clamp((h - 22f) / 22f, 0f, 1f));
        // Grass gives way to bare rock, then snow near the summit, over a few metres each.
        Color c = grass.Lerp(rock, Mathf.SmoothStep(44f, 52f, h));
        return c.Lerp(new Color(0.9f, 0.92f, 0.97f), Mathf.SmoothStep(56f, 60f, h));
    }

    Color Soil(float h) => new Color(0.42f, 0.3f, 0.2f).Lerp(new Color(0.42f, 0.4f, 0.4f), Mathf.SmoothStep(20f, 50f, h));
}
