using Godot;
using System.Collections.Generic;
using System.Linq;

// A man's life for his family. Each day:
//   Morning   he gets up before dawn inside the house (3D); his wife tells him what she wishes
//             for and what the sky looks like
//   Day       2D side-scroller: he sets off from the foot of the mountain (chân núi), climbs and
//             gathers what the season brings - berries, mushrooms, pine nuts, firewood, herbs,
//             flowers, honey, and high up eagle feathers and snow crystals
//   Handover  back at the foot of the mountain, where his wife waits from the afternoon, he gives
//             her the goods - before sundown, or she waits worrying in the dark
//   Supper    the family eat together round the tray and tell him about their day (3D)
//   Night     everyone sleeps; tomorrow it begins again
// Seasons turn every few days: the length of the day, the weather, what grows and how cold the
// nights are change with them. Over the days a daughter is born, then a son, and they grow up.
public partial class Game : Node3D
{
    enum Phase { Morning, Day, Handover, Supper, Night }

    [Export] public HouseInterior Interior;
    [Export] public Family Family;
    [Export] public DayCycle Day;
    [Export] public Weather Weather;
    [Export] public Hud Hud;
    [Export] public Control Indoor;                       // the 3D pixel view (the house)
    [Export] public Control Outdoor;                      // the 2D pixel view (the mountain)
    [Export] public Climb2D World;

    const float PickupReach = 1.4f;
    const float TalkReach = 1.8f;
    const float MorningWait = 3f;                         // the getting-up before he can set off

    GameConfig config;
    Climber Man;
    readonly bool autoplay = GameArgs.Has("--autoplay");
    Phase phase = Phase.Morning;
    int day = 1;
    float phaseTime;
    bool busy;                                            // a fade or a scene change is running
    bool warnedWife, warnedLow, warnedSunset, warnedWeather;
    Collectible target;
    bool recovering;                                      // climbing out of a hole

    public override void _Ready()
    {
        config = GameConfig.Load();
        World.Build(config.ViewMetres);
        Man = World.Climber;
        Man.Setup(World, config.CarryCapacity);
        Interior.Build();
        Family.Setup(config, World);

        Hud.Man = Man;
        Hud.Family = Family;
        Hud.Day = Day;
        Hud.World = World;
        Hud.Config = config;
        Hud.Weather = Weather;
        if (GetNodeOrNull<DebugOverlay>("DebugOverlay") is { } overlay) overlay.Man = Man;

        // Play through earlier days quickly when starting later in the story.
        int startDay = Mathf.Max(1, (int)GameArgs.GetFloat("--day", 1f));
        Family.NewDay(1);
        while (day < startDay)
            LiveQuietDay();
        Hud.DayNumber = day;
        ApplySeason();

        string scene = GameArgs.Get("--scene");
        string at = GameArgs.Get("--at");
        if (scene == "supper" || scene == "night")
        {
            ShowSupper(Family.ResolveNight(day, 0f, false));
            if (scene == "night")
                ShowNight();
        }
        else if (at != null)
            StartOutdoors(GameArgs.GetFloat("--hour", config.DayStartHour), at);
        else
            BeginMorning();

        DebugOverlay.Log($"Game start: day {day}, phase {phase}, hour {Day.Hour:F1}");
    }

    public override void _Process(double delta)
    {
        float dt = (float)delta;
        phaseTime += dt;
        switch (phase)
        {
            case Phase.Morning:
                Day.Hour = Mathf.Min(Day.Hour + dt / config.RealSecondsPerHour, config.DayStartHour - 0.02f);
                if (phaseTime > MorningWait && !busy)
                {
                    Hud.PromptKey = "SPACE";
                    Hud.Prompt = "SET OFF FOR THE MOUNTAIN";
                }
                break;
            case Phase.Day:
                bool hurry = Input.IsPhysicalKeyPressed(Key.T);
                Day.Hour += dt / config.RealSecondsPerHour * (hurry ? config.HurryTimeScale : 1f);
                DayUpdate(dt);
                break;
            case Phase.Handover:
                Day.Hour += dt / config.RealSecondsPerHour;
                Family.Tick(dt, true, Man.S, true);
                break;
        }

        if (autoplay)
            AutoPlay();
        Weather.Update(Day.Hour, !Day.Indoors);
        Day.Cloud = Weather.Cloud;
        Day.Precip = Weather.Precip;
        Day.Apply();
        Man.WeatherPace = Weather.Raining ? 0.85f : Weather.Snowing ? 0.8f : 1f;
        Man.SetDarkness(Day.Darkness);
        World.Tick(dt, Day, Weather);
    }

    // --autoplay: walks through a whole day by itself, to check the flow without a keyboard.
    void AutoPlay()
    {
        if (busy)
            return;
        if (phase == Phase.Morning && phaseTime > MorningWait + 0.5f)
            SetOff();
        else if (phase == Phase.Day && phaseTime > 1f)
        {
            if (Day.Hour < config.WifeComesHour + 0.2f)
            {
                Day.Hour = config.WifeComesHour + 0.2f;
                foreach (string id in new[] { "firewood", "feather" }.Concat(Family.Members.Where(m => m.Wish != null).Select(m => m.Wish)))
                    if (config.Item(id) is { } item) Man.Add(item);
            }
            else if (phaseTime > 9f)
            {
                Man.Teleport(Family.Wife.S + 1f, false);
                Handover(false);
            }
        }
        else if (phase == Phase.Supper && Hud.EveningDone && phaseTime > 7f)
            GoToSleep();
    }

    void DayUpdate(float dt)
    {
        float sunset = config.SunsetHour;
        bool atFoot = World.AtFoot(Man.S);
        bool wifeOut = Day.Hour >= config.WifeComesHour;
        Family.Tick(dt, wifeOut, Man.S, false);
        string wife = Family.Wife.PersonName;

        target = World.Nearest(Man.S, Man.Height, PickupReach);
        bool nearWife = wifeOut && Mathf.Abs(Family.Wife.S - Man.S) < TalkReach;
        Hud.PromptKey = "E";
        if (target != null)
            Hud.Prompt = Man.Load + target.Def.Weight > Man.Capacity ? $"{target.Def.Name} - BASKET FULL" : $"PICK UP {target.Def.Name}";
        else if (nearWife)
            Hud.Prompt = Man.Basket.Count > 0 ? $"GIVE {wife} THE GOODS" : $"GO HOME WITH {wife}";
        else if (atFoot && !wifeOut)
        {
            Hud.PromptKey = "T";
            Hud.Prompt = $"HOLD - WAIT FOR {wife} ({DayCycle.Clock(config.WifeComesHour)})";
        }
        else if (!Man.InHole && !Man.OnDetour && World.HoleAhead(Man.S, Man.FacingRight ? 1f : -1f, Climb2D.DetourReach))
        {
            // Close enough to a hole to take its side trail (W) - or jump it.
            Hud.PromptKey = "W";
            Hud.Prompt = Man.Load > Man.Capacity * 0.6f ? "GO AROUND - TOO HEAVY TO JUMP WELL" : "GO AROUND, OR SPACE TO JUMP";
        }
        else
            Hud.Prompt = null;

        if (!warnedWife && wifeOut)
        {
            warnedWife = true;
            if (!atFoot)
                Hud.ShowToast($"{wife} has come out to the foot of the mountain to wait for you.", null, 5f);
        }
        if (!warnedLow && Day.Hour >= sunset - 1.5f)
        {
            warnedLow = true;
            if (!atFoot)
                Hud.ShowToast("The sun is getting low. Head down the mountain!", new Color("ffd75e"));
            DebugOverlay.Log($"Sun low at {DayCycle.Clock(Day.Hour)}, man {(atFoot ? "at the foot" : $"{Man.S - World.MeetS:F0} m up the path")}");
        }
        if (!warnedSunset && Day.Hour >= sunset)
        {
            warnedSunset = true;
            if (!atFoot)
            {
                Hud.ShowToast($"The sun has set. {wife} is waiting in the dark.", new Color("ff7a5c"));
                DebugOverlay.Capture("sunset_away");
            }
        }
        if (!warnedWeather && (Weather.Raining || Weather.Snowing))
        {
            warnedWeather = true;
            Hud.ShowToast(Weather.Raining ? "It's starting to rain. The path is slippery." : "Snow is falling. Every step is harder.", new Color("9ee6ff"), 5f);
        }
        if (Man.InHole && !recovering)
            ClimbOutOfHole();
        if (Day.Hour >= config.LostHour)
            Handover(true);
    }

    // He fell into a hole: winded, maybe something spills from the basket, then he climbs out.
    async void ClimbOutOfHole()
    {
        recovering = true;
        Man.Stamina = Mathf.Max(0f, Man.Stamina - 20f);
        string spilled = null;
        if (Man.Basket.Count > 0)
        {
            spilled = Man.Basket[^1].Name.ToLower();
            Man.Basket.RemoveAt(Man.Basket.Count - 1);
            Man.Add(null);                               // refresh the basket sprite
        }
        Hud.ShowToast(spilled != null ? $"You fell into a hole! The {spilled} spilled out of your basket." : "You fell into a hole and had to climb out.", new Color("ff7a5c"), 4f);
        DebugOverlay.Log($"Fell into a hole at {Man.S:F1} m{(spilled != null ? $", lost {spilled}" : "")}");
        DebugOverlay.Capture("fell_in_hole");
        await ToSignal(GetTree().CreateTimer(1.4f), Timer.SignalName.Timeout);
        Man.ClimbOut();
        recovering = false;
    }

    public override void _UnhandledInput(InputEvent e)
    {
        if (e is InputEventMouseButton { Pressed: true } wheel)
        {
            if (wheel.ButtonIndex == MouseButton.WheelUp) World.Zoom(0.4f);
            else if (wheel.ButtonIndex == MouseButton.WheelDown) World.Zoom(-0.4f);
        }
        if (e is not InputEventKey { Pressed: true, Echo: false } key || busy)
            return;
        switch (key.PhysicalKeycode)
        {
            case Key.H:
                Hud.ShowHelp = !Hud.ShowHelp;
                break;
            case Key.E when phase == Phase.Day:
                Interact();
                break;
            case Key.Space when phase == Phase.Morning && phaseTime > MorningWait:
                SetOff();
                break;
            case Key.Space when phase == Phase.Supper:
                if (Hud.EveningDone) GoToSleep();
                else Hud.SkipTyping();
                break;
        }
    }

    void Interact()
    {
        if (target != null)
        {
            var def = target.Def;
            if (Man.Load + def.Weight > Man.Capacity)
            {
                Hud.ShowToast("Your basket is too heavy. Bring it down to the foot first.", new Color("ff7a5c"), 3f);
                return;
            }
            Man.Add(def);
            World.Take(target);
            target = null;
            DebugOverlay.Log($"Picked {def.Id} at {Man.Height:F0} m, load {Man.Load:F1} kg");
            if (Family.Members.Any(m => m.Wish == def.Id && !m.WishGranted))
                Hud.ShowToast($"{def.Name} - someone at home wished for this!", new Color("ffd75e"), 3f);
        }
        else if (Day.Hour >= config.WifeComesHour && Mathf.Abs(Family.Wife.S - Man.S) < TalkReach)
            Handover(false);
    }

    void ShowIndoors(bool indoors)
    {
        Day.Indoors = indoors;
        Indoor.Visible = indoors;
        Outdoor.Visible = !indoors;
        Hud.Indoors = indoors;
    }

    // Morning in the house: he wakes before dawn; his wife says what she hopes he will find.
    async void BeginMorning()
    {
        phase = Phase.Morning;
        phaseTime = 0f;
        Day.Hour = config.WakeHour;
        ShowIndoors(true);
        Day.Apply();
        Interior.Show(HouseInterior.Moment.Morning, Family, Climber.Look, Day.Hour);
        Hud.Status = "BEFORE DAWN";
        Hud.Prompt = null;
        Hud.ShowToast(day == 1
            ? $"You wake before dawn. You and {Family.Wife.PersonName} live below the mountain; climb it, gather what you can, and be back at its foot by sundown."
            : $"Day {day}. You wake before dawn.", null, day == 1 ? 9f : 4f);

        await ToSignal(GetTree().CreateTimer(2.8f), Timer.SignalName.Timeout);
        if (phase != Phase.Morning)
            return;
        Interior.Say(Family.Wife.PersonName, $"Good morning! {Weather.Forecast()}", 7f);
        foreach (var m in Family.Members.Where(m => m.Wish != null))
        {
            string item = config.Item(m.Wish)?.Name.ToLower() ?? m.Wish;
            bool asleep = m.Role != FamilyMember.Kind.Wife && m.Age < 7f;
            string line = m.Role == FamilyMember.Kind.Wife ? $"Good morning! {Weather.Forecast()} Could you find {item}?"
                : asleep ? $"z z z... {item}..." : $"Dad, bring me {item}!";
            Interior.Say(m.PersonName, line, 7f);
        }
        DebugOverlay.Capture("morning");
    }

    async void SetOff()
    {
        busy = true;
        Hud.Prompt = null;
        await Hud.FadeTo(1f, 0.8f);
        Interior.Leave();
        StartOutdoors(config.DayStartHour, "foot");
        await Hud.FadeTo(0f, 0.8f);
        busy = false;
        if (day <= 2)
            Hud.ShowToast($"The foot of the mountain. Be back here by sundown - {Family.Wife.PersonName} will wait for you from the afternoon.", null, 7f);
    }

    void StartOutdoors(float hour, string at)
    {
        phase = Phase.Day;
        phaseTime = 0f;
        ShowIndoors(false);
        Day.Hour = hour;
        Day.Apply();
        Hud.Status = null;
        warnedWife = hour >= config.WifeComesHour;
        warnedLow = hour >= config.SunsetHour - 1.5f;
        warnedSunset = hour >= config.SunsetHour;
        warnedWeather = false;
        World.SpawnItems(config, day, config.SeasonOf(day).Name);
        Man.Stamina = Man.MaxStamina;
        Man.Controllable = true;
        float s = at switch
        {
            "peak" => Climb2D.PeakS - 3f,
            "mid" => 80f,
            "high" => 160f,
            "hole" => World.Holes.Count > 2 ? World.Holes[2].Start - 2f : World.StartS,   // review: just before a hole
            "forest" => World.Forests.Count > 0 ? (World.Forests[0].Start + World.Forests[0].End) / 2f : World.StartS,   // review: deep in the first woods
            _ => float.TryParse(at, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float m) ? m : World.StartS,
        };
        Man.Teleport(s);
    }

    // Back at the foot of the mountain: he gives his wife the goods, the children run to him.
    async void Handover(bool lost)
    {
        phase = Phase.Handover;
        busy = true;
        Man.Controllable = false;
        Hud.Prompt = null;
        float hoursLate = lost ? 0f : Mathf.Max(0f, Day.Hour - config.SunsetHour);
        var lines = new List<string>();

        if (lost)
        {
            await Hud.FadeTo(1f, 1f);
            Man.Teleport(World.MeetS + 1.5f, false);
            await Hud.FadeTo(0f, 0.6f);
        }
        if (Man.Basket.Count > 0)
            lines.AddRange(Family.Receive(Man.EmptyBasket()));
        else
            Family.Wife.Say(lost ? "Thank heaven, you're safe!" : "You're back! Let's go home.");
        DebugOverlay.Log($"Handover on day {day} at {DayCycle.Clock(Day.Hour)}: late {hoursLate:F2} h, lost {lost}");

        await ToSignal(GetTree().CreateTimer(2.6f), Timer.SignalName.Timeout);
        DebugOverlay.Capture("handover");
        await Hud.FadeTo(1f, 0.9f);
        lines.AddRange(Family.ResolveNight(day, hoursLate, lost, Weather.WetToday));
        ShowSupper(lines);
        await Hud.FadeTo(0f, 0.9f);
        busy = false;
    }

    // Supper round the tray, and the tale of the evening.
    async void ShowSupper(List<string> lines)
    {
        phase = Phase.Supper;
        phaseTime = 0f;
        Day.Hour = Mathf.Max(Day.Hour, config.SunsetHour + 1f);
        ShowIndoors(true);
        Day.Apply();
        Interior.Show(HouseInterior.Moment.Supper, Family, Climber.Look, Day.Hour);
        Hud.Status = "SUPPER";
        Hud.Prompt = null;
        DebugOverlay.Log($"Supper of day {day}:\n  " + string.Join("\n  ", lines));

        await ToSignal(GetTree().CreateTimer(1.2f), Timer.SignalName.Timeout);
        if (phase != Phase.Supper)
            return;
        Interior.Say(Family.Wife.PersonName, "Eat up, you must be tired.", 5f);
        foreach (var m in Family.Members.Where(m => m.WishGranted && m.Role != FamilyMember.Kind.Wife))
            Interior.Say(m.PersonName, "Thank you, Dad!", 5f);
        Hud.ShowEvening($"SUPPER - DAY {day}", lines, "[SPACE] GO TO SLEEP");
        DebugOverlay.Capture("supper");
    }

    void ShowNight()
    {
        phase = Phase.Night;
        phaseTime = 0f;
        Hud.HideEvening();
        Day.Hour = 22f;
        Day.Apply();
        Interior.Show(HouseInterior.Moment.Night, Family, Climber.Look, Day.Hour);
        Hud.Status = "NIGHT";
    }

    async void GoToSleep()
    {
        busy = true;
        ShowNight();
        DebugOverlay.Capture("night");
        await ToSignal(GetTree().CreateTimer(3f), Timer.SignalName.Timeout);
        await Hud.FadeTo(1f, 1.2f);
        day++;
        Hud.DayNumber = day;
        bool newSeason = config.SeasonIndex(day) != config.SeasonIndex(day - 1);
        ApplySeason();
        Family.NewDay(day);
        BeginMorning();
        if (newSeason)
            Hud.ShowToast(SeasonNews(config.SeasonOf(day).Name), new Color("ffd75e"), 8f);
        await Hud.FadeTo(0f, 1f);
        busy = false;
        DebugOverlay.Log($"Day {day} begins. Family: {string.Join(", ", Family.Members.Select(m => $"{m.PersonName} {m.Age:F1}"))}");
    }

    // The season's hours, colours and weather for today.
    void ApplySeason()
    {
        var season = config.SeasonOf(day);
        config.ApplySeason(season);
        Day.SunriseHour = config.DayStartHour;
        Day.SunsetHour = config.SunsetHour;
        World.SetSeason(season.Name);
        Weather.NewDay(day, season);
        if (GameArgs.Get("--weather") is { } forced)
            Weather.Force(forced, season);
        Hud.Season = season.Name;
        DebugOverlay.Log($"Day {day}: {season.Name}, sunrise {DayCycle.Clock(season.Sunrise)}, sunset {DayCycle.Clock(season.Sunset)}, weather {Weather.Today}");
    }

    static string SeasonNews(string season) => season switch
    {
        "summer" => "Summer has come. Long days, berries and wild honey on the slopes.",
        "autumn" => "Autumn has come. Mushrooms and pine nuts - store food before winter. The days grow short.",
        "winter" => "Winter has come. Short days, cold nights: the fire needs more wood, and little food grows.",
        _ => "Spring has come. Flowers and mushrooms return to the mountain.",
    };

    // A day played out in an instant (for --day): he brings home a fair basket and what was wished for.
    void LiveQuietDay()
    {
        var basket = new List<ItemDef>();
        foreach (string id in new[] { "mushroom", "mushroom", "pinenut", "pinenut", "berry", "berry", "firewood", "firewood" })
            if (config.Item(id) is { } item && item.GrowsIn(config.SeasonOf(day).Name)) basket.Add(item);
        if (config.Item("firewood") is { } wood) basket.Add(wood);
        foreach (var m in Family.Members.Where(m => m.Wish != null))
            if (config.Item(m.Wish) is { } wished) basket.Add(wished);
        Family.Receive(basket);
        Family.ResolveNight(day, 0f, false);
        day++;
        Family.NewDay(day);
    }
}
