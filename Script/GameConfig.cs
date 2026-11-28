using Godot;
using System.Collections.Generic;
using System.Text.Json;

// Rules of a day and of the family's life, from Config/game.json, and what grows on the mountain,
// from Config/items.json. Change those files to tune the game without touching code.
public class GameConfig
{
    public float WakeHour { get; set; } = 5.5f;            // he gets up in the house before dawn
    public float DayStartHour { get; set; } = 6f;         // and sets off from the foot of the mountain
    public float WifeComesHour { get; set; } = 15f;       // she comes out to the foot of the mountain to wait
    public float SunsetHour { get; set; } = 18f;
    public float LostHour { get; set; } = 22f;            // still out on the mountain at this hour: lost in the dark
    public float RealSecondsPerHour { get; set; } = 20f;
    public float HurryTimeScale { get; set; } = 12f;      // holding T makes time run this much faster
    public float CarryCapacity { get; set; } = 12f;       // kg the basket holds
    public float ViewMetres { get; set; } = 5.5f;           // on the climb, how many metres of ground show on each side of him
    public float YearsPerDay { get; set; } = 0.5f;        // how fast the children grow up
    public int DaysPerSeason { get; set; } = 4;
    public List<SeasonDef> Seasons { get; set; } = new();
    public Stats StartStats { get; set; } = new();
    public Needs Needs { get; set; } = new();
    public Person Wife { get; set; } = new();
    public List<ChildPlan> Children { get; set; } = new();
    public Dictionary<string, List<string>> Wishes { get; set; } = new();
    public DeepForestDef DeepForest { get; set; } = new();
    public RegrowthDef Regrowth { get; set; } = new();

    public List<ItemDef> Items { get; private set; } = new();

    static readonly JsonSerializerOptions Options = new() { PropertyNameCaseInsensitive = true };

    public static GameConfig Load()
    {
        var config = Read<GameConfig>("res://Config/game.json") ?? new GameConfig();
        config.Items = Read<List<ItemDef>>("res://Config/items.json") ?? new List<ItemDef>();
        return config;
    }

    public ItemDef Item(string id) => Items.Find(i => i.Id == id);

    // The season on a given day: spring, summer, autumn, winter, round again.
    public SeasonDef SeasonOf(int day) =>
        Seasons.Count == 0 ? new SeasonDef() : Seasons[((day - 1) / Mathf.Max(1, DaysPerSeason)) % Seasons.Count];

    public int SeasonIndex(int day) => Seasons.Count == 0 ? 0 : ((day - 1) / Mathf.Max(1, DaysPerSeason)) % Seasons.Count;

    // Sets the day's hours from the season: up half an hour before sunrise, off at sunrise,
    // his wife at the foot of the mountain three hours before sunset, lost four hours after.
    public void ApplySeason(SeasonDef season)
    {
        DayStartHour = season.Sunrise;
        WakeHour = season.Sunrise - 0.5f;
        SunsetHour = season.Sunset;
        WifeComesHour = season.Sunset - 3f;
        LostHour = season.Sunset + 4f;
    }

    static T Read<T>(string path) where T : class
    {
        if (!FileAccess.FileExists(path))
        {
            GD.PushError($"Missing config {path}");
            return null;
        }
        try
        {
            return JsonSerializer.Deserialize<T>(FileAccess.GetFileAsString(path), Options);
        }
        catch (JsonException e)
        {
            GD.PushError($"Bad config {path}: {e.Message}");
            return null;
        }
    }
}

public class SeasonDef
{
    public string Name { get; set; } = "spring";
    public float Sunrise { get; set; } = 6f;
    public float Sunset { get; set; } = 18f;
    public float ExtraWarmth { get; set; }                // firewood burned each night on top of the usual
    public Dictionary<string, float> Weather { get; set; } = new() { ["clear"] = 1f };
}

public class Stats
{
    public float Food { get; set; } = 40f;
    public float Warmth { get; set; } = 30f;
    public float Joy { get; set; } = 50f;
}

public class Needs
{
    public float AdultFood { get; set; } = 10f;
    public float ChildFood { get; set; } = 6f;
    public float BabyFood { get; set; } = 3f;
    public float HouseWarmth { get; set; } = 6f;
    public float WarmthPerPerson { get; set; } = 1f;
    public float JoyDecay { get; set; } = 4f;
    public float WishJoy { get; set; } = 8f;
    public float HomeOnTimeJoy { get; set; } = 3f;
    public float LateJoyPerHour { get; set; } = 6f;
    public float LostJoy { get; set; } = 20f;
    public float HungryJoy { get; set; } = 12f;
    public float ColdJoy { get; set; } = 10f;
}

// The deep forest off the old path halfway up the mountain (Climb2D.ForkS): dark, misty, where
// people have gone missing - and where the rare goods grow (ItemDef.Deep).
public class DeepForestDef
{
    public float OutBeforeSunset { get; set; } = 1f;      // under the old trees night comes early: still inside this long before sunset, he is lost
    public float MaxHours { get; set; } = 3f;             // or after this many hours inside, the mist has turned him round
    public float ToldWaitHours { get; set; } = 0.5f;      // told in the morning, his wife waits this long after sunset, then goes home
    public float ToldLostJoy { get; set; } = 10f;         // lost in there, but she knew where he had gone
    public float UntoldLostJoy { get; set; } = 35f;       // lost in there, and nobody knew where he was
    public float UntoldLateFactor { get; set; } = 1.5f;   // late from there without telling her: she worries this much more
}

// The slopes get picked over: every good he takes makes its stretch of path (BinMetres long)
// poorer for a few days. Each pick there skips SkipPerPick of tomorrow's growth (up to 90 %),
// and RecoverPerDay picks' worth grows back each night.
public class RegrowthDef
{
    public float BinMetres { get; set; } = 15f;
    public float SkipPerPick { get; set; } = 0.2f;
    public float RecoverPerDay { get; set; } = 1.5f;
}

public class Person
{
    public string Name { get; set; } = "Lan";
    public float Age { get; set; } = 24f;
}

// A child the couple will have: the news comes on ExpectingDay (if the family is happy enough,
// otherwise a later day), the baby PregnancyDays after that.
public class ChildPlan
{
    public string Name { get; set; }
    public string Role { get; set; } = "daughter";        // daughter or son
    public int ExpectingDay { get; set; }
    public int PregnancyDays { get; set; } = 3;
    public float MinJoy { get; set; } = 30f;
}

public class ItemDef
{
    public string Id { get; set; }
    public string Name { get; set; }
    public string Shape { get; set; }
    public string Color { get; set; } = "#ffffff";
    public float Weight { get; set; }
    public float Food { get; set; }
    public float Warmth { get; set; }
    public float Joy { get; set; }
    public float MinAlt { get; set; }                     // grows between these heights above the valley (m)
    public float MaxAlt { get; set; }
    public int Count { get; set; }                        // how many grow back each morning
    public List<string> Seasons { get; set; } = new();    // when it grows; empty = all year
    public float Dig { get; set; }                        // grows deep in the earth: seconds of digging (hold E) to get it out; 0 = just pick it up
    public bool Deep { get; set; }                        // grows only in the deep forest (its heights are ignored)

    public bool Buried => Dig > 0f;
    public bool GrowsIn(string season) => Seasons == null || Seasons.Count == 0 || Seasons.Contains(season);

    public Color Tint => Godot.Color.FromHtml(Color);
}

// User arguments after "--" on the command line, for testing and review shots:
//   --no-review      write no Review session
//   --day=N          start on day N (the family's story so far is played through quickly)
//   --hour=H         start the day at hour H (e.g. 17.5)
//   --at=foot|mid|high|peak   where the man starts on the mountain (skips the morning in the house)
//   --weather=clear|cloudy|rain|snow   that weather all day
//   --at=hole        start just before a hole in the path
//   --at=forest      start deep in the first stretch of woods (or --at=<metres> along the path)
//   --at=dig         start beside the first good that grows in the earth
//   --at=fork        start just below the old path into the deep forest
//   --at=deep        start just inside the deep forest
//   --told           as if he had told his wife this morning that he would go into the deep forest
//   --dig            E is held down: he digs up whatever buried good he stands by
//   --walk           he walks right by himself (to watch him meet a hole)
//   --around         with --walk: he takes the side trail around the holes he meets
//   --zoom=Z         climb camera zoom 1-4 (1 = the whole 26 m wide view; default from viewMetres)
//   --scene=supper|night   start indoors at supper or at night
//   --autoplay       plays through the day by itself (checks the flow: morning, foot, supper, sleep)
public static class GameArgs
{
    public static bool Has(string name) => System.Array.Exists(OS.GetCmdlineUserArgs(), a => a == name);

    public static string Get(string name)
    {
        string prefix = name + "=";
        foreach (string a in OS.GetCmdlineUserArgs())
            if (a.StartsWith(prefix))
                return a.Substring(prefix.Length);
        return null;
    }

    public static float GetFloat(string name, float fallback) =>
        float.TryParse(Get(name), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float v) ? v : fallback;
}
