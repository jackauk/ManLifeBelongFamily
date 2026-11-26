using Godot;

// The day's weather, picked each morning from the season's odds (Config/game.json):
//   Clear    a few small clouds
//   Cloudy   a sky full of them
//   Rain     clouds gather, then a spell of rain of a few hours; the path is slower
//   Snow     the winter version: grey sky and slow falling flakes
// Only the state lives here; Climb2D draws the clouds, rain and snow, and DayCycle greys the light.
public partial class Weather : Node
{
    public enum Kind { Clear, Cloudy, Rain, Snow }

    public Kind Today { get; private set; }
    public float SpellStart { get; private set; }         // hours of the rain or snow
    public float SpellEnd { get; private set; }
    public float Cloud { get; private set; }              // sky cover 0..1
    public float Precip { get; private set; }             // rain or snow strength 0..1
    public float Wind { get; private set; } = 2f;         // drift of the clouds (m/s, + = right)
    public bool Raining => Today == Kind.Rain && Precip > 0.2f;
    public bool Snowing => Today == Kind.Snow && Precip > 0.2f;
    public bool WetToday { get; private set; }            // it rained or snowed on him today

    // Picks the day's weather from the season's odds.
    public void NewDay(int day, SeasonDef season)
    {
        var rng = new RandomNumberGenerator { Seed = (ulong)(day * 7741 + 5) };
        float total = 0f;
        foreach (var w in season.Weather.Values) total += w;
        float roll = rng.Randf() * Mathf.Max(total, 0.001f);
        string pick = "clear";
        foreach (var (name, odds) in season.Weather)
        {
            pick = name;
            if ((roll -= odds) <= 0f) break;
        }
        Today = pick switch { "cloudy" => Kind.Cloudy, "rain" => Kind.Rain, "snow" => Kind.Snow, _ => Kind.Clear };
        SpellStart = rng.RandfRange(season.Sunrise + 2f, season.Sunset - 4f);
        SpellEnd = SpellStart + rng.RandfRange(2f, 5f);
        Wind = rng.RandfRange(1.5f, 4f) * (rng.Randf() < 0.5f ? -1f : 1f);
        WetToday = false;
    }

    // For testing (--weather=...): this weather all day.
    public void Force(string kind, SeasonDef season)
    {
        Today = kind switch { "cloudy" => Kind.Cloudy, "rain" => Kind.Rain, "snow" => Kind.Snow, _ => Kind.Clear };
        SpellStart = season.Sunrise - 2f;
        SpellEnd = season.Sunset + 6f;
    }

    // What the morning sky tells his wife.
    public string Forecast() => Today switch
    {
        Kind.Clear => "Clear skies today.",
        Kind.Cloudy => "Cloudy, but it should stay dry.",
        Kind.Rain => $"Rain is coming around {DayCycle.Clock(SpellStart)}. Take care on the path.",
        _ => $"Snow is coming around {DayCycle.Clock(SpellStart)}. Dress warmly.",
    };

    // How covered the sky is and how hard it rains at this hour.
    public void Update(float hour, bool outdoors)
    {
        float cover = Today switch { Kind.Clear => 0.15f, Kind.Cloudy => 0.6f, _ => 0.4f };
        float spell = 0f;
        if (Today is Kind.Rain or Kind.Snow)
        {
            float gather = Mathf.SmoothStep(SpellStart - 1.2f, SpellStart, hour) * (1f - Mathf.SmoothStep(SpellEnd, SpellEnd + 0.8f, hour));
            cover = Mathf.Lerp(cover, 1f, gather);
            spell = Mathf.SmoothStep(SpellStart, SpellStart + 0.3f, hour) * (1f - Mathf.SmoothStep(SpellEnd - 0.3f, SpellEnd, hour));
        }
        Cloud = cover;
        Precip = spell;
        if (spell > 0.3f && outdoors)
            WetToday = true;
    }
}
