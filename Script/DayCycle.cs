using Godot;

// The time of day and the colours of the light that go with it. Sunrise and sunset hours change
// with the season. Low sun is warm: pink-gold at dawn, orange-red at dusk; dusk lasts about an
// hour, then night. Clouds and rain (Cloud, Precip, from the weather) grey and dim it all.
//
// The 2D outdoor scene reads SkyTop, Haze (the horizon), Light (the tint of everything lit) and
// SunProgress / MoonProgress (0 rising on the left, 1 setting on the right). Indoors only the
// 3D environment's ambient light is set; the house has its own fire and lamps.
public partial class DayCycle : Node
{
    [Export] public DirectionalLight3D Sun;
    [Export] public DirectionalLight3D Moon;
    [Export] public WorldEnvironment World;

    public float Hour = 6f;
    public bool Indoors;
    public float SunriseHour = 6f;
    public float SunsetHour = 18f;
    public float Cloud;                                  // sky cover 0..1, set by the weather
    public float Precip;                                 // rain or snow 0..1

    public float Darkness { get; private set; }          // 0 in daylight, 1 at night
    public float SunHeight { get; private set; }         // sine of the sun's elevation
    public float Overcast { get; private set; }          // 0 clear .. 1 fully grey
    public float SunProgress { get; private set; }       // across the sky, 0..1 by day
    public float MoonProgress { get; private set; }      // across the sky, 0..1 by night
    public Color SkyTop { get; private set; }
    public Color Haze { get; private set; } = new(0.55f, 0.65f, 0.8f);   // sky near the horizon
    public Color Light { get; private set; } = Colors.White;             // tint of lit things
    public Color SunColor { get; private set; } = new(1f, 0.93f, 0.6f);

    static readonly Color DayTop = new(0.30f, 0.50f, 0.85f), DayHorizon = new(0.55f, 0.72f, 0.92f);
    static readonly Color DawnTop = new(0.40f, 0.42f, 0.70f), DawnHorizon = new(1.0f, 0.70f, 0.58f);   // pink-gold
    static readonly Color DuskTop = new(0.32f, 0.26f, 0.52f), DuskHorizon = new(0.98f, 0.46f, 0.22f);  // orange-red
    static readonly Color NightTop = new(0.02f, 0.03f, 0.09f), NightHorizon = new(0.07f, 0.09f, 0.18f);
    static readonly Color Grey = new(0.55f, 0.58f, 0.63f);

    public void Apply()
    {
        float t = (Hour - SunriseHour) / (SunsetHour - SunriseHour);
        SunProgress = t;
        float nightLength = 24f - (SunsetHour - SunriseHour);
        MoonProgress = Mathf.PosMod(Hour - SunsetHour, 24f) / nightLength;
        SunHeight = Mathf.Sin(t * Mathf.Pi);
        Darkness = 1f - Mathf.SmoothStep(-0.35f, 0.12f, SunHeight);
        float low = 1f - Mathf.SmoothStep(0.05f, 0.45f, Mathf.Abs(SunHeight));   // near the horizon
        float daylight = 1f - Darkness;
        bool morning = t < 0.5f;
        Overcast = Mathf.SmoothStep(0.45f, 1f, Cloud);

        Color top = NightTop.Lerp(DayTop.Lerp(morning ? DawnTop : DuskTop, low), daylight);
        Color horizon = NightHorizon.Lerp(DayHorizon.Lerp(morning ? DawnHorizon : DuskHorizon, low), daylight);
        Color grey = Grey * Mathf.Lerp(0.15f, 1f, daylight) * (1f - 0.25f * Precip);
        SkyTop = top.Lerp(grey, Overcast * 0.85f);
        Haze = horizon.Lerp(grey * 1.05f, Overcast * 0.8f);

        // What lit things look like: white by day, warm low sun, blue moonlight, grey under cloud.
        Color warm = morning ? new Color(1f, 0.78f, 0.66f) : new Color(1f, 0.66f, 0.45f);
        Color day = Colors.White.Lerp(warm, low * 0.8f).Lerp(new Color(0.78f, 0.8f, 0.85f), Overcast * 0.7f);
        Color night = new Color(0.24f, 0.28f, 0.48f).Lerp(new Color(0.18f, 0.2f, 0.3f), Overcast);
        Light = night.Lerp(day, daylight) * (1f - 0.12f * Precip);
        SunColor = new Color(1f, 0.93f, 0.6f).Lerp(warm * new Color(1f, 0.82f, 0.7f), low);

        if (Sun != null) Sun.Visible = false;
        if (Moon != null) Moon.Visible = false;
        if (Indoors && World != null)
        {
            World.Environment.AmbientLightColor = new Color(0.6f, 0.48f, 0.38f);
            World.Environment.AmbientLightEnergy = 0.28f;
        }
    }

    public static string Clock(float hour)
    {
        int h = (int)hour;
        int m = (int)((hour - h) * 60f);
        return $"{h % 24:00}:{m:00}";
    }
}
