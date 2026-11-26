using Godot;

// The roof of leaves over the path where it runs through woods (Climb2D.Forests): a ragged band of
// foliage seen from below, hanging down into the top of the view, with gaps where the sky shows.
// It follows the slope of the path and lifts out of sight where the woods thin (CanopyBottom).
// The leaves are a small pixel tile drawn once per season and repeated along the path.
public partial class Canopy : Node2D
{
    public Climb2D World;
    public string Season = "spring";

    const float P = ArtLibrary.Px;                       // the tile is laid out in 16-per-metre pixels
    static readonly int TexW = Mathf.RoundToInt(256 * P), TexH = Mathf.RoundToInt(64 * P);   // 16 m x 4 m of leaves
    Texture2D tile;
    Color deep;                                          // the solid dark above the tile

    public void Refresh()
    {
        tile = MakeTile(Season, out deep);
        QueueRedraw();
    }

    public override void _Draw()
    {
        if (tile == null)
            tile = MakeTile(Season, out deep);
        TextureRepeat = TextureRepeatEnum.Enabled;
        const float step = 0.5f;
        float tileM = TexH / (float)Climb2D.Ppm;
        float roof = 16f * Climb2D.Ppm;
        foreach (var (start, end) in World.Forests)
            for (float s = start; s < end; s += step)
            {
                float b0 = World.CanopyBottom(s), b1 = World.CanopyBottom(s + step);
                Vector2 tl = World.ToWorld(s, b0 + tileM), tr = World.ToWorld(s + step, b1 + tileM);
                Vector2 br = World.ToWorld(s + step, b1), bl = World.ToWorld(s, b0);
                var uv = new[] { new Vector2(tl.X / TexW, 0f), new Vector2(tr.X / TexW, 0f), new Vector2(br.X / TexW, 1f), new Vector2(bl.X / TexW, 1f) };
                DrawColoredPolygon(new[] { tl, tr, br, bl }, Colors.White, uv, tile);
                DrawColoredPolygon(new[] { tl + new Vector2(0, -roof), tr + new Vector2(0, -roof), tr, tl }, deep);
            }
    }

    // The leaf tile: solid dark at the top, clumps of leaves along a ragged lower edge, a few
    // hanging sprigs, holes where the sky shows through, and a dark pixel outline. Wraps left-right.
    static Texture2D MakeTile(string season, out Color deep)
    {
        var rng = new RandomNumberGenerator { Seed = 77 };
        var img = Image.CreateEmpty(TexW, TexH, false, Image.Format.Rgba8);
        // Leaves seen from underneath: mostly in shadow, lit green at the edges.
        Color dark = new(0.08f, 0.2f, 0.12f), main = new(0.14f, 0.32f, 0.17f), light = new(0.28f, 0.5f, 0.24f);
        Color? other = null, fleck = null;
        switch (season)
        {
            case "autumn":
                other = new Color(0.62f, 0.32f, 0.1f);       // some broadleaf turning
                break;
            case "winter":
                dark = new Color(0.09f, 0.17f, 0.15f); main = new Color(0.14f, 0.26f, 0.22f); light = new Color(0.22f, 0.36f, 0.3f);
                fleck = new Color(0.9f, 0.93f, 0.98f);       // snow caught in the needles
                break;
            case "spring":
                light = new Color(0.36f, 0.58f, 0.26f);
                break;
        }
        deep = dark.Darkened(0.35f);

        void Put(int x, int y, Color c)
        {
            if (y >= 0 && y < TexH)
                img.SetPixel(Mathf.PosMod(x, TexW), y, c);
        }
        int R(float px) => Mathf.RoundToInt(px * P);
        float Edge(int x)
        {
            float t = x / (float)TexW * Mathf.Tau;
            return (22f + 6f * Mathf.Sin(t * 3f + 1f) + 4f * Mathf.Sin(t * 7f + 2f) + 2f * Mathf.Sin(t * 13f)) * P;
        }

        // The solid mass, deepest at the top.
        for (int x = 0; x < TexW; x++)
            for (int y = 0; y < Edge(x); y++)
                Put(x, y, y < R(10) ? deep : dark);

        // Clumps of leaves, upper ones first so lower ones overlap them.
        var clumps = new System.Collections.Generic.List<(int x, int y, int r, bool odd)>();
        for (int i = 0; i < R(260); i++)
        {
            int x = rng.RandiRange(0, TexW - 1);
            float down = (rng.Randf() < 0.15f ? rng.RandfRange(5f, 15f) : rng.RandfRange(-15f, 5f)) * P;
            clumps.Add((x, (int)(Edge(x) + down), rng.RandiRange(R(3), R(7)), other.HasValue && rng.Randf() < 0.3f));
        }
        clumps.Sort((a, b) => a.y.CompareTo(b.y));
        foreach (var (cx, cy, r, odd) in clumps)
        {
            Color m = odd ? other.Value : main, l = odd ? other.Value.Lightened(0.3f) : light, d = odd ? other.Value.Darkened(0.35f) : dark;
            for (int y = -r; y <= r; y++)
                for (int x = -r; x <= r; x++)
                {
                    if (x * x + y * y > r * r + rng.RandiRange(-2, 1))
                        continue;
                    // Lit along the lower rim (light through the leaves), dark in the middle.
                    Color c = y > r / 2 ? l : (x + y < -r / 2 ? d : m);
                    if (rng.Randf() < 0.12f) c = c == l ? m : l;
                    if (fleck.HasValue && y < -r / 2 && rng.Randf() < 0.3f) c = fleck.Value;
                    Put(cx + x, cy + y, c);
                }
        }

        // Sprigs hanging down off the edge.
        for (int i = 0; i < 26; i++)
        {
            int x = rng.RandiRange(0, TexW - 1), y0 = (int)Edge(x) + R(4), len = rng.RandiRange(R(4), R(10));
            int drift = rng.Randf() < 0.5f ? -1 : 1;
            for (int k = 0; k < len; k++)
            {
                int px = x + (k / 6) * drift;
                Put(px, y0 + k, dark);
                if (k % 3 == 1) Put(px + (k % 2 == 0 ? 1 : -1), y0 + k, k > len - 4 ? light : main);
            }
        }

        // Holes in the roof where the sky shows.
        for (int i = 0; i < 14; i++)
        {
            int hx = rng.RandiRange(0, TexW - 1), hy = rng.RandiRange(R(6), R(14)), rx = rng.RandiRange(1, R(4)), ry = rng.RandiRange(1, R(2));
            for (int y = -ry; y <= ry; y++)
                for (int x = -rx; x <= rx; x++)
                    if (x * x * ry * ry + y * y * rx * rx <= rx * rx * ry * ry)
                        Put(hx + x, hy + y, new Color(0, 0, 0, 0));
        }

        // Dark outline round the leaves (wrapping left-right so the tile repeats cleanly).
        var copy = (Image)img.Duplicate();
        for (int y = 0; y < TexH; y++)
            for (int x = 0; x < TexW; x++)
            {
                if (img.GetPixel(x, y).A > 0.5f)
                    continue;
                foreach (var (dx, dy) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
                {
                    int i = Mathf.PosMod(x + dx, TexW), j = y + dy;
                    if (j >= 0 && j < TexH && img.GetPixel(i, j).A > 0.5f)
                    {
                        copy.SetPixel(x, y, deep.Darkened(0.4f));
                        break;
                    }
                }
            }
        return ImageTexture.CreateFromImage(copy);
    }
}
