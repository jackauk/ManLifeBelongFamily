using Godot;
using System;
using System.Collections.Generic;

// Every 2D sprite of the outdoor scene. Each one is first looked for as a PNG in res://Art/
// (made with ComfyUI from the prompts in Art/ComfyUI_Prompts.md); when the file is missing, a
// pixel-art placeholder is drawn here in code, so the game always runs and improves as soon as
// real art is dropped in. Sizes are in world pixels; the placeholders are laid out at 16 px = 1 m
// and real art is fitted at Px times that (21 px = 1 m).
//
// Art (from ChatGPT or ComfyUI, any size) is prepared on load (Prepare): a flat background
// (transparent, magenta, or any solid corner colour) is removed, the picture is trimmed to its
// solid part, shrunk smoothly (alpha-correct) to its size in the game, given hard pixel edges
// (soft glows cut off) and a dark one-pixel outline - so it reads as crisp pixel art. The 8-bit
// palette itself comes from Shader/Pixel.gdshader over the whole view.
//
// People: Art/family_sprite_1.png is a 7 x 5 grid - rows daughter, son, baby, wife, man; columns
// idle, walk 1-4, jump, wave. Without it, Art/<man|wife|daughter|son|baby>.png (a single picture,
// or a strip of 7 frames) is used, and without that, a drawn placeholder.
public static class ArtLibrary
{
    public const int Ppm = 21;                            // world pixels per metre (art pixels: 21 per metre)
    // How much finer the art is drawn than the original 16 px per metre: sizes and offsets that
    // were laid out in 16-per-metre pixels are multiplied by this.
    public const float Px = Ppm / 16f;
    public const int PersonFrames = 7;

    static readonly Dictionary<string, Texture2D> Cache = new();
    static readonly Dictionary<string, Texture2D[]> FrameCache = new();

    // A texture from Art/<key>.png (or a fallback name), fitted to the placeholder's height, or
    // the placeholder itself.
    public static Texture2D Get(string key, Func<Image> placeholder, params string[] fallbacks) => GetSized(key, 0, true, placeholder, fallbacks);

    // As Get, with the art fitted to `height` (0: the placeholder's height) and, if `outline`, edged.
    public static Texture2D GetSized(string key, int height, bool outline, Func<Image> placeholder, params string[] fallbacks)
    {
        if (Cache.TryGetValue(key, out var t))
            return t;
        Image ph = placeholder();
        foreach (string name in Prepend(key, fallbacks))
        {
            Image art = LoadArt(name);
            if (art != null)
            {
                t = ImageTexture.CreateFromImage(Prepare(art, Mathf.RoundToInt((height > 0 ? height : ph.GetHeight()) * Px), outline));
                break;
            }
        }
        t ??= ImageTexture.CreateFromImage(ph);
        Cache[key] = t;
        return t;
    }

    // Art/<name>.png shrunk smoothly to `height` pixels (keeping its width ratio, no trimming, no
    // outline), or null if there is none: for background layers and the ground tile.
    public static Texture2D TryGet(string name, int height)
    {
        string key = $"raw:{name}:{height}";
        if (Cache.TryGetValue(key, out var t))
            return t;
        Image art = LoadArt(name);
        if (art != null)
        {
            Image img = KeyBackground(art);
            int width = Mathf.Max(1, Mathf.RoundToInt(img.GetWidth() * height / (float)img.GetHeight()));
            img = Shrink(img, width, height);
            HardenAlpha(img, 0.5f);
            t = ImageTexture.CreateFromImage(img);
        }
        Cache[key] = t;
        return t;
    }

    public static bool HasArt(string name) => FileAccess.FileExists($"res://Art/{name}.png");

    static Image LoadArt(string name)
    {
        string path = $"res://Art/{name}.png";
        if (!FileAccess.FileExists(path))
            return null;
        var image = Image.LoadFromFile(ProjectSettings.GlobalizePath(path));
        if (image == null || image.IsEmpty())
            return null;
        image.Convert(Image.Format.Rgba8);
        return image;
    }

    // Background out, trimmed to the solid part, shrunk to `height` pixels tall, hard-edged and
    // (if `outline`) outlined.
    public static Image Prepare(Image art, int height, bool outline = true)
    {
        Image img = KeyBackground(art);
        Rect2I solid = SolidRect(img);
        if (solid.Size.X > 0 && solid.Size.Y > 0)
            img = img.GetRegion(solid);
        return Pixelate(img, height, outline);
    }

    // Shrinks a trimmed picture to `height` pixels and gives it pixel-art edges.
    static Image Pixelate(Image img, int height, bool outline)
    {
        if (height > 0 && img.GetHeight() != height)
        {
            int width = Mathf.Max(1, Mathf.RoundToInt(img.GetWidth() * height / (float)img.GetHeight()));
            img = Shrink(img, width, height);
        }
        HardenAlpha(img, 0.55f);
        return outline ? Outlined(img) : img;
    }

    // Smooth shrink that does not let the colour of transparent pixels bleed in.
    static Image Shrink(Image src, int width, int height)
    {
        var img = (Image)src.Duplicate();
        img.PremultiplyAlpha();
        img.Resize(width, height, Image.Interpolation.Lanczos);
        for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
            {
                Color c = img.GetPixel(x, y);
                if (c.A > 0.001f)
                    img.SetPixel(x, y, new Color(c.R / c.A, c.G / c.A, c.B / c.A, c.A));
            }
        return img;
    }

    // Pixel art has no half-transparent pixels: glows and soft edges go, the rest is solid.
    static void HardenAlpha(Image img, float threshold)
    {
        for (int y = 0; y < img.GetHeight(); y++)
            for (int x = 0; x < img.GetWidth(); x++)
            {
                Color c = img.GetPixel(x, y);
                img.SetPixel(x, y, new Color(c.R, c.G, c.B, c.A >= threshold ? 1f : 0f));
            }
    }

    // The runs of solid pixels across (or down) an area, as (start, end) pairs, with small gaps
    // inside a figure merged. Falls back to `expected` equal slices if it cannot find them.
    static List<Vector2I> Bands(Image img, Rect2I area, bool alongX, int expected)
    {
        int length = alongX ? area.Size.X : area.Size.Y;
        int across = alongX ? area.Size.Y : area.Size.X;
        var filled = new bool[length];
        for (int i = 0; i < length; i++)
            for (int j = 0; j < across; j += 2)
            {
                int x = area.Position.X + (alongX ? i : j), y = area.Position.Y + (alongX ? j : i);
                if (img.GetPixel(x, y).A > 0.6f) { filled[i] = true; break; }
            }
        var bands = new List<Vector2I>();
        int start = -1, minGap = Mathf.Max(3, length / 120);
        for (int i = 0; i <= length; i++)
        {
            bool on = i < length && filled[i];
            if (on && start < 0) start = i;
            if (!on && start >= 0)
            {
                // A short gap inside a figure (between legs, under an arm) does not end it.
                int gap = 0;
                while (i + gap < length && !filled[i + gap] && gap <= minGap) gap++;
                if (i + gap < length && gap <= minGap) { i += gap - 1; continue; }
                bands.Add(new Vector2I(start + (alongX ? area.Position.X : area.Position.Y), i + (alongX ? area.Position.X : area.Position.Y)));
                start = -1;
            }
        }
        // Drop specks, keep the biggest `expected` runs in order.
        bands.RemoveAll(b => b.Y - b.X < length / (expected * 6));
        if (bands.Count != expected)
        {
            bands.Clear();
            int step = length / expected, origin = alongX ? area.Position.X : area.Position.Y;
            for (int k = 0; k < expected; k++)
                bands.Add(new Vector2I(origin + k * step, origin + (k + 1) * step));
        }
        return bands;
    }

    // The box round the clearly solid pixels (ignoring faint glows).
    static Rect2I SolidRect(Image img)
    {
        int w = img.GetWidth(), h = img.GetHeight(), x0 = w, y0 = h, x1 = -1, y1 = -1;
        for (int y = 0; y < h; y += 2)
            for (int x = 0; x < w; x += 2)
                if (img.GetPixel(x, y).A > 0.6f)
                {
                    if (x < x0) x0 = x; if (x > x1) x1 = x;
                    if (y < y0) y0 = y; if (y > y1) y1 = y;
                }
        return x1 < 0 ? new Rect2I() : new Rect2I(x0, y0, Mathf.Min(w - x0, x1 - x0 + 2), Mathf.Min(h - y0, y1 - y0 + 2));
    }

    // Makes a flat background transparent: the colour in the corners if they all agree, and pure
    // magenta (#FF00FF) anywhere.
    static Image KeyBackground(Image src)
    {
        var img = (Image)src.Duplicate();
        int w = img.GetWidth(), h = img.GetHeight();
        Color c0 = img.GetPixel(0, 0);
        bool flat = c0.A > 0.9f;
        foreach (var (x, y) in new[] { (w - 1, 0), (0, h - 1), (w - 1, h - 1) })
            flat &= Close(img.GetPixel(x, y), c0, 0.08f);
        var magenta = new Color(1f, 0f, 1f);
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                Color c = img.GetPixel(x, y);
                if ((flat && Close(c, c0, 0.1f)) || Close(c, magenta, 0.18f))
                    img.SetPixel(x, y, new Color(0, 0, 0, 0));
            }
        return img;
    }

    static bool Close(Color a, Color b, float tolerance) =>
        Mathf.Abs(a.R - b.R) < tolerance && Mathf.Abs(a.G - b.G) < tolerance && Mathf.Abs(a.B - b.B) < tolerance;

    static IEnumerable<string> Prepend(string first, string[] rest)
    {
        yield return first;
        foreach (var r in rest) yield return r;
    }

    // ---------- People ----------

    public struct PersonLook
    {
        public float Height;          // metres
        public float HeadScale;       // 1 adult, bigger for children
        public Color Skin, Shirt, Pants, Hair;
        public bool LongHair, Skirt, Belly, Baby;
    }

    public static PersonLook FromBody(Body.Look b, bool baby = false) => new()
    {
        Height = b.Height, HeadScale = b.HeadScale, Skin = b.Skin, Shirt = b.Shirt, Pants = b.Pants, Hair = b.Hair,
        LongHair = b.LongHair, Skirt = b.Skirt, Belly = b.Belly, Baby = baby
    };

    // The animation frames of a person: from Art/<sheet>.png if it exists, otherwise drawn.
    public static Texture2D[] Person(string sheet, PersonLook look)
    {
        string key = $"{sheet}_{look.Height:F2}_{look.Belly}_{look.Baby}";
        if (FrameCache.TryGetValue(key, out var frames))
            return frames;
        frames = new Texture2D[PersonFrames];
        int row = sheet switch { "daughter" => 0, "son" => 1, "baby" => 2, "wife" => 3, _ => 4 };
        Image grid = LoadArt("family_sprite_1");
        Image art = grid == null ? LoadArt(sheet) : null;
        if (grid != null)
        {
            // One row of the 7 x 5 family grid, found from the picture itself: rows and frames
            // are cut where the gaps between figures are (the figures are not evenly spaced, so
            // equal slices would cut heads off). All frames share the row's height and one width,
            // centred on each figure, and one scale - so the feet stay put and a jump does not
            // shrink him.
            int height = look.Baby ? Mathf.RoundToInt(13 * Px) : Mathf.Max(8, Mathf.RoundToInt(look.Height * Ppm));
            var rows = Bands(grid, new Rect2I(0, 0, grid.GetWidth(), grid.GetHeight()), false, 5);
            var band = rows[Mathf.Min(row, rows.Count - 1)];
            var rowRect = new Rect2I(0, band.X, grid.GetWidth(), band.Y - band.X);
            var cols = Bands(grid, rowRect, true, PersonFrames);
            int frameW = 0;
            foreach (var c in cols)
                frameW = Mathf.Max(frameW, c.Y - c.X);
            frameW += 4;
            var cells = new Image[PersonFrames];
            for (int i = 0; i < PersonFrames; i++)
            {
                var c = cols[Mathf.Min(i, cols.Count - 1)];
                int centre = (c.X + c.Y) / 2;
                int x0 = Mathf.Clamp(centre - frameW / 2, 0, grid.GetWidth() - frameW);
                cells[i] = grid.GetRegion(new Rect2I(x0, rowRect.Position.Y, frameW, rowRect.Size.Y));
            }
            // Height from the idle frame, so every frame is drawn at the same scale.
            Rect2I idle = SolidRect(cells[0]);
            float scale = height / (float)Mathf.Max(1, idle.Size.Y);
            for (int i = 0; i < PersonFrames; i++)
            {
                int w = Mathf.Max(1, Mathf.RoundToInt(cells[i].GetWidth() * scale));
                int h = Mathf.Max(1, Mathf.RoundToInt(cells[i].GetHeight() * scale));
                Image img = Shrink(cells[i], w, h);
                HardenAlpha(img, 0.55f);
                // Trim the empty rows under the feet so the sprite stands on its bottom edge.
                Rect2I used = img.GetUsedRect();
                if (used.Size.Y > 0)
                    img = img.GetRegion(new Rect2I(0, 0, img.GetWidth(), used.End.Y));
                frames[i] = ImageTexture.CreateFromImage(Outlined(img));
            }
        }
        else if (art != null)
        {
            // Each frame keyed, trimmed and scaled to the person's height at this age; a single
            // picture serves for every frame.
            int height = Mathf.Max(8, Mathf.RoundToInt(look.Height * Ppm));
            bool strip = art.GetWidth() >= art.GetHeight() * 2;
            int w = strip ? art.GetWidth() / PersonFrames : art.GetWidth();
            for (int i = 0; i < PersonFrames; i++)
            {
                Image frame = strip ? art.GetRegion(new Rect2I(i * w, 0, w, art.GetHeight())) : art;
                frames[i] = ImageTexture.CreateFromImage(Prepare(frame, height));
            }
        }
        else
        {
            for (int i = 0; i < PersonFrames; i++)
                frames[i] = ImageTexture.CreateFromImage(DrawPerson(look, i));
        }
        FrameCache[key] = frames;
        return frames;
    }

    // A person seen from the side, facing right, feet on the bottom row.
    static Image DrawPerson(PersonLook look, int frame)
    {
        int h = Mathf.Max(8, Mathf.RoundToInt(look.Height * Ppm));
        const int w = 16;
        var img = Image.CreateEmpty(w, h + 2, false, Image.Format.Rgba8);
        int cx = w / 2;

        if (look.Baby)
        {
            // Swaddled bundle with a little face.
            Ellipse(img, cx, h - 3, 4, 3, look.Shirt);
            Ellipse(img, cx + 3, h - 5, 2, 2, look.Skin);
            img.SetPixel(cx + 4, h - 6, new Color(0.1f, 0.07f, 0.05f));
            return Outlined(img);
        }

        int headD = Mathf.Max(4, Mathf.RoundToInt(h * 0.23f * (1f + (look.HeadScale - 1f) * 0.5f)));
        int top = 1;
        int torsoTop = top + headD;
        int torsoLen = Mathf.Max(3, Mathf.RoundToInt((h - headD) * 0.42f));
        int hip = torsoTop + torsoLen;
        int legLen = h + 1 - hip;
        int tw = Mathf.Max(3, Mathf.RoundToInt(h * 0.17f));
        int tx = cx - tw / 2;

        var dark = new Color(0.1f, 0.07f, 0.05f);
        var shoe = new Color(0.22f, 0.15f, 0.1f);

        // Legs: back leg darker; walking frames swing them.
        int[] side = { 0, 1, 0, -1, 0, 0, 0 };
        int s = frame >= 1 && frame <= 4 ? side[frame] * (frame % 2 == 1 ? 1 : 2) : 0;
        int legW = h >= 20 ? 2 : 1;
        if (frame == 5)
        {
            // Jumping: knees up.
            Rect(img, tx, hip, legW, legLen - 2, look.Pants.Darkened(0.25f));
            Rect(img, tx + tw - legW, hip, legW, legLen - 3, look.Pants);
            Rect(img, tx + tw - legW, hip + legLen - 4, legW + 2, 1, shoe);
            Rect(img, tx, hip + legLen - 3, legW + 2, 1, shoe);
        }
        else
        {
            int back = cx - legW + (-s), front = cx - legW / 2 + s;
            Rect(img, back, hip, legW, legLen - 1, look.Pants.Darkened(0.25f));
            Rect(img, back, hip + legLen - 1, legW + 1, 1, shoe);
            Rect(img, front, hip, legW, legLen - 1, look.Pants);
            Rect(img, front, hip + legLen - 1, legW + 1, 1, shoe);
        }

        // Skirt over the legs.
        if (look.Skirt)
            for (int y = 0; y < legLen * 0.6f; y++)
            {
                int half = tw / 2 + y / 3;
                Rect(img, cx - half, hip + y, half * 2 + 1, 1, look.Pants);
            }

        // Torso, belly.
        Rect(img, tx, torsoTop, tw, torsoLen, look.Shirt);
        if (look.Belly)
            Rect(img, tx + tw, torsoTop + torsoLen / 2 - 1, 2, torsoLen / 2 + 1, look.Shirt);

        // Head: skin, hair on top and the back (left), an eye to the right.
        Ellipse(img, cx, top + headD / 2, headD / 2, headD / 2, look.Skin);
        Rect(img, cx - headD / 2, top, headD, Mathf.Max(1, headD / 3), look.Hair);
        Rect(img, cx - headD / 2, top, Mathf.Max(1, headD / 3), headD - 1, look.Hair);
        if (look.LongHair)
            Rect(img, cx - headD / 2, top + headD / 2, 2, headD / 2 + torsoLen / 2, look.Hair);
        img.SetPixel(Mathf.Min(w - 1, cx + headD / 2 - 1), top + headD / 2, dark);

        // Front arm: swinging when walking, up when waving.
        int armTop = torsoTop + 1;
        int armLen = Mathf.Max(3, torsoLen);
        if (frame == 6)
        {
            Rect(img, cx + 1, Mathf.Max(0, armTop - armLen), 1, armLen + 1, look.Shirt);
            img.SetPixel(cx + 1, Mathf.Max(0, armTop - armLen), look.Skin);
        }
        else
        {
            int ax = cx + (frame >= 1 && frame <= 4 ? -side[frame] : 0);
            Rect(img, ax, armTop, 1, armLen - 1, look.Shirt.Darkened(0.1f));
            img.SetPixel(Mathf.Clamp(ax, 0, w - 1), Mathf.Min(h + 1, armTop + armLen - 1), look.Skin);
        }
        return Outlined(img);
    }

    // The basket on his back, filling up: an empty basket and a full one.
    public static Texture2D Basket(bool full) => Get(full ? "basket_full" : "basket", () =>
    {
        var img = Image.CreateEmpty(7, 8, false, Image.Format.Rgba8);
        var wicker = new Color(0.62f, 0.45f, 0.24f);
        for (int y = 2; y < 8; y++)
            for (int x = y >= 6 ? 1 : 0; x < (y >= 6 ? 6 : 7); x++)
                img.SetPixel(x, y, (x + y) % 2 == 0 ? wicker : wicker.Darkened(0.25f));
        if (full)
        {
            Ellipse(img, 3, 2, 3, 2, new Color(0.4f, 0.6f, 0.25f));
            img.SetPixel(2, 1, new Color(0.85f, 0.2f, 0.25f));
            img.SetPixel(4, 2, new Color(0.95f, 0.7f, 0.2f));
        }
        return Outlined(img);
    });

    // ---------- Plants and rocks ----------

    static (Color main, Color light, Color dark, bool snow, bool bare, Color? blossom) Palette(string kind, string season) => (kind, season) switch
    {
        ("pine", "winter") => (new Color(0.2f, 0.36f, 0.3f), new Color(0.3f, 0.46f, 0.38f), new Color(0.12f, 0.24f, 0.2f), true, false, null),
        ("pine", _) => (new Color(0.16f, 0.4f, 0.24f), new Color(0.26f, 0.54f, 0.3f), new Color(0.09f, 0.26f, 0.16f), false, false, null),
        (_, "spring") => (new Color(0.42f, 0.66f, 0.26f), new Color(0.58f, 0.78f, 0.34f), new Color(0.28f, 0.48f, 0.2f), false, false, new Color(0.98f, 0.72f, 0.82f)),
        (_, "autumn") => (new Color(0.86f, 0.46f, 0.14f), new Color(0.96f, 0.7f, 0.22f), new Color(0.6f, 0.26f, 0.1f), false, false, null),
        (_, "winter") => (new Color(0.5f, 0.38f, 0.26f), new Color(0.6f, 0.48f, 0.34f), new Color(0.36f, 0.26f, 0.18f), true, kind == "round", null),
        _ => (new Color(0.28f, 0.54f, 0.22f), new Color(0.42f, 0.66f, 0.26f), new Color(0.17f, 0.38f, 0.16f), false, false, null),
    };

    static readonly Color Snow = new(0.94f, 0.96f, 1f);
    static readonly Color Bark = new(0.4f, 0.26f, 0.15f);

    // A pine `size` (0 small .. 2 tall) for the season.
    public static Texture2D Pine(int size, string season) => Get($"pine_{size}_{season}", () =>
    {
        int h = size switch { 0 => 44, 1 => 70, _ => 104 };
        int w = (int)(h * 0.5f) | 1;
        var img = Image.CreateEmpty(w, h, false, Image.Format.Rgba8);
        var (main, light, dark, snow, _, _) = Palette("pine", season);
        int cx = w / 2;
        int trunkH = (int)(h * 0.16f);
        Rect(img, cx - 1, h - trunkH, Mathf.Max(2, w / 10), trunkH, Bark);
        float crownH = h - trunkH;
        float[] tierScale = { 1f, 0.78f, 0.56f };
        for (int tier = 0; tier < 3; tier++)
        {
            float th = crownH * 0.48f;
            int bottom = (int)(h - trunkH - tier * crownH * 0.27f);
            int topY = (int)(bottom - th);
            for (int y = Mathf.Max(topY, 0); y < bottom; y++)
            {
                float k = (y - topY) / th;
                int half = (int)(k * (w / 2 - 1) * tierScale[tier]);
                for (int x = cx - half; x <= cx + half; x++)
                {
                    Color c = x < cx - half * 0.35f ? light : x > cx + half * 0.4f ? dark : main;
                    if (snow && (y - topY < 2 + tier || (x + y * 3) % 7 == 0 && k < 0.5f)) c = Snow;
                    img.SetPixel(x, y, c);
                }
            }
        }
        return Outlined(img);
    }, $"pine_2_{season}", $"pine_{size}");

    // A round broadleaf tree for the season (bare branches in winter, blossom in spring).
    public static Texture2D RoundTree(int size, string season) => Get($"round_{size}_{season}", () =>
    {
        int h = size == 0 ? 40 : 56;
        int w = (int)(h * 0.8f) | 1;
        var img = Image.CreateEmpty(w, h, false, Image.Format.Rgba8);
        var (main, light, dark, snow, bare, blossom) = Palette("round", season);
        int cx = w / 2, r = (int)(h * 0.33f), cy = r + 1;
        Rect(img, cx - 1, cy, 3, h - cy, Bark);
        if (bare)
        {
            // Branches with snow on them.
            for (int i = 0; i < 5; i++)
            {
                int y0 = cy + r / 2 - i * r / 4;
                int dir = i % 2 == 0 ? 1 : -1;
                for (int k = 0; k < r - i * 2; k++)
                {
                    int x = cx + dir * k, y = y0 - k / 2;
                    if (x < 0 || x >= w || y < 0) break;
                    img.SetPixel(x, y, Bark);
                    if (k % 3 == 0 && y > 0) img.SetPixel(x, y - 1, Snow);
                }
            }
            return Outlined(img);
        }
        var rng = new RandomNumberGenerator { Seed = (ulong)(size * 31 + season.Length) };
        for (int y = -r; y <= r; y++)
            for (int x = -r - 2; x <= r + 2; x++)
            {
                float d = (x * x) / (float)((r + 2) * (r + 2)) + (y * y) / (float)(r * r);
                if (d > 1f + rng.RandfRange(-0.08f, 0.04f)) continue;
                Color c = (x + y < -r * 0.5f) ? light : (x + y > r * 0.6f) ? dark : main;
                if (blossom.HasValue && rng.Randf() < 0.12f) c = blossom.Value;
                img.SetPixel(cx + x, cy + y, c);
            }
        return Outlined(img);
    }, $"round_1_{season}", $"round_{size}");

    public static Texture2D Bush(int variant, string season) => Get($"bush_{variant}_{season}", () =>
    {
        int w = variant == 0 ? 26 : 34, h = variant == 0 ? 16 : 20;
        var img = Image.CreateEmpty(w, h, false, Image.Format.Rgba8);
        var (main, light, dark, snow, _, blossom) = Palette("bush", season);
        if (season == "winter") { main = new Color(0.3f, 0.36f, 0.3f); light = Snow; dark = new Color(0.2f, 0.26f, 0.22f); }
        var rng = new RandomNumberGenerator { Seed = (ulong)(variant * 17 + season.Length) };
        int bumps = variant == 0 ? 3 : 4;
        for (int b = 0; b < bumps; b++)
        {
            int bx = (int)((b + 0.5f) * w / bumps), br = h / 2 - 1 + rng.RandiRange(-1, 1), by = h - br - 1;
            for (int y = -br; y <= br; y++)
                for (int x = -br; x <= br; x++)
                    if (x * x + y * y <= br * br && bx + x >= 0 && bx + x < w && by + y >= 0)
                    {
                        Color c = y < -br / 3 ? light : y > br / 3 ? dark : main;
                        if (snow && y < -br / 2) c = Snow;
                        if (blossom.HasValue && rng.Randf() < 0.06f) c = blossom.Value;
                        img.SetPixel(bx + x, by + y, c);
                    }
        }
        return Outlined(img);
    }, $"bush_1_{season}", $"bush_{variant}");

    public static Texture2D Rock(int variant, string season = "") => Get(season == "winter" ? $"rock_{variant}_snow" : $"rock_{variant}", () =>
    {
        int w = 14 + variant * 8, h = 9 + variant * 4;
        var img = Image.CreateEmpty(w, h, false, Image.Format.Rgba8);
        var main = new Color(0.52f, 0.5f, 0.48f);
        Ellipse(img, w / 2, h - h / 2, w / 2 - 1, h / 2, main);
        Ellipse(img, w / 2 - 2, h / 2 - 1, w / 4, h / 4, main.Lightened(0.25f));
        return Outlined(img);
    }, $"rock_{variant}");

    // ---------- Deep woods ----------

    // Bare tree trunks for the woods, Art/trunk_<level>_<shape>.png: level 0 the darkest, passing
    // in front of him, up to level 3, the palest, far back in the fog (the lightness is painted in).
    // Only the near two levels get the dark outline, so the far ones melt into the mist. There is no
    // drawn placeholder: a level with no pictures simply has no trunks.
    public const int TrunkLevels = 4, TrunkShapes = 5;
    static readonly float[] TrunkMetres = { 11f, 10f, 9f, 8f };

    public static List<Texture2D> Trunks(int level)
    {
        var found = new List<Texture2D>();
        for (int shape = 0; shape < TrunkShapes; shape++)
        {
            string name = $"trunk_{level}_{shape}";
            if (HasArt(name))
                found.Add(GetSized(name, Mathf.RoundToInt(TrunkMetres[level] * 16f), level <= 1,
                    () => Image.CreateEmpty(1, 1, false, Image.Format.Rgba8)));
        }
        return found;
    }

    // A white puff of cloud; tinted by the sky when drawn.
    public static Texture2D Cloud(int variant) => GetSized($"cloud_{variant}", 0, false, () =>
    {
        int w = 60 + variant * 18, h = 22 + variant * 4;
        var img = Image.CreateEmpty(w, h, false, Image.Format.Rgba8);
        var rng = new RandomNumberGenerator { Seed = (ulong)(variant * 101 + 7) };
        int puffs = 4 + variant;
        for (int p = 0; p < puffs; p++)
        {
            int r = rng.RandiRange(h / 4, h / 2 - 1), px = (int)((p + 0.5f) * w / puffs), py = h - r - 2 - rng.RandiRange(0, h / 4);
            Ellipse(img, px, py, r + 2, r, Colors.White);
        }
        for (int x = 0; x < w; x++)
            for (int y = h - 1; y >= 0; y--)
                if (img.GetPixel(x, y).A > 0) { img.SetPixel(x, y, new Color(0.82f, 0.84f, 0.9f)); if (y > 0 && img.GetPixel(x, y - 1).A > 0) img.SetPixel(x, y - 1, new Color(0.9f, 0.91f, 0.95f)); break; }
        return img;
    });

    // ---------- Props at the foot of the mountain ----------

    public static Texture2D Prop(string name) => Get(name, () =>
    {
        var wood = new Color(0.5f, 0.33f, 0.19f);
        var darkWood = new Color(0.3f, 0.19f, 0.11f);
        Image img;
        switch (name)
        {
            case "signpost":
                img = Image.CreateEmpty(18, 34, false, Image.Format.Rgba8);
                Rect(img, 4, 4, 3, 30, darkWood);
                for (int y = 0; y < 7; y++)
                    Rect(img, 1, 5 + y, 13 + Mathf.Min(y, 6 - y), 1, wood);
                break;
            case "lantern":
                img = Image.CreateEmpty(14, 42, false, Image.Format.Rgba8);
                Rect(img, 2, 2, 2, 40, darkWood);
                Rect(img, 2, 2, 9, 2, darkWood);
                Rect(img, 8, 4, 4, 5, new Color(1f, 0.82f, 0.4f));
                Rect(img, 8, 4, 4, 1, darkWood);
                break;
            case "cairn":
                img = Image.CreateEmpty(14, 18, false, Image.Format.Rgba8);
                var stone = new Color(0.6f, 0.59f, 0.57f);
                Ellipse(img, 7, 15, 6, 3, stone);
                Ellipse(img, 7, 10, 5, 2, stone.Lightened(0.1f));
                Ellipse(img, 7, 6, 3, 2, stone);
                Ellipse(img, 7, 3, 2, 1, stone.Lightened(0.15f));
                break;
            default: // log
                img = Image.CreateEmpty(30, 9, false, Image.Format.Rgba8);
                Rect(img, 1, 2, 26, 6, wood);
                Rect(img, 1, 2, 26, 1, wood.Lightened(0.2f));
                Ellipse(img, 27, 5, 2, 3, new Color(0.75f, 0.6f, 0.4f));
                break;
        }
        return Outlined(img);
    });

    // An item as a sprite: Art/item_<id>.png, or the HUD's 9x9 pixel icon.
    public static Texture2D Item(string id) => GetSized($"item_{id}", 13, true, () => PixelArt.ToImage(id));

    // A soft round glow for 2D lights.
    public static Texture2D Glow() => Get("light_glow", () =>
    {
        const int s = 128;
        var img = Image.CreateEmpty(s, s, false, Image.Format.Rgba8);
        for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                float d = new Vector2(x - s / 2f, y - s / 2f).Length() / (s / 2f);
                float a = Mathf.Clamp(1f - d, 0f, 1f);
                img.SetPixel(x, y, new Color(1f, 1f, 1f, a * a));
            }
        return img;
    });

    // ---------- Drawing helpers ----------

    static void Rect(Image img, int x, int y, int w, int h, Color c)
    {
        for (int j = y; j < y + h; j++)
            for (int i = x; i < x + w; i++)
                if (i >= 0 && j >= 0 && i < img.GetWidth() && j < img.GetHeight())
                    img.SetPixel(i, j, c);
    }

    static void Ellipse(Image img, int cx, int cy, int rx, int ry, Color c)
    {
        rx = Mathf.Max(rx, 1); ry = Mathf.Max(ry, 1);
        for (int y = -ry; y <= ry; y++)
            for (int x = -rx; x <= rx; x++)
                if (x * x / (float)(rx * rx) + y * y / (float)(ry * ry) <= 1.05f)
                {
                    int i = cx + x, j = cy + y;
                    if (i >= 0 && j >= 0 && i < img.GetWidth() && j < img.GetHeight())
                        img.SetPixel(i, j, c);
                }
    }

    // A dark one-pixel outline round everything drawn: the classic pixel-art edge.
    static Image Outlined(Image img)
    {
        int w = img.GetWidth(), h = img.GetHeight();
        var copy = (Image)img.Duplicate();
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                if (img.GetPixel(x, y).A > 0.5f) continue;
                Color? n = null;
                foreach (var (dx, dy) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
                {
                    int i = x + dx, j = y + dy;
                    if (i >= 0 && j >= 0 && i < w && j < h && img.GetPixel(i, j).A > 0.5f) { n = img.GetPixel(i, j); break; }
                }
                if (n.HasValue)
                    copy.SetPixel(x, y, new Color(n.Value.R * 0.35f, n.Value.G * 0.32f, n.Value.B * 0.35f, 1f));
            }
        return copy;
    }
}
