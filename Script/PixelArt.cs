using Godot;
using System.Collections.Generic;

// 9x9 pixel sprites for the HUD, some with several animation frames, written as text: each
// character is a palette colour, '.' is see-through. Frame(name, time) picks the frame for the
// moment, at 6 frames a second.
public static class PixelArt
{
    public const int Size = 9;
    public const float Fps = 6f;

    static readonly Dictionary<char, Color> Palette = new()
    {
        ['k'] = new Color("1a1420"), ['w'] = new Color("fff7e4"), ['l'] = new Color("c9c6d8"), ['d'] = new Color("7d7a8c"),
        ['r'] = new Color("e0384b"), ['R'] = new Color("8e1c33"), ['p'] = new Color("f28bb2"), ['o'] = new Color("f08a2e"),
        ['y'] = new Color("ffd75e"), ['g'] = new Color("5cbf4a"), ['G'] = new Color("2c6e3a"), ['b'] = new Color("a46a3a"),
        ['B'] = new Color("5a3620"), ['s'] = new Color("f2c29b"), ['h'] = new Color("3a2418"), ['c'] = new Color("9ee6ff"),
        ['C'] = new Color("3d7fd6"), ['m'] = new Color("b48cff"),
    };

    static readonly Dictionary<string, string[][]> Sprites = new()
    {
        ["sun"] = new[]
        {
            new[] { "y...y...y", ".y.....y.", "...ooo...", "..oyyyo..", "y.oyyyo.y", "..oyyyo..", "...ooo...", ".y.....y.", "y...y...y" },
            new[] { "....y....", "....y....", "...ooo...", "..oyyyo..", "yyoyyyoyy", "..oyyyo..", "...ooo...", "....y....", "....y...." },
        },
        ["moon"] = new[]
        {
            new[] { "...lll...", "..lll....", ".lll.....", ".lll.....", ".lll...w.", ".lll.....", ".llll....", "..lllll..", "...lll..." },
            new[] { "...lll...", "..lll..w.", ".lll.....", ".lll.....", ".lll.....", ".lll.....", ".llll....", "..lllll..", "...lll..." },
        },
        ["heart"] = new[]
        {
            new[] { ".rr...rr.", "rwrr.rrrr", "rrrrrrrrr", "rrrrrrrrr", ".rrrrrrR.", "..rrrrR..", "...rrR...", "....R....", "........." },
            new[] { ".........", "..rr.rr..", ".rwrrrrr.", ".rrrrrrr.", "..rrrrR..", "...rrR...", "....R....", ".........", "........." },
        },
        ["food"] = new[]
        {
            new[] { "..l...l..", "...l.l...", "...www...", "..wwwww..", "ooooooooo", ".bbbbbbb.", "..bbbbb..", "...bbb...", "........." },
            new[] { "...l...l.", "..l...l..", "...www...", "..wwwww..", "ooooooooo", ".bbbbbbb.", "..bbbbb..", "...bbb...", "........." },
        },
        ["fire"] = new[]
        {
            new[] { "....o....", "...oo....", "...ooo.o.", "..oyyoo..", ".ooyyyoo.", ".oyywyyo.", ".oyywyyo.", "..oyyyo..", "..BBBBB.." },
            new[] { "...o.....", "....oo...", ".o.ooo...", "..ooyyo..", ".ooyyyoo.", ".oyywyyo.", ".oyywyyo.", "..oyyyo..", "..BBBBB.." },
            new[] { "....o....", "....o.o..", "...ooo...", "..oyyoo..", "..oyyyoo.", ".oyyyyyo.", ".oyywyyo.", "..oyyyo..", "..BBBBB.." },
        },
        ["bolt"] = new[]
        {
            new[] { ".....yy..", "....yy...", "...yy....", "..yyyyy..", ".....yy..", "....yy...", "...yy....", "..yy.....", "........." },
            new[] { ".....ww..", "....yy...", "...yy....", "..yyyyy..", ".....yy..", "....yy...", "...yy....", "..yy.....", "........." },
        },
        ["basket"] = new[]
        {
            new[] { ".........", "..bbbbb..", ".b.....b.", "BBBBBBBBB", "BbBbBbBbB", ".BbBbBbB.", ".BbBbBbB.", "..BBBBB..", "........." },
        },
        ["house"] = new[]
        {
            new[] { "....R....", "...RrR...", "..RrrrR..", ".RrrrrrR.", "RRRRRRRRR", ".bbbbbbb.", ".bybbBBb.", ".bbbbBBb.", ".bbbbBBb." },
            new[] { "....R....", "...RrR...", "..RrrrR..", ".RrrrrrR.", "RRRRRRRRR", ".bbbbbbb.", ".bobbBBb.", ".bbbbBBb.", ".bbbbBBb." },
        },
        ["mountain"] = new[]
        {
            new[] { "....w....", "...www...", "..wdddw..", "..ddddd..", ".ddddddd.", ".dddGddd.", "dddGGGddd", "ddGGGGGdd", "GGGGGGGGG" },
            new[] { "....w....", "...wwd...", "..wdddw..", "..ddddd..", ".ddddddd.", ".dddGddd.", "dddGGGddd", "ddGGGGGdd", "GGGGGGGGG" },
        },
        ["cloud"] = new[]
        {
            new[] { ".........", "...ww....", "..wwww...", ".wwwwwww.", "wwwwwwwww", "lwwwwwwwl", ".lllllll.", ".........", "........." },
            new[] { ".........", "....ww...", "..wwwww..", ".wwwwwww.", "wwwwwwwww", "lwwwwwwwl", ".lllllll.", ".........", "........." },
        },
        ["rain"] = new[]
        {
            new[] { "..lll....", ".lllll...", "llllllll.", "dddddddd.", ".........", ".C..C..C.", "C..C..C..", ".........", ".C..C..C." },
            new[] { "..lll....", ".lllll...", "llllllll.", "dddddddd.", ".C..C..C.", ".........", ".C..C..C.", "C..C..C..", "........." },
            new[] { "..lll....", ".lllll...", "llllllll.", "dddddddd.", "C..C..C..", ".C..C..C.", ".........", ".C..C..C.", "C..C..C.." },
        },
        ["snow"] = new[]
        {
            new[] { "..lll....", ".lllll...", "llllllll.", "dddddddd.", ".........", ".w...w...", "...w...w.", ".w...w...", "........." },
            new[] { "..lll....", ".lllll...", "llllllll.", "dddddddd.", "...w...w.", ".........", ".w...w...", "...w...w.", ".w...w..." },
        },
        // Dug out of the earth: the top shows above the ground until he digs it up.
        ["ginseng"] = new[] { new[] { "...rRr...", ".g..r..g.", "ggg.G.ggg", "..ggGgg..", "....G....", "...sss...", "..ssbss..", ".s.sbs.s.", ".s..s..s." } },
        ["bambooshoot"] = new[] { new[] { "....g....", "....G....", "...yGb...", "...bBb...", "..ybBby..", "..bBbBb..", ".ybBbBby.", ".bBbBbBb.", "..wwwww.." } },
        ["pinenut"] = new[] { new[] { "....G....", "...bBb...", "..bBbBb..", "..BbBbB..", "..bBbBb..", "..BbBbB..", "...bBb...", "....b....", "........." } },
        // The rare goods of the deep forest; agarwood is dug out of a dead tree.
        ["lingzhi"] = new[] { new[] { ".........", "..yyyyy..", ".yRRRRRy.", "yRrrrrrRy", "yRrRrRrRy", ".RRRRRRR.", "....b....", "....b....", "...BBB..." } },
        ["orchid"] = new[] { new[] { "...mmm...", "..mmwmm..", "...mpm...", "....G.mm.", "...G.mwm.", "..G...m..", "..G......", ".gg.gg...", "..ggg...." } },
        ["agarwood"] = new[] { new[] { "....h....", "...hhb...", "..hBhBb..", ".hBkhBbb.", ".BhBkhBb.", ".hkBhBkh.", "..BhkBh..", "...hBh...", "........." } },
        ["check"] = new[]
        {
            new[] { ".........", ".......g.", "......gg.", ".g...gg..", ".gg.gg...", "..ggg....", "...g.....", ".........", "........." },
        },
        ["star"] = new[]
        {
            new[] { "....y....", "....y....", "...yyy...", "yyyywyyyy", ".yyyyyyy.", "..yyyyy..", "..yy.yy..", ".yy...yy.", "........." },
            new[] { ".........", "....y....", "...yyy...", ".yyywyyy.", "..yyyyy..", "..yy.yy..", ".y.....y.", ".........", "........." },
        },
        // Items.
        ["berry"] = new[] { new[] { "....G....", "...GG....", "..r..r...", ".rwr.rwr.", ".rrr.rrr.", "..r.r.r..", "...rwr...", "...rrr...", "....r...." } },
        ["mushroom"] = new[] { new[] { ".........", "..ooooo..", ".owoooow.", "ooooowooo", "ooooooooo", "...www...", "...www...", "...www...", "..wwwww.." } },
        ["firewood"] = new[] { new[] { ".........", ".........", ".bbbbbbo.", "bBbBbBoyo", "bbbbbbooo", "bBbBbBoyo", ".bbbbbbo.", ".........", "........." } },
        ["herb"] = new[] { new[] { "....g....", "..g.g.g..", "..gggg...", ".g.gg.g..", "..g.gg...", "...gg.g..", "....G....", "....G....", "....G...." } },
        ["flower"] = new[]
        {
            new[] { "...ppp...", "..ppypp..", "...ppp...", "....g....", "..g.g....", "...gg.g..", "....gg...", "....g....", "....g...." },
            new[] { "..ppp....", ".ppypp...", "..ppp....", "...g.....", "..gg.....", "...gg.g..", "....gg...", "....g....", "....g...." },
        },
        ["honey"] = new[] { new[] { "..BBBBB..", "...bbb...", "..oyyyo..", ".oyyyyyo.", ".oywyyyo.", ".oyyyyyo.", ".oyyyyyo.", "..ooooo..", "........." } },
        ["feather"] = new[] { new[] { "......lw.", ".....lww.", "....lww..", "...lww...", "..lww....", ".lww.....", ".dw......", "d........", "........." } },
        ["crystal"] = new[]
        {
            new[] { "....c....", "...cwc...", "..cwccc..", ".cwcccCc.", ".cccccCc.", "..cccCc..", "...cCc...", "....c....", "........." },
            new[] { "....c....", "...ccc...", "..ccccw..", ".cccccwc.", ".cccccCc.", "..cccCc..", "...cCc...", "....c....", "........." },
        },
        // Portraits.
        ["man"] = new[] { new[] { "..hhhhh..", ".hhhhhhh.", ".hsssssh.", "..sksks..", "..sssss..", "..ssrss..", "...sss...", "..CCCCC..", ".CCCCCCC." } },
        ["wife"] = new[] { new[] { "..hhhhh..", ".hhhhhhh.", "hhssssshh", "hhskskshh", "hhssssshh", "hhsspsshh", "hh.sss.hh", "h..rrr..h", ".rrrrrrr." } },
        ["daughter"] = new[] { new[] { "...hhh...", "h.hhhhh.h", "hhssssshh", "h.sksks.h", "..sssss..", "..sspss..", "...sss...", "..ppppp..", ".ppppppp." } },
        ["son"] = new[] { new[] { ".........", "..hhhhh..", ".hhhhhhh.", ".hsksksh.", "..sssss..", "..ssrss..", "...sss...", "..ggggg..", ".ggggggg." } },
        ["baby"] = new[] { new[] { ".........", ".........", "...hhh...", "..sssss..", "..sksks..", "..sssss..", "..wwwww..", ".wwwwwww.", ".wwwwwww." } },
    };

    public static bool Has(string name) => Sprites.ContainsKey(name);

    // The sprite (first frame) as an image, for use as a texture in the 2D world.
    public static Image ToImage(string name)
    {
        var img = Image.CreateEmpty(Size, Size, false, Image.Format.Rgba8);
        if (!Sprites.TryGetValue(name, out var frames))
            return img;
        string[] rows = frames[0];
        for (int y = 0; y < rows.Length; y++)
            for (int x = 0; x < rows[y].Length; x++)
                if (Palette.TryGetValue(rows[y][x], out var c))
                    img.SetPixel(x, y, c);
        return img;
    }

    public static int Frame(string name, double time) =>
        Sprites.TryGetValue(name, out var frames) ? (int)(time * Fps) % frames.Length : 0;

    // Draws a sprite with its top-left at pos, each art pixel `scale` screen pixels.
    // blink swaps eyes for skin (portraits blinking); tint multiplies every colour.
    public static void Draw(CanvasItem canvas, string name, Vector2 pos, int scale, double time, bool blink = false, Color? tint = null)
    {
        if (!Sprites.TryGetValue(name, out var frames))
            return;
        string[] rows = frames[(int)(time * Fps) % frames.Length];
        Color t = tint ?? Colors.White;
        float x0 = Mathf.Round(pos.X), y0 = Mathf.Round(pos.Y);
        for (int y = 0; y < rows.Length; y++)
        {
            string row = rows[y];
            for (int x = 0; x < row.Length; x++)
            {
                char c = row[x];
                if (c == '.') continue;
                if (blink && c == 'k') c = 's';
                if (Palette.TryGetValue(c, out var col))
                    canvas.DrawRect(new Rect2(x0 + x * scale, y0 + y * scale, scale, scale), col * t);
            }
        }
    }

    // A chunky panel: dark fill, light border with the corners knocked off, and a drop shadow.
    public static void Panel(CanvasItem canvas, Rect2 r, int px, Color? border = null)
    {
        Color edge = border ?? new Color("f3d9a4");
        var fill = new Color(0.09f, 0.07f, 0.12f, 0.86f);
        var shadow = new Color(0f, 0f, 0f, 0.45f);
        canvas.DrawRect(new Rect2(r.Position + new Vector2(px, px) * 1.5f, r.Size), shadow);
        canvas.DrawRect(new Rect2(r.Position.X + px, r.Position.Y + px, r.Size.X - 2 * px, r.Size.Y - 2 * px), fill);
        // Border, one art pixel thick, corners cut.
        canvas.DrawRect(new Rect2(r.Position.X + px, r.Position.Y, r.Size.X - 2 * px, px), edge);
        canvas.DrawRect(new Rect2(r.Position.X + px, r.End.Y - px, r.Size.X - 2 * px, px), edge);
        canvas.DrawRect(new Rect2(r.Position.X, r.Position.Y + px, px, r.Size.Y - 2 * px), edge);
        canvas.DrawRect(new Rect2(r.End.X - px, r.Position.Y + px, px, r.Size.Y - 2 * px), edge);
        // Inner highlight along the top.
        canvas.DrawRect(new Rect2(r.Position.X + 2 * px, r.Position.Y + px, r.Size.X - 4 * px, px), new Color(1f, 1f, 1f, 0.07f));
    }

    // A segmented bar: `segments` blocks, filled for value 0..1. Blinks when nearly empty.
    public static void Bar(CanvasItem canvas, Vector2 pos, int segments, float value, Color color, int px, double time)
    {
        int filled = Mathf.Clamp(Mathf.CeilToInt(value * segments - 0.001f), 0, segments);
        bool warn = value < 0.2f && ((int)(time * 4) % 2 == 0);
        for (int i = 0; i < segments; i++)
        {
            var r = new Rect2(pos.X + i * 3 * px, pos.Y, 2 * px, 5 * px);
            Color c = i < filled ? (warn ? new Color("fff7e4") : color) : new Color(1f, 1f, 1f, 0.12f);
            canvas.DrawRect(r, c);
            if (i < filled)
                canvas.DrawRect(new Rect2(r.Position, new Vector2(r.Size.X, px)), new Color(1f, 1f, 1f, 0.35f));
        }
    }

    // A pixel arrow pointing at `angle` (radians, 0 = up the screen, clockwise), size x size art pixels.
    public static void Arrow(CanvasItem canvas, Vector2 centre, float angle, int size, int px, Color color)
    {
        float half = size * 0.5f;
        float s = Mathf.Sin(angle), c = Mathf.Cos(angle);
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                // Rotate the pixel back into the arrow's own frame, pointing up.
                float u = x + 0.5f - half, v = y + 0.5f - half;
                float ax = u * c + v * s, ay = -u * s + v * c;
                bool head = ay < 0f && ay > -half && Mathf.Abs(ax) < (ay + half) * 0.8f;
                bool shaft = ay >= 0f && ay < half * 0.9f && Mathf.Abs(ax) < half * 0.22f;
                if (head || shaft)
                    canvas.DrawRect(new Rect2(Mathf.Round(centre.X + (x - half) * px), Mathf.Round(centre.Y + (y - half) * px), px, px), color);
            }
    }
}
