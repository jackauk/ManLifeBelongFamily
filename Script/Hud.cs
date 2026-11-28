using Godot;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

// The pixel-art HUD, drawn square by square every frame:
//   top left    the man, his basket (weight and what is in it) and his stamina
//   top centre  the day, the clock and the sun (or moon) crossing the sky
//   top right   the family's food, warmth and joy, and what each of them wishes for today
//   bottom      the action prompt with a bouncing key, a compass to the foot of the mountain,
//               the controls (H)
// Indoors (morning, supper, night) only the day and the family are shown.
// Messages slide in under the clock; the evening tale types itself out; days end with a
// dithered fade to black.
public partial class Hud : Control
{
    const int Px = 3;                                     // screen pixels per art pixel for sprites and panels
    const int Text = 2;                                   // font scale for most text
    const int Title = 3;                                  // font scale for headings

    static readonly Color Ink = new("fff7e4"), Dim = new("b8a98c"), Gold = new("ffd75e"), Warn = new("ff7a5c"),
        FoodCol = new("f0a64a"), WarmCol = new("ff6a3a"), JoyCol = new("ff5c8a"), StamCol = new("ffd75e"), LoadCol = new("c58a52");

    public Climber Man;
    public Family Family;
    public DayCycle Day;
    public Climb2D World;
    public GameConfig Config;
    public Weather Weather;
    public string Season = "spring";
    public int DayNumber = 1;
    public string Prompt;
    public string PromptKey = "E";
    public float PromptProgress = -1f;                    // 0..1: a bar under the prompt (digging); < 0 none
    public string Prompt2;                                // a second choice, shown above the first
    public string PromptKey2 = "F";
    public bool WifeHome;                                 // she has gone home instead of waiting (he told her in the morning)
    public bool ShowHelp = true;
    public bool Indoors;
    public string Status;                                 // replaces the time-of-day status when set

    class Toast { public string Text; public float Age; public float Life; public Color Color; }
    readonly List<Toast> toasts = new();

    class Bubble { public Node Anchor; public System.Func<Vector2?> Where; public string Text; public float Age; public float Life; }
    readonly List<Bubble> bubbles = new();
    static Hud instance;

    bool eveningOpen;
    float eveningAge;
    string eveningTitle = "";
    string eveningFooter = "";
    List<string> eveningLines = new();
    float fade;                                           // 0 clear, 1 black
    double time;

    static readonly float[] Bayer = { 0f, 8f, 2f, 10f, 12f, 4f, 14f, 6f, 3f, 11f, 1f, 9f, 15f, 7f, 13f, 5f };

    public override void _EnterTree() => instance = this;

    // A pixel speech bubble over someone in the house (3D, offset above their feet), for a few seconds.
    public static void Say3D(Node3D anchor, Vector3 offset, string text, float seconds) =>
        Add(anchor, () => anchor.IsVisibleInTree() && PixelView.ToScreen(anchor.GlobalTransform * offset, out Vector2 p) ? p : null, text, seconds);

    // A pixel speech bubble over someone outdoors (2D, offset in world pixels from their feet).
    public static void Say2D(Node2D anchor, Vector2 offset, string text, float seconds) =>
        Add(anchor, () => anchor.IsVisibleInTree() ? Climb2D.ToScreen(anchor.GlobalPosition + offset) : null, text, seconds);

    static void Add(Node anchor, System.Func<Vector2?> where, string text, float seconds)
    {
        if (instance == null || anchor == null)
            return;
        instance.bubbles.RemoveAll(b => b.Anchor == anchor);
        instance.bubbles.Add(new Bubble { Anchor = anchor, Where = where, Text = text, Life = seconds });
    }

    public static void ClearBubbles() => instance?.bubbles.Clear();

    public override void _Ready()
    {
        SetAnchorsPreset(LayoutPreset.FullRect);
        MouseFilter = MouseFilterEnum.Ignore;
    }

    public override void _Process(double delta)
    {
        time += delta;
        float dt = (float)delta;
        foreach (var t in toasts)
            t.Age += dt;
        toasts.RemoveAll(t => t.Age > t.Life);
        foreach (var b in bubbles)
            b.Age += dt;
        bubbles.RemoveAll(b => b.Age > b.Life || !IsInstanceValid(b.Anchor) || !b.Anchor.IsInsideTree());
        if (eveningOpen)
            eveningAge += dt;
        QueueRedraw();
    }

    public void ShowToast(string text, Color? color = null, float seconds = 5f)
    {
        toasts.Add(new Toast { Text = text, Life = seconds, Color = color ?? Ink });
        if (toasts.Count > 4)
            toasts.RemoveAt(0);
    }

    public void ShowEvening(string title, List<string> lines, string footer)
    {
        eveningTitle = title;
        eveningFooter = footer;
        eveningLines = lines;
        eveningAge = 0f;
        eveningOpen = true;
    }

    public void HideEvening() => eveningOpen = false;

    // True once the whole evening tale has been typed out.
    public bool EveningDone => eveningOpen && TypedChars() >= eveningLines.Sum(l => l.Length);

    public void SkipTyping() => eveningAge = 1000f;

    public async Task FadeTo(float target, float seconds)
    {
        float start = fade;
        for (float t = 0f; t < seconds; t += (float)GetProcessDeltaTime())
        {
            fade = Mathf.Lerp(start, target, t / seconds);
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        }
        fade = target;
    }

    public override void _Draw()
    {
        if (Man == null || Family == null || Day == null)
            return;
        Vector2 size = GetViewportRect().Size;
        if (!Indoors)
            DrawBasket();
        DrawDay(size);
        DrawFamily(size);
        DrawToasts(size);
        DrawPrompt(size);
        if (!Indoors)
        {
            DrawCompass(size);
            if (ShowHelp)
                DrawHelp(size);
        }
        if (eveningOpen)
            DrawEvening(size);
        DrawBubbles(size);
        if (fade > 0f)
            DrawFade(size);
    }

    void DrawBasket()
    {
        var items = Man.Basket.GroupBy(i => i.Id).Select(g => (g.First(), g.Count())).ToList();
        int rows = Mathf.Max(1, (items.Count + 3) / 4);
        var r = new Rect2(12, 12, 276, 112 + rows * 26);
        PixelArt.Panel(this, r, Px);
        float x = r.Position.X + 4 * Px, y = r.Position.Y + 4 * Px;

        PixelArt.Draw(this, "man", new Vector2(x, y), Px, time, Blink(0.3));
        PixelFont.Draw(this, "YOU", new Vector2(x + 34, y), Text, Gold);
        float load = Man.Load;
        string loadText = $"{load:0.0}/{Man.Capacity:0} KG";
        PixelFont.Draw(this, loadText, new Vector2(r.End.X - 4 * Px - PixelFont.Width(loadText, Text), y), Text, load > Man.Capacity * 0.85f ? Warn : Ink);
        PixelArt.Bar(this, new Vector2(x + 34, y + 18), 20, load / Man.Capacity, LoadCol, 2, time);

        y += 36;
        PixelArt.Draw(this, "bolt", new Vector2(x, y - 2), Px, Man.Exhausted ? time : 0);
        PixelArt.Bar(this, new Vector2(x + 34, y + 2), 20, Man.Stamina / Man.MaxStamina, Man.Exhausted ? Warn : StamCol, 2, time);
        if (Man.Exhausted)
            PixelFont.Draw(this, "TIRED", new Vector2(r.End.X - 4 * Px - PixelFont.Width("TIRED", Text), y + 2), Text, Blinking(4) ? Warn : Dim);

        y += 34;
        PixelArt.Draw(this, "basket", new Vector2(x, y - 4), Px, 0);
        if (items.Count == 0)
            PixelFont.Draw(this, "EMPTY", new Vector2(x + 34, y + 2), Text, Dim);
        for (int i = 0; i < items.Count; i++)
        {
            var (def, count) = items[i];
            float ix = x + 34 + (i % 4) * 56, iy = y + (i / 4) * 26;
            float hop = i == items.Count - 1 ? Mathf.Abs(Mathf.Sin((float)time * 5f)) * 2f : 0f;
            PixelArt.Draw(this, def.Id, new Vector2(ix, iy - 2 - hop), 2, time);
            PixelFont.Draw(this, $"x{count}", new Vector2(ix + 20, iy + 2), Text, Ink);
        }
    }

    void DrawDay(Vector2 size)
    {
        float w = 330f;
        var r = new Rect2(Mathf.Round(size.X * 0.5f - w * 0.5f), 12, w, 92);
        PixelArt.Panel(this, r, Px);
        float cx = r.Position.X + w * 0.5f;

        // The sky track: dotted arc, sun or moon riding it.
        float rise = Config.DayStartHour, set = Config.SunsetHour;
        float t = Mathf.Clamp((Day.Hour - rise) / (set - rise), 0f, 1f);
        float arcW = w - 90f, arcH = 18f, baseY = r.Position.Y + 50f;
        cx -= 22f;                                        // room on the right for the weather
        for (int i = 0; i <= 24; i++)
        {
            float a = i / 24f;
            var p = new Vector2(cx - arcW * 0.5f + a * arcW, baseY - Mathf.Sin(a * Mathf.Pi) * arcH);
            DrawRect(new Rect2(Snap(p), new Vector2(2, 2)), a <= t ? new Color(Gold, 0.9f) : new Color(1f, 1f, 1f, 0.2f));
        }
        bool night = Day.Hour >= set;
        var body = new Vector2(cx - arcW * 0.5f + t * arcW, baseY - Mathf.Sin(t * Mathf.Pi) * arcH) - new Vector2(13, 13);
        PixelArt.Draw(this, night ? "moon" : "sun", body, Px, time);

        // Today's weather, animated, under the clock.
        if (Weather != null)
        {
            string icon = Weather.Today switch
            {
                global::Weather.Kind.Rain => Weather.Precip > 0.2f ? "rain" : "cloud",
                global::Weather.Kind.Snow => Weather.Precip > 0.2f ? "snow" : "cloud",
                global::Weather.Kind.Cloudy => "cloud",
                _ => night ? "moon" : "sun",
            };
            PixelArt.Draw(this, icon, new Vector2(r.End.X - 4 * Px - 27, r.Position.Y + 32), Px, time);
        }

        string head = $"DAY {DayNumber} {Season.ToUpperInvariant()}";
        PixelFont.Draw(this, head, new Vector2(r.Position.X + 4 * Px, r.Position.Y + 4 * Px), Text, Gold);
        string clock = DayCycle.Clock(Day.Hour);
        PixelFont.Draw(this, clock, new Vector2(r.End.X - 4 * Px - PixelFont.Width(clock, Text), r.Position.Y + 4 * Px), Text, Ink);

        string status; Color sc = Dim;
        string wife = Family.Wife.PersonName;
        if (Status != null) status = Status;
        else if (Day.Hour < 9f) status = "MORNING";
        else if (Day.Hour < 15f) status = "DAYTIME";
        else if (Day.Hour < Config.WifeComesHour) status = "AFTERNOON";
        else if (Day.Hour < set - 1.5f) status = $"{wife} WAITS AT THE FOOT";
        else if (Day.Hour < set) { status = "SUN IS LOW - GO HOME!"; sc = Blinking(3) ? Warn : Gold; }
        else if (WifeHome) status = $"NIGHT - {wife} WENT HOME";
        else { status = $"NIGHT - {wife} IS WAITING"; sc = Blinking(2) ? Warn : Dim; }
        if (Status == null && Weather != null && Weather.Raining) { status = "RAINING - SLIPPERY PATH"; sc = new Color("9ee6ff"); }
        else if (Status == null && Weather != null && Weather.Snowing) { status = "SNOWING - SLOW GOING"; sc = Ink; }
        PixelFont.DrawCentered(this, status, new Vector2(r.Position.X + w * 0.5f, r.End.Y - 4 * Px - 14), Text, sc);
    }

    void DrawFamily(Vector2 size)
    {
        float w = 344f;
        int n = Family.Members.Count;
        var r = new Rect2(size.X - w - 12, 12, w, 104 + n * 46);
        PixelArt.Panel(this, r, Px);
        float x = r.Position.X + 4 * Px, y = r.Position.Y + 4 * Px;

        PixelFont.Draw(this, "FAMILY", new Vector2(x, y), Text, Gold);
        y += 22;
        StatRow("food", "FOOD", Family.Food, FoodCol, x, ref y);
        StatRow("fire", "WARM", Family.Warmth, WarmCol, x, ref y);
        StatRow("heart", "JOY", Family.Joy, JoyCol, x, ref y);
        y += 4;

        for (int i = 0; i < n; i++)
        {
            var m = Family.Members[i];
            string portrait = m.Role == FamilyMember.Kind.Wife ? "wife" : m.IsBaby ? "baby" : m.Role == FamilyMember.Kind.Son ? "son" : "daughter";
            float bounce = m.WishGranted ? Mathf.Abs(Mathf.Sin((float)time * 6f + i)) * 3f : 0f;
            PixelArt.Draw(this, portrait, new Vector2(x, y - bounce), Px, time, Blink(i * 0.7));
            PixelFont.Draw(this, m.PersonName, new Vector2(x + 34, y), Text, Ink);
            PixelFont.Draw(this, Family.AgeText(m), new Vector2(x + 34 + PixelFont.Width(m.PersonName + " ", Text), y), Text, Dim);
            float wy = y + 18;
            if (m.Wish != null)
            {
                PixelFont.Draw(this, "WISH", new Vector2(x + 34, wy), Text, Dim);
                PixelArt.Draw(this, m.Wish, new Vector2(x + 90, wy - 3), 2, time);
                string itemName = Config.Item(m.Wish)?.Name ?? m.Wish;
                PixelFont.Draw(this, itemName, new Vector2(x + 112, wy), Text, m.WishGranted ? Dim : Ink);
                if (m.WishGranted)
                    PixelArt.Draw(this, "check", new Vector2(r.End.X - 4 * Px - 27, wy - 8), Px, 0);
            }
            else if (m.IsBaby)
                PixelFont.Draw(this, "SLEEPING...", new Vector2(x + 34, wy), Text, Dim);
            y += 46;
        }
    }

    void StatRow(string icon, string label, float value, Color color, float x, ref float y)
    {
        PixelArt.Draw(this, icon, new Vector2(x, y - 4), Px, time);
        PixelFont.Draw(this, label, new Vector2(x + 34, y), Text, Dim);
        PixelArt.Bar(this, new Vector2(x + 96, y - 1), 20, value / Family.MaxStat, color, 2, time);
        string v = $"{value:0}";
        PixelFont.Draw(this, v, new Vector2(x + 96 + 122, y), Text, Ink);
        y += 22;
    }

    void DrawBubbles(Vector2 size)
    {
        foreach (var b in bubbles)
        {
            if (b.Where() is not Vector2 at)
                continue;
            var lines = PixelFont.Wrap(b.Text, 26);
            float w = lines.Max(l => PixelFont.Width(l, Text)) + 6 * Px;
            float h = lines.Count * PixelFont.LineHeight * Text + 4 * Px;
            // Pops up in whole art pixels, kept on screen.
            float pop = Mathf.Round(Mathf.Clamp(b.Age / 0.15f, 0f, 1f) * 3f) / 3f;
            if (pop <= 0f) continue;
            float x = Mathf.Clamp(at.X - w * 0.5f, 8f, size.X - w - 8f);
            float y = Mathf.Clamp(at.Y - h - 4 * Px, 8f, size.Y - h - 8f);
            var r = new Rect2(Mathf.Round(x), Mathf.Round(y + (1f - pop) * 3 * Px), w, h);
            // Tail toward the speaker.
            float tailX = Mathf.Clamp(Mathf.Round(at.X / Px) * Px, r.Position.X + 2 * Px, r.End.X - 3 * Px);
            for (int i = 0; i < 3; i++)
                DrawRect(new Rect2(tailX - (2 - i) * Px * 0.5f, r.End.Y - Px + i * Px, (3 - i) * Px, Px), Ink);
            DrawRect(new Rect2(r.Position + new Vector2(Px, Px), r.Size), new Color(0f, 0f, 0f, 0.35f));
            DrawRect(new Rect2(r.Position.X + Px, r.Position.Y, r.Size.X - 2 * Px, r.Size.Y), Ink);
            DrawRect(new Rect2(r.Position.X, r.Position.Y + Px, r.Size.X, r.Size.Y - 2 * Px), Ink);
            for (int i = 0; i < lines.Count; i++)
                PixelFont.Draw(this, lines[i], new Vector2(r.Position.X + 3 * Px, r.Position.Y + 2 * Px + i * PixelFont.LineHeight * Text), Text, new Color("1a1420"), false);
        }
    }

    void DrawToasts(Vector2 size)
    {
        float y = 118f;
        foreach (var t in toasts)
        {
            // Slide down in whole art pixels, blink out at the end.
            float slide = Mathf.Clamp(t.Age / 0.25f, 0f, 1f);
            float offset = Mathf.Round((1f - slide) * -6f) * Px;
            if (t.Life - t.Age < 0.6f && Blinking(8))
            {
                y += 34;
                continue;
            }
            var lines = PixelFont.Wrap(t.Text, 52);
            float w = lines.Max(l => PixelFont.Width(l, Text)) + 8 * Px;
            float h = lines.Count * PixelFont.LineHeight * Text + 6 * Px;
            var r = new Rect2(Mathf.Round(size.X * 0.5f - w * 0.5f), y + offset, w, h);
            PixelArt.Panel(this, r, Px, t.Color);
            for (int i = 0; i < lines.Count; i++)
                PixelFont.DrawCentered(this, lines[i], new Vector2(r.Position.X + w * 0.5f, r.Position.Y + 3 * Px + i * PixelFont.LineHeight * Text), Text, t.Color);
            y += h + 6;
        }
    }

    void DrawPrompt(Vector2 size)
    {
        if (eveningOpen)
            return;
        if (!string.IsNullOrEmpty(Prompt2))
            DrawKeyPrompt(size, PromptKey2, Prompt2, size.Y - 120 - 13 * Px - 10, -1f);
        if (!string.IsNullOrEmpty(Prompt))
            DrawKeyPrompt(size, PromptKey, Prompt, size.Y - 120, PromptProgress);
    }

    // A key cap and what it does, centred across the screen at height y; progress >= 0 adds a bar under it.
    void DrawKeyPrompt(Vector2 size, string keyName, string text, float y, float progress)
    {
        float textW = PixelFont.Width(text, Text);
        float keyW = Mathf.Max(9 * Px, PixelFont.Width(keyName, Text) + 4 * Px);
        float w = textW + keyW + 6 * Px;
        var r = new Rect2(Mathf.Round(size.X * 0.5f - w * 0.5f), y, w, 13 * Px);
        PixelArt.Panel(this, r, Px);
        // The key cap, bouncing.
        float hop = (int)(time * 4) % 2 == 0 ? 0 : Px;
        var key = new Rect2(r.Position.X + 3 * Px, r.Position.Y + 2 * Px - hop, keyW, 9 * Px);
        DrawRect(new Rect2(key.Position + new Vector2(0, Px), key.Size), new Color("7d7a8c"));
        DrawRect(key, Ink);
        PixelFont.DrawCentered(this, keyName, new Vector2(key.Position.X + key.Size.X * 0.5f, key.Position.Y + Px), Text, new Color("1a1420"));
        PixelFont.Draw(this, text, new Vector2(key.End.X + 2 * Px, r.Position.Y + 4 * Px), Text, Ink);
        if (progress >= 0f)
        {
            // How far it is dug out.
            var bar = new Rect2(r.Position.X + 3 * Px, r.End.Y + 2 * Px, r.Size.X - 6 * Px, 3 * Px);
            DrawRect(bar.Grow(Px), new Color("1a1420"));
            DrawRect(new Rect2(bar.Position, new Vector2(Mathf.Floor(bar.Size.X * Mathf.Clamp(progress, 0f, 1f) / Px) * Px, bar.Size.Y)), LoadCol);
        }
    }

    void DrawCompass(Vector2 size)
    {
        if (World == null)
            return;
        float dist = Mathf.Abs(Man.S - World.MeetS);
        bool atFoot = World.AtFoot(Man.S);
        var r = new Rect2(size.X - 212, size.Y - 76, 200, 64);
        PixelArt.Panel(this, r, Px);
        var iconCentre = new Vector2(r.Position.X + 4 * Px + 14, r.Position.Y + r.Size.Y * 0.5f);
        if (World.InDeepForest(Man.S))
        {
            // In the deep forest only the way back out matters: left, along the old path.
            bool late = World.DeepDanger > 0.3f;
            PixelArt.Arrow(this, iconCentre, -Mathf.Pi / 2f, 11, 2, late && Blinking(3) ? Warn : Gold);
            PixelFont.Draw(this, "DEEP FOREST", new Vector2(r.Position.X + 52, r.Position.Y + 4 * Px), Text, Ink);
            PixelFont.Draw(this, $"WAY OUT {Man.S - Climb2D.DeepForestStart:0} M", new Vector2(r.Position.X + 52, r.Position.Y + 4 * Px + 22), Text, late ? Warn : Dim);
            return;
        }
        if (atFoot)
            PixelArt.Draw(this, "mountain", iconCentre - new Vector2(13, 13), Px, time);
        else
        {
            // Toward the foot: left (or right, past it) and down.
            float angle = Mathf.Atan2(World.MeetS - Man.S, -Man.Height);
            PixelArt.Arrow(this, iconCentre, angle, 11, 2, Day.Hour >= Config.SunsetHour - 1.5f && Blinking(3) ? Warn : Gold);
        }
        float tx = r.Position.X + 52;
        PixelFont.Draw(this, atFoot ? "AT THE FOOT" : $"FOOT {dist:0} M", new Vector2(tx, r.Position.Y + 4 * Px), Text, Ink);
        float down = Man.Height;
        string wife = Family.Wife.PersonName;
        string second = atFoot ? (WifeHome ? $"{wife} WENT HOME" : Day.Hour >= Config.WifeComesHour ? $"{wife} IS HERE" : $"{wife} AT {DayCycle.Clock(Config.WifeComesHour)}")
            : down < 2f ? "LEVEL" : $"DOWN {down:0} M";
        PixelFont.Draw(this, second, new Vector2(tx, r.Position.Y + 4 * Px + 22), Text, Dim);
    }

    void DrawHelp(Vector2 size)
    {
        string[] lines =
        {
            "A/D WALK   SHIFT RUN   SPACE JUMP",
            "W HOLE TRAIL / OLD PATH  T HURRY",
            "E PICK UP / GIVE   HOLD E DIG",
            "WHEEL ZOOM   H HIDE",
        };
        float w = PixelFont.Width(lines[0], Text) + 8 * Px;
        var r = new Rect2(12, size.Y - 12 - lines.Length * 18 - 6 * Px, w, lines.Length * 18 + 6 * Px);
        PixelArt.Panel(this, r, Px, Dim);
        for (int i = 0; i < lines.Length; i++)
            PixelFont.Draw(this, lines[i], new Vector2(r.Position.X + 4 * Px, r.Position.Y + 3 * Px + i * 18), Text, Dim);
    }

    const int EveningChars = 38;

    int TypedChars() => (int)(Mathf.Max(eveningAge - 0.35f, 0f) * 70f);

    void DrawEvening(Vector2 size)
    {
        var wrapped = new List<(string text, Color color)>();
        foreach (string line in eveningLines)
        {
            Color c = line.StartsWith("***") ? Gold : line.StartsWith("You gave") ? Ink : Dim;
            foreach (string part in PixelFont.Wrap(line.Trim('*', ' '), EveningChars))
                wrapped.Add((part, c));
            wrapped.Add(("", c));
        }
        float w = (EveningChars + 1) * PixelFont.Advance * Text + 10 * Px;
        float fullH = 34 + 14 * Px + wrapped.Count * PixelFont.LineHeight * Text + 30;
        // The panel unfolds from the middle in whole art pixels.
        float open = Mathf.Clamp(eveningAge / 0.3f, 0f, 1f);
        float h = Mathf.Max(Mathf.Round(fullH * open / Px) * Px, 6 * Px);
        // On the left, leaving the family at their meal in view on the right.
        var r = new Rect2(24f, Mathf.Round(Mathf.Max(118f, size.Y * 0.5f - h * 0.5f + 40f)), w, h);
        PixelArt.Panel(this, r, Px, Gold);
        if (open < 1f)
            return;

        float x = r.Position.X + 5 * Px, y = r.Position.Y + 5 * Px;
        PixelArt.Draw(this, "star", new Vector2(x, y), Px, time);
        PixelArt.Draw(this, "star", new Vector2(r.End.X - 5 * Px - 27, y), Px, time + 0.08);
        PixelFont.DrawCentered(this, eveningTitle, new Vector2(r.Position.X + w * 0.5f, y + 3), Title, Gold);
        y += 34 + 4 * Px;

        int budget = TypedChars();
        foreach (var (text, color) in wrapped)
        {
            if (budget <= 0) break;
            string shown = text.Length <= budget ? text : text.Substring(0, budget);
            budget -= text.Length;
            PixelFont.Draw(this, shown, new Vector2(x, y), Text, color);
            y += PixelFont.LineHeight * Text;
        }
        if (EveningDone && Blinking(2))
            PixelFont.DrawCentered(this, eveningFooter, new Vector2(r.Position.X + w * 0.5f, r.End.Y - 5 * Px - 14), Text, Ink);
    }

    void DrawFade(Vector2 size)
    {
        if (fade >= 0.999f)
        {
            DrawRect(new Rect2(Vector2.Zero, size), Colors.Black);
            return;
        }
        const int block = 16;
        float threshold = fade * 16f;
        for (int by = 0; by * block < size.Y; by++)
            for (int bx = 0; bx * block < size.X; bx++)
                if (Bayer[(by % 4) * 4 + bx % 4] < threshold)
                    DrawRect(new Rect2(bx * block, by * block, block, block), Colors.Black);
    }

    bool Blinking(float hz) => (int)(time * hz) % 2 == 0;

    // Portraits blink for a moment every few seconds, each on its own beat.
    bool Blink(double offset) => (time + offset) % 3.7 < 0.14;

    static Vector2 Snap(Vector2 p) => new(Mathf.Round(p.X / 2f) * 2f, Mathf.Round(p.Y / 2f) * 2f);
}
