using Godot;
using System.Collections.Generic;
using System.Linq;

// A man's life for his family. Each day:
//   Morning   he gets up before dawn inside the house (3D); his wife tells him what she wishes
//             for and what the sky looks like
//   Day       2D side-scroller: he sets off from the foot of the mountain (chân núi), climbs and
//             gathers what the season brings - berries, mushrooms, pine nuts, firewood, herbs,
//             flowers, honey, and high up eagle feathers and snow crystals; mushrooms, wild
//             ginseng and bamboo shoots grow deep in the earth and must be dug up (hold E)
//   Handover  back at the foot of the mountain, where his wife waits from the afternoon, he gives
//             her the goods - before sundown, or she waits worrying in the dark
//   Supper    the family eat together round the tray and tell him about their day (3D)
//   Night     everyone sleeps; tomorrow it begins again
// Seasons turn every few days: the length of the day, the weather, what grows and how cold the
// nights are change with them. Over the days a daughter is born, then a son, and they grow up.
// The slopes give little, and less where he has picked lately (RegrowthDef). Halfway up, an old
// path (W at the fork) leads into the deep forest, where the rare goods grow - lingzhi, wild
// orchids, agarwood, wild ginseng - but people have gone missing: night comes early under the old
// trees, and if he is still inside when his time runs out he loses his way and only gets home at
// midnight. In the morning he can tell his wife he is going (F): then she waits only a little after
// sunset and goes home, and a late or lost night weighs far less on the family (DeepForestDef).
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
    readonly bool autoDig = GameArgs.Has("--dig");        // testing: E is held, he digs whatever he stands by
    Phase phase = Phase.Morning;
    int day = 1;
    float phaseTime;
    bool busy;                                            // a fade or a scene change is running
    bool warnedWife, warnedLow, warnedSunset, warnedWeather;
    Collectible target;
    Collectible digging;                                  // the good he is digging up, if any
    bool recovering;                                      // climbing out of a hole
    bool toldWife;                                        // this morning he told her he would go into the deep forest
    bool wentDeep;                                        // he has been into the deep forest today
    bool lostInForest;                                    // and lost his way in there
    float deepSince;                                      // the hour he last went in
    bool warnedDeep, warnedWifeGone, forkShown;
    readonly HashSet<string> tracesSeen = new();          // traces of the missing he has come to today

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
                    Hud.PromptKey2 = "F";
                    Hud.Prompt2 = toldWife ? null : $"TELL {Family.Wife.PersonName}: GOING TO THE DEEP FOREST";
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
        // Told this morning, she waits only a little after sunset, then goes home to keep the fire.
        bool wifeGone = toldWife && Day.Hour >= sunset + config.DeepForest.ToldWaitHours;
        bool wifeOut = Day.Hour >= config.WifeComesHour && !wifeGone;
        Hud.WifeHome = wifeGone;
        Family.Tick(dt, wifeOut, Man.S, false);
        string wife = Family.Wife.PersonName;

        target = World.Nearest(Man.S, Man.Height, PickupReach);
        bool full = target != null && Man.Load + target.Def.Weight > Man.Capacity;
        bool nearWife = wifeOut && Mathf.Abs(Family.Wife.S - Man.S) < TalkReach;
        Hud.PromptKey = "E";
        Hud.PromptProgress = target is { Def.Buried: true, Dug: > 0f } && !full ? target.Dug : -1f;
        if (target != null)
            Hud.Prompt = full ? $"{target.Def.Name} - BASKET FULL"
                : target.Def.Buried ? $"HOLD TO DIG UP {target.Def.Name}" : $"PICK UP {target.Def.Name}";
        else if (nearWife)
            Hud.Prompt = Man.Basket.Count > 0 ? $"GIVE {wife} THE GOODS" : $"GO HOME WITH {wife}";
        else if (wifeGone && atFoot)
            Hud.Prompt = $"GO HOME TO {wife}";
        else if (atFoot && !wifeOut)
        {
            Hud.PromptKey = "T";
            Hud.Prompt = $"HOLD - WAIT FOR {wife} ({DayCycle.Clock(config.WifeComesHour)})";
        }
        else if (World.AtFork(Man.S) && !Man.OnDetour && !Man.InHole)
        {
            Hud.PromptKey = "W";
            Hud.Prompt = "TAKE THE OLD PATH INTO THE DEEP FOREST";
        }
        else if (World.AtDeepForestExit(Man.S))
        {
            Hud.PromptKey = "W";
            Hud.Prompt = "TAKE THE OLD PATH BACK OUT";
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
                Hud.ShowToast(toldWife ? $"The sun has set. {wife} will wait a little, then go home as you agreed."
                    : $"The sun has set. {wife} is waiting in the dark.", new Color("ff7a5c"));
                DebugOverlay.Capture("sunset_away");
            }
        }
        if (wifeGone && !warnedWifeGone)
        {
            warnedWifeGone = true;
            if (!atFoot)
                Hud.ShowToast($"{wife} has gone home, as you agreed. Come home - she will keep the fire lit.", null, 5f);
        }
        if (!forkShown && World.AtFork(Man.S))
        {
            forkShown = true;
            Hud.ShowToast("An old, overgrown path leads off into the deep forest. Rare things grow in there - but people say not everyone who goes in comes back out.", new Color("b7e0a8"), 7f);
        }
        if (World.InDeepForest(Man.S))
        {
            if (DeepForestUpdate())
                return;
        }
        else
        {
            World.DeepDanger = 0f;
            Hud.Status = null;
        }
        if (!warnedWeather && (Weather.Raining || Weather.Snowing))
        {
            warnedWeather = true;
            Hud.ShowToast(Weather.Raining ? "It's starting to rain. The path is slippery." : "Snow is falling. Every step is harder.", new Color("9ee6ff"), 5f);
        }
        if (Man.InHole && !recovering)
            ClimbOutOfHole();
        Dig(dt, full);
        if (Day.Hour >= config.LostHour)
            Handover(true);
    }

    // In the deep forest: the traces of the missing, the mist closing in as his time runs out, and
    // lost if he is still inside when it has. Returns true if he has just lost his way.
    bool DeepForestUpdate()
    {
        float deadline = DeepDeadline();
        World.DeepDanger = Mathf.SmoothStep(deadline - 1.5f, deadline, Day.Hour);
        Hud.Status = $"DEEP FOREST - OUT BY {DayCycle.Clock(deadline)}";
        foreach (var (name, s, line) in World.Traces)
            if (Mathf.Abs(Man.S - s) < 1.6f && tracesSeen.Add(name))
            {
                Hud.ShowToast(line, new Color("b7c8bd"), 6f);
                DebugOverlay.Capture($"trace_{name}");
            }
        if (!warnedDeep && Day.Hour >= deadline - 0.75f)
        {
            warnedDeep = true;
            Hud.ShowToast("The mist is closing in and the light is going. Find the old path out - now!", new Color("ff7a5c"), 5f);
        }
        if (Day.Hour < deadline || busy)
            return false;
        LoseWayInForest();
        return true;
    }

    // When he must be out of the deep forest, if he went in at `since`: before night comes under
    // the old trees (an hour before sunset), and after MaxHours inside, whichever is first.
    float DeepDeadline(float since) => Mathf.Min(config.SunsetHour - config.DeepForest.OutBeforeSunset, since + config.DeepForest.MaxHours);
    float DeepDeadline() => DeepDeadline(deepSince);

    // Along the old path, between the fork on the mountain and the deep forest (under a fade).
    async void TakeOldPath(bool into)
    {
        if (into && Day.Hour >= DeepDeadline(Day.Hour) - 0.25f)
        {
            Hud.ShowToast("It is far too dark under those trees now. Not today.", new Color("ff7a5c"), 3f);
            return;
        }
        busy = true;
        Man.Controllable = false;
        Hud.Prompt = null;
        await Hud.FadeTo(1f, 0.6f);
        if (into)
        {
            Man.Teleport(World.DeepForestEntry, true);
            wentDeep = true;
            deepSince = Day.Hour;
            warnedDeep = false;
        }
        else
            Man.Teleport(Climb2D.ForkS - 0.2f, false);
        World.SnapCamera();
        await Hud.FadeTo(0f, 0.6f);
        Man.Controllable = true;
        busy = false;
        if (!into)
            return;
        string wife = Family.Wife.PersonName, by = DayCycle.Clock(DeepDeadline());
        Hud.ShowToast(toldWife ? $"The deep forest. {wife} knows you are here. Be out by {by}."
            : $"The deep forest. Nobody knows you are here - if you are late tonight, {wife} will be frantic. Be out by {by}.", new Color("b7e0a8"), 6f);
        DebugOverlay.Log($"Into the deep forest at {DayCycle.Clock(Day.Hour)}, out by {by}, told {toldWife}");
        DebugOverlay.Capture("deep_forest");
    }

    // His time in the deep forest ran out: the mist turned him round, and he only finds his way
    // home at midnight.
    void LoseWayInForest()
    {
        lostInForest = true;
        Hud.ShowToast("The mist closed in and every trail looked the same. You lost your way.", new Color("ff7a5c"), 5f);
        DebugOverlay.Log($"Lost in the deep forest at {DayCycle.Clock(Day.Hour)} (told {toldWife})");
        DebugOverlay.Capture("lost_in_forest");
        Handover(true);
    }

    // In the house in the morning: he tells his wife he will go into the deep forest today, so she
    // will not wait for him long tonight.
    void TellWife()
    {
        toldWife = true;
        Hud.Prompt2 = null;
        string home = DayCycle.Clock(config.SunsetHour + config.DeepForest.ToldWaitHours);
        Interior.Say(Family.Wife.PersonName, $"The deep forest? People have gone missing in there... Be careful. I'll wait at the foot until {home}, then go home.", 8f);
        DebugOverlay.Log($"Told {Family.Wife.PersonName} he will go into the deep forest");
    }

    // Holding E by a good that grows in the earth: he digs, and it comes up bit by bit. He can let
    // go and carry on later. The deeper it grows (ItemDef.Dig), the longer it takes; worn out, he
    // digs at half the pace.
    void Dig(float dt, bool full)
    {
        bool dig = target is { Def.Buried: true } && !full && !busy && Man.Controllable && !Man.InHole
            && (Input.IsPhysicalKeyPressed(Key.E) || autoDig);
        if (digging != null && (!dig || digging != target))
        {
            digging.Digging = false;
            digging = null;
        }
        if (!dig)
        {
            Man.StopDigging();
            return;
        }
        digging = target;
        digging.Digging = true;
        Man.DigAt(digging.S);
        digging.Dug = Mathf.Min(1f, digging.Dug + dt / digging.Def.Dig * (Man.Exhausted ? 0.5f : 1f));
        if (digging.Dug >= 1f)
            Collect(digging);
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
            case Key.F when phase == Phase.Morning && phaseTime > MorningWait && !toldWife:
                TellWife();
                break;
            case Key.W when phase == Phase.Day && Man.Controllable && !Man.InHole && !Man.OnDetour:
                if (World.AtFork(Man.S)) TakeOldPath(true);
                else if (World.AtDeepForestExit(Man.S)) TakeOldPath(false);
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
            if (Man.Load + target.Def.Weight > Man.Capacity)
                Hud.ShowToast("Your basket is too heavy. Bring it down to the foot first.", new Color("ff7a5c"), 3f);
            else if (!target.Def.Buried)                 // what grows in the earth is dug up by holding E (Dig)
                Collect(target);
        }
        else if (Day.Hour >= config.WifeComesHour && Mathf.Abs(Family.Wife.S - Man.S) < TalkReach)
            Handover(false);
        else if (Hud.WifeHome && World.AtFoot(Man.S))               // she has gone home: he follows her
            Handover(false);
    }

    // Into the basket.
    void Collect(Collectible c)
    {
        var def = c.Def;
        Man.Add(def);
        World.Take(c);
        if (c == digging)
        {
            digging = null;
            Man.StopDigging();
        }
        target = null;
        DebugOverlay.Log($"{(def.Buried ? "Dug up" : "Picked")} {def.Id} at {Man.Height:F0} m, load {Man.Load:F1} kg");
        if (Family.Members.Any(m => m.Wish == def.Id && !m.WishGranted))
            Hud.ShowToast($"{def.Name} - someone at home wished for this!", new Color("ffd75e"), 3f);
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
        toldWife = false;
        Hud.Prompt2 = null;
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
            bool deep = config.Item(m.Wish)?.Deep ?? false;
            string line = m.Role == FamilyMember.Kind.Wife ? $"Good morning! {Weather.Forecast()} Could you find {item}?" + (deep ? " It only grows in the deep forest - tell me if you go in there." : "")
                : asleep ? $"z z z... {item}..." : $"Dad, bring me {item}!";
            Interior.Say(m.PersonName, line, 7f);
        }
        DebugOverlay.Capture("morning");
    }

    async void SetOff()
    {
        busy = true;
        Hud.Prompt = null;
        Hud.Prompt2 = null;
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
        warnedWifeGone = false;
        wentDeep = lostInForest = false;
        if (GameArgs.Has("--told"))
            toldWife = true;                                  // testing: as if he had told her this morning
        tracesSeen.Clear();
        Hud.Prompt2 = null;
        World.SpawnItems(config, day, config.SeasonOf(day).Name);
        DebugOverlay.Log($"Goods today: {World.Items.Count(i => !i.Def.Deep)} on the mountain, {World.Items.Count(i => i.Def.Deep)} in the deep forest ({string.Join(", ", World.Items.Where(i => i.Def.Deep).Select(i => i.Def.Id))})");
        Man.Stamina = Man.MaxStamina;
        Man.Controllable = true;
        float s = at switch
        {
            "peak" => Climb2D.PeakS - 3f,
            "mid" => 80f,
            "high" => 160f,
            "hole" => World.Holes.Count > 2 ? World.Holes[2].Start - 2f : World.StartS,   // review: just before a hole
            "dig" => World.Items.FirstOrDefault(i => i.Def.Buried) is { } buried ? buried.S - 0.3f : World.StartS,   // review: by a good in the earth
            "forest" => World.Forests.Count > 0 ? (World.Forests[0].Start + World.Forests[0].End) / 2f : World.StartS,   // review: deep in the first woods
            "fork" => Climb2D.ForkS - 2f,                                       // review: just below the old path
            "deep" => World.DeepForestEntry + 6f,                               // review: just inside the deep forest
            _ => float.TryParse(at, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float m) ? m : World.StartS,
        };
        Man.Teleport(s);
        World.SnapCamera();
        if (World.InDeepForest(s))
        {
            wentDeep = true;
            deepSince = hour;
        }
    }

    // Back at the foot of the mountain: he gives his wife the goods, the children run to him.
    async void Handover(bool lost)
    {
        phase = Phase.Handover;
        busy = true;
        Man.Controllable = false;
        Man.StopDigging();
        digging = null;
        Hud.Prompt = null;
        Hud.Prompt2 = null;
        Hud.PromptProgress = -1f;
        Hud.Status = null;
        World.DeepDanger = 0f;
        if (lostInForest)
            Day.Hour = Mathf.Max(Day.Hour, config.LostHour);          // it was midnight before he found the way
        float hoursLate = lost ? 0f : Mathf.Max(0f, Day.Hour - config.SunsetHour);
        var lines = new List<string>();

        if (lost)
        {
            await Hud.FadeTo(1f, 1f);
            Man.Teleport(World.MeetS + 1.5f, false);
            World.SnapCamera();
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
        lines.AddRange(Family.ResolveNight(day, hoursLate, lost, Weather.WetToday, wentDeep, toldWife, lostInForest));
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
        World.Regrow();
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
        "autumn" => "Autumn has come. Mushrooms, pine nuts and wild ginseng - store food before winter. The days grow short.",
        "winter" => "Winter has come. Short days, cold nights: the fire needs more wood, and little food grows.",
        _ => "Spring has come. Flowers, mushrooms and bamboo shoots return to the mountain.",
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
