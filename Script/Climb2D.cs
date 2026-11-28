using Godot;
using System.Collections.Generic;

// The outdoor part of the game as a 2D side-scroller, drawn at 640x360 and blown up in pixels.
// The camera is held close on him (about 5.5 m of ground each side, see Build), the sky stays wide.
// Layers, back to front:
//   sky        gradient from the day cycle, stars at night, the sun and moon crossing it
//   clouds     drifting puffs, more and greyer as the weather turns
//   far        grey silhouettes - distant ridges, nearer ridges, a forest line - paler the
//              farther away, sliding slowly behind (parallax)
//   deep       a row of farther trees just over the bank, grey and misty, with mist along the bank;
//              in the woods, rows of pale trees in the fog
//   back       a bank behind the path with bushes, low round trees, tall pines and rocks, in colour (some
//              hazy); in the woods, dark trees whose crowns make the roof of leaves over the path
//   path       the ground he walks, pebbles and grass on it, the trailhead props, what grows by the path
//   actors     the family and the man, always in the centre of the view
//   shafts     beams of sunlight through the leaves, in the woods
//   front      a ledge just below the path, thick with bushes, grass and rocks (the soil under his
//              feet rarely shows), and trees that can hide him (some in shade; near-black in the woods)
//   weather    rain or snow over everything
// Everything in the back, path, actors and front layers is tinted by the light of the hour
// (CanvasModulate); the far layers take their colours from the sky directly.
//
// Along the path: S is metres from the foot of the mountain (negative: toward the house, off to the
// left), heights are metres above the foot. 21 px = 1 m (ArtLibrary.Ppm). Now and then the path has a small hole:
// he jumps it, or takes the worn side trail on the bank behind it (slower, but safe) - see DetourAt.
// SurfaceHeight is the path as if the holes were not there. Below the tree line the path runs in
// and out of stretches of woods (Forests): tall trees whose crowns meet overhead, beams of light, darker.
//
// The deep forest: halfway up, at ForkS, an old overgrown path leaves the mountain path (W). It
// leads into a stretch of ground of its own, DeepForestStart..DeepForestEnd along S - far past the
// end of the mountain, so the two never show at once - nearly level, at the fork's height. It is
// all old trees, near-black in front, pale in the fog behind, with a wall of gloom behind them
// instead of the sky (DeepGloom), mist along the ground that thickens as his time there runs out
// (DeepDanger), and darkness swallowing the path at both ends. Traces of the people it kept lie
// along it (Traces); the rare goods grow only there (ItemDef.Deep). He comes back out at its left
// end (W), onto the mountain path at the fork.
public partial class Climb2D : Node2D
{
    public const float Ppm = ArtLibrary.Ppm;
    public float MinS => -26f;
    public float MaxS => 268f;
    public float HomeS => -24f;                          // the family come in from here
    public float MeetS => 1.5f;                          // where his wife waits
    public float StartS => 3.5f;                         // where he sets off each morning
    public const float PeakS = 210f;                     // a long, gentle climb: about 17° on average, never over 25°
    public const float PathRise = 62f;

    public Node2D Actors { get; private set; }
    public Climber Climber { get; private set; }
    public readonly List<Collectible> Items = new();
    public readonly List<(float Start, float End)> Holes = new();
    public const float HoleDepth = 2.6f;
    public readonly List<(float Start, float End)> Forests = new();
    public const float TreeLine = 38f, ShrubLine = 48f;

    public const float ForkS = 78f;
    public const float DeepForestStart = 300f, DeepForestEnd = 390f;
    public float DeepForestEntry => DeepForestStart + 2f;
    public bool InDeepForest(float s) => s > (MaxS + DeepForestStart) / 2f;
    // Where he can walk: the mountain path, or the deep forest.
    public (float Min, float Max) Bounds(float s) => InDeepForest(s) ? (DeepForestStart, DeepForestEnd) : (MinS, MaxS);
    // The stretches of S that are drawn, `margin` metres past their ends: the mountain and the deep forest.
    public IEnumerable<(float From, float To)> Spans(float margin)
    {
        yield return (MinS - margin, MaxS + margin);
        yield return (DeepForestStart - margin - 4f, DeepForestEnd + margin + 4f);
    }
    public bool AtFork(float s) => Mathf.Abs(s - ForkS) < 1.2f;
    public bool AtDeepForestExit(float s) => InDeepForest(s) && s < DeepForestStart + 3f;
    public float DeepDanger;                             // 0..1, set by the game: his time in the deep forest running out
    // The traces of the missing along the deep forest: a prop, where it lies, and what he makes of it.
    public readonly List<(string Name, float S, string Line)> Traces = new();

    static Climb2D instance;

    Camera2D camera;
    public Camera2D Camera => camera;
    public FastNoiseLite Noise => bumps;
    CanvasModulate tint;
    Node2D deepLayer, backLayer, pathLayer, frontLayer;
    MistBand mist, groundMist;
    LightShafts shafts;
    // Depth looks (Shader/Depth.gdshader) shared by the decor: "far" grey and misty, "haze" a little
    // misty, "shade" darker. Their mist colour follows the sky's haze each frame.
    readonly Dictionary<string, ShaderMaterial> looks = new();
    SkyPainter sky;
    readonly List<(Sprite2D sprite, string kind, int size)> decor = new();
    readonly List<(Sprite2D sprite, int level, int pick)> crowns = new();   // the crowns of the trees of the woods
    readonly List<Sprite2D> frontTrees = new();          // faded while he is behind one
    readonly List<Sprite2D> clouds = new();
    readonly List<(float x, float y, float speed)> cloudSpots = new();
    CpuParticles2D rain, snow;
    PointLight2D footLantern;
    FastNoiseLite bumps;
    float deepFloor;                                     // the deep forest's ground: the fork's height
    string season = "";
    // How picked over each stretch of the path is (see RegrowthDef): picks, by bin.
    readonly Dictionary<int, float> picked = new();
    RegrowthDef regrowth = new();
    // The camera stays close on him: about ViewMetres of ground each side (game.json); the mouse
    // wheel steps the zoom.
    public const float MinZoom = 1f, MaxZoom = 4f;
    float zoom = 2.4f;

    public override void _EnterTree() => instance = this;

    public void Build(float viewMetres)
    {
        float viewWidth = GetViewportRect().Size.X;                       // 640 px
        float fit = viewWidth / (2f * viewMetres * Ppm);                  // 5.5 m -> 640 / 231 = 2.77
        zoom = Mathf.Clamp(GameArgs.GetFloat("--zoom", fit), MinZoom, MaxZoom);
        bumps = new FastNoiseLite { Seed = 7, Frequency = 0.05f, FractalOctaves = 3 };
        deepFloor = MountainHeight(ForkS);
        PlaceHoles();
        PlaceForests();

        var skyLayer = new CanvasLayer { Layer = -10 };
        AddChild(skyLayer);
        sky = new SkyPainter { World = this };
        skyLayer.AddChild(sky);

        tint = new CanvasModulate();
        AddChild(tint);
        AddChild(new DeepGloom { Name = "Gloom", ZIndex = -8, World = this });
        deepLayer = new Node2D { Name = "Deep", ZIndex = -7 };
        mist = new MistBand { Name = "Mist", ZIndex = -6, World = this, Line = BankHeight };
        backLayer = new Node2D { Name = "Back", ZIndex = -5 };
        pathLayer = new Node2D { Name = "Path", ZIndex = 0 };
        Actors = new Node2D { Name = "Actors", ZIndex = 5 };
        frontLayer = new Node2D { Name = "Front", ZIndex = 10 };
        AddChild(deepLayer);
        AddChild(mist);
        AddChild(backLayer);
        AddChild(pathLayer);
        AddChild(Actors);
        shafts = new LightShafts { Name = "Shafts", ZIndex = 7, World = this };
        AddChild(shafts);
        AddChild(frontLayer);
        shafts.Place();
        groundMist = new MistBand
        {
            Name = "GroundMist", ZIndex = 9, World = this, Line = s => GroundHeight(s) - 0.3f, Thickness = 2.4f, Alpha = 1f,
            From = DeepForestStart - 20f, To = DeepForestEnd + 20f, SelfModulate = new Color(0.62f, 0.72f, 0.66f),
        };
        AddChild(groundMist);
        AddChild(new DeepGloom { Name = "Darkness", ZIndex = 11, World = this, Front = true });

        backLayer.AddChild(new GroundBand { World = this, Kind = GroundBand.Layer.Bank });
        pathLayer.AddChild(new GroundBand { World = this, Kind = GroundBand.Layer.Path });
        frontLayer.AddChild(new GroundBand { World = this, Kind = GroundBand.Layer.Ledge });

        PlaceDecor();
        PlaceProps();

        Climber = new Climber { Name = "Climber" };
        Actors.AddChild(Climber);

        camera = new Camera2D { PositionSmoothingEnabled = true, PositionSmoothingSpeed = 6f, Zoom = new Vector2(zoom, zoom) };
        AddChild(camera);
        camera.MakeCurrent();

        var weatherLayer = new CanvasLayer { Layer = 2 };
        AddChild(weatherLayer);
        rain = new CpuParticles2D
        {
            Amount = 260, Lifetime = 0.8f, Emitting = false, EmissionShape = CpuParticles2D.EmissionShapeEnum.Rectangle,
            EmissionRectExtents = new Vector2(viewWidth * 0.6f, 2), Position = new Vector2(viewWidth / 2f, -8), Direction = new Vector2(0.15f, 1f), Spread = 3f,
            InitialVelocityMin = 300f, InitialVelocityMax = 360f, Gravity = Vector2.Zero, Texture = Dot(1, 4, new Color(0.75f, 0.85f, 1f, 0.75f))
        };
        snow = new CpuParticles2D
        {
            Amount = 180, Lifetime = 9f, Emitting = false, EmissionShape = CpuParticles2D.EmissionShapeEnum.Rectangle,
            EmissionRectExtents = new Vector2(viewWidth * 0.6f, 2), Position = new Vector2(viewWidth / 2f, -8), Direction = Vector2.Down, Spread = 25f,
            InitialVelocityMin = 20f, InitialVelocityMax = 34f, Gravity = new Vector2(0f, 2f), Texture = Dot(2, 2, Colors.White)
        };
        weatherLayer.AddChild(rain);
        weatherLayer.AddChild(snow);

        var cloudRng = new RandomNumberGenerator { Seed = 5 };
        for (int i = 0; i < 12; i++)
        {
            var c = new Sprite2D { Texture = ArtLibrary.Cloud(i % 3) };
            sky.AddChild(c);
            clouds.Add(c);
            cloudSpots.Add((cloudRng.RandfRange(0f, 900f), cloudRng.RandfRange(14f, 80f), cloudRng.RandfRange(0.7f, 1.3f)));
        }
    }

    // ---------- The ground ----------

    // Height of the path (m above the foot) s metres along it: flat at the foot, a long climb to
    // the summit, down the far side, steep walls at both ends.
    public float GroundHeight(float s) => SurfaceHeight(s) - (HoleAt(s) != null ? HoleDepth : 0f);

    // The path without its holes.
    public float SurfaceHeight(float s) => InDeepForest(s) ? DeepForestHeight(s) : MountainHeight(s);

    // The deep forest's floor: level at the fork's height, a little uneven.
    float DeepForestHeight(float s) => deepFloor + bumps.GetNoise1D(s * 1.3f + 300f) * 0.7f + Mathf.Sin(s * 0.21f) * 0.4f;

    float MountainHeight(float s)
    {
        float h;
        float bump = bumps.GetNoise1D(s * 2f) * 0.8f;
        const float flatEnd = 10f;
        if (s <= flatEnd) h = 0f;
        else if (s <= PeakS)
        {
            float t = (s - flatEnd) / (PeakS - flatEnd);
            h = PathRise * Mathf.Pow(t, 1.1f) + Mathf.Sin(t * Mathf.Tau * 8f) * 0.5f + bump * Mathf.Min(t * 10f, 1f);
        }
        else h = PathRise - (s - PeakS) * 0.4f + bump;
        if (s < MinS + 2f) h += (MinS + 2f - s) * (MinS + 2f - s) * 0.5f;
        if (s > MaxS - 2f) h += (s - MaxS + 2f) * (s - MaxS + 2f) * 0.5f;
        return h;
    }

    // Low enough (0.6-1.8 m over the path) that the close camera still sees the sky and far layers above it.
    public float BankHeight(float s) => SurfaceHeight(s) + 0.6f + (bumps.GetNoise1D(s * 0.7f + 50f) + 1f) * 0.6f;
    // The ledge in front sits just under the path (0.3-0.9 m), so what grows on it hides the soil
    // below his feet; it drops away round each hole so the hole (and him in it) can be seen.
    public float LedgeHeight(float s)
    {
        float dip = 0f;
        foreach (var hole in Holes)
            dip = Mathf.Max(dip, 1f - Mathf.SmoothStep(0.3f, 1.6f, Mathf.Max(hole.Start - s, s - hole.End)));
        return SurfaceHeight(s) - 0.3f - (bumps.GetNoise1D(s * 0.9f + 90f) + 1f) * 0.3f - dip * 1.4f;
    }

    // How deep in the woods s is: 0 in the open, 1 under a full roof of leaves. Ramps over the
    // first and last few metres of each stretch and thins out toward the tree line.
    public float Forest(float s)
    {
        if (InDeepForest(s))
            return 1f;
        const float ramp = 5f;
        foreach (var (start, end) in Forests)
            if (s > start && s < end)
                return Mathf.SmoothStep(0f, ramp, s - start) * Mathf.SmoothStep(0f, ramp, end - s)
                    * (1f - Mathf.SmoothStep(TreeLine - 8f, TreeLine, SurfaceHeight(s)));
        return 0f;
    }

    public Vector2 ToWorld(float s, float h) => new(Mathf.Round(s * Ppm), Mathf.Round(-h * Ppm));

    public bool AtFoot(float s) => s < 12f;

    // The hole s is over, if any.
    public (float Start, float End)? HoleAt(float s)
    {
        foreach (var h in Holes)
            if (s > h.Start && s < h.End)
                return h;
        return null;
    }

    // Is there a hole within `distance` metres ahead, going right (dir > 0) or left?
    public bool HoleAhead(float s, float dir, float distance)
    {
        foreach (var h in Holes)
        {
            float gap = dir > 0f ? h.Start - s : s - h.End;
            if (gap > 0f && gap < distance)
                return true;
        }
        return false;
    }

    // Around each hole a side trail climbs a little onto the bank behind the path and comes back
    // down past it: DetourReach metres either side of the hole, DetourRise above the path.
    public const float DetourReach = 2.5f, DetourRise = 0.45f;

    // The hole whose side trail s is on, if any.
    public (float Start, float End)? DetourAt(float s)
    {
        foreach (var h in Holes)
            if (s >= h.Start - DetourReach && s <= h.End + DetourReach)
                return h;
        return null;
    }

    // Height of the side trail around `hole` at s: up off the path, level behind the hole, down again.
    public float DetourHeight(float s, (float Start, float End) hole)
    {
        float edge = Mathf.Min(s - (hole.Start - DetourReach), hole.End + DetourReach - s);
        return SurfaceHeight(s) + DetourRise * Mathf.SmoothStep(0f, 1.6f, edge);
    }

    // A few small holes along the climb, never at the foot or right at the summit.
    void PlaceHoles()
    {
        var rng = new RandomNumberGenerator { Seed = 21 };
        for (float s = 30f; s < MaxS - 16f; s += rng.RandfRange(40f, 70f))
        {
            if (Mathf.Abs(s - PeakS) < 8f || Mathf.Abs(s - ForkS) < 8f)
                continue;
            Holes.Add((s, s + rng.RandfRange(1f, 1.8f)));
        }
    }

    // Stretches of woods below the tree line, with open ground between; the trailhead stays open.
    void PlaceForests()
    {
        var rng = new RandomNumberGenerator { Seed = 33 };
        float s = 12f;
        while (s < MaxS)
        {
            float start = s + rng.RandfRange(5f, 16f), end = start + rng.RandfRange(16f, 34f);
            if (SurfaceHeight(start) > TreeLine - 4f)
                break;
            Forests.Add((start, end));
            s = end;
        }
    }

    public bool NearHole(float s, float margin)
    {
        foreach (var h in Holes)
            if (s > h.Start - margin && s < h.End + margin)
                return true;
        return false;
    }

    // Where a world point is on the HUD (1280x720 canvas).
    public static Vector2? ToScreen(Vector2 world)
    {
        if (instance == null || !instance.IsVisibleInTree())
            return null;
        return instance.GetViewport().GetCanvasTransform() * world * PixelView.Shrink;
    }

    public static bool Active => instance != null && instance.IsVisibleInTree();

    public void Zoom(float step) => zoom = Mathf.Clamp(zoom + step, MinZoom, MaxZoom);

    // Straight onto him, without gliding (after he has been moved far, under a fade).
    public void SnapCamera()
    {
        camera.Position = CameraSpot();
        camera.ResetSmoothing();
    }

    Vector2 CameraSpot() => Climber.Position + new Vector2(0, Mathf.Round(-14 * ArtLibrary.Px));

    // ---------- Each frame ----------

    public void Tick(float dt, DayCycle day, Weather weather)
    {
        if (Climber == null)
            return;
        camera.Position = CameraSpot();
        Vector2 want = new(zoom, zoom);
        camera.Zoom = camera.Zoom.DistanceTo(want) < 0.01f ? want : camera.Zoom.Lerp(want, 1f - Mathf.Exp(-6f * dt));
        // Darker under the trees, and much darker in the deep forest; sunbeams come through the
        // leaves when the sun is up and the sky clear.
        bool deep = InDeepForest(Climber.S);
        Color light = day.Light * (1f - 0.24f * Forest(Climber.S)) * (deep ? 0.58f : 1f);
        tint.Color = new Color(light, 1f);
        shafts.Strength = 0.7f * Mathf.SmoothStep(0f, 0.25f, day.SunHeight) * (1f - 0.9f * day.Overcast) * (1f - 0.5f * day.Precip);
        shafts.Slant = Mathf.Clamp((0.5f - day.SunProgress) * 1.2f, -0.6f, 0.6f);
        shafts.Tint = day.SunColor;
        shafts.QueueRedraw();
        // Mist takes the colour of the haze near the horizon and thickens as the sky clouds over.
        float murk = Mathf.Clamp(weather.Cloud - 0.4f, 0f, 0.6f) * 0.5f;
        foreach (var (name, mat) in looks)
        {
            mat.SetShaderParameter("fog_color", day.Haze);
            if (name != "shade")
                mat.SetShaderParameter("fog", (name == "far" ? 0.5f : 0.22f) + murk);
        }
        mist.SelfModulate = new Color(day.Haze, 1f);
        mist.Alpha = 0.45f + murk;
        // In the deep forest, mist creeps along the ground, thicker as his time there runs out.
        groundMist.Visible = deep;
        groundMist.Modulate = new Color(1f, 1f, 1f, 0.22f + 0.5f * DeepDanger);
        // A tree in front of him turns half see-through, so he is never lost behind it.
        float fadeStep = 1f - Mathf.Exp(-8f * dt);
        foreach (var tree in frontTrees)
        {
            float half = tree.Texture.GetWidth() * tree.Scale.X * 0.4f;
            float see = Mathf.Abs(tree.Position.X - Climber.Position.X) < half ? 0.5f : 1f;
            tree.Modulate = new Color(1f, 1f, 1f, Mathf.Lerp(tree.Modulate.A, see, fadeStep));
        }
        sky.Day = day;
        sky.QueueRedraw();
        footLantern.Energy = Mathf.SmoothStep(0.15f, 0.6f, day.Darkness) * 1.4f;

        // Clouds: as many as the cover asks for, drifting on the wind, sliding a little with the view.
        float camX = camera.GetScreenCenterPosition().X;
        Vector2 view = GetViewportRect().Size;
        float storm = Mathf.Clamp((weather.Cloud - 0.55f) * 2.2f, 0f, 1f);
        Color cloudColor = Colors.White.Lerp(day.Haze, 0.3f).Lerp(new Color(0.45f, 0.47f, 0.53f), storm) * Mathf.Lerp(0.25f, 1f, 1f - day.Darkness);
        cloudColor.A = 1f;
        int shown = Mathf.CeilToInt(weather.Cloud * clouds.Count);
        float span = view.X + 200f;
        for (int i = 0; i < clouds.Count; i++)
        {
            var (x0, y0, speed) = cloudSpots[i];
            float x = Mathf.PosMod(x0 + weather.Wind * speed * (float)Time.GetTicksMsec() * 0.004f - camX * 0.04f, span) - 100f;
            clouds[i].Position = new Vector2(Mathf.Round(x), Mathf.Round(y0 * (1f - storm * 0.3f) + 6f));
            clouds[i].Visible = i < shown;
            clouds[i].Modulate = cloudColor;
            clouds[i].Scale = Vector2.One * (1f + storm * 0.5f);
        }

        rain.Emitting = weather.Today == Weather.Kind.Rain && weather.Precip > 0.15f;
        snow.Emitting = weather.Today == Weather.Kind.Snow && weather.Precip > 0.15f;
        rain.Direction = new Vector2(weather.Wind * 0.04f, 1f);
    }

    // ---------- Seasons ----------

    public void SetSeason(string name)
    {
        if (name == season)
            return;
        season = name;
        foreach (var (sprite, kind, size) in decor)
        {
            sprite.Texture = kind switch
            {
                "pine" => ArtLibrary.Pine(size, season),
                "round" => ArtLibrary.RoundTree(size, season),
                "bush" => ArtLibrary.Bush(size, season),
                _ => ArtLibrary.Rock(size, season),
            };
            Fit(sprite, 2);
        }
        foreach (var (sprite, level, pick) in crowns)
        {
            var shapes = ArtLibrary.Crowns(level, season);
            sprite.Texture = shapes[pick % shapes.Count];
            Fit(sprite, 0);
        }
        foreach (GroundBand b in new[] { backLayer.GetChild<GroundBand>(0), pathLayer.GetChild<GroundBand>(0), frontLayer.GetChild<GroundBand>(0) })
        {
            b.Season = season;
            b.QueueRedraw();
        }
    }

    // ---------- What grows ----------

    // This morning's goods: each where its heights and season allow (the deep forest's own goods
    // only there), less often on stretches he has picked over lately - those goods turn up
    // elsewhere, farther along, if they can.
    public void SpawnItems(GameConfig config, int day, string seasonName)
    {
        foreach (var c in Items)
            c.QueueFree();
        Items.Clear();
        regrowth = config.Regrowth;
        var rng = new RandomNumberGenerator { Seed = (ulong)(day * 104729 + 3) };
        foreach (var def in config.Items)
        {
            if (!def.GrowsIn(seasonName))
                continue;
            for (int n = 0; n < def.Count; n++)
                for (int attempt = 0; attempt < 40; attempt++)
                {
                    float s = def.Deep ? rng.RandfRange(DeepForestStart + 5f, DeepForestEnd - 3f) : rng.RandfRange(12f, MaxS - 6f);
                    float h = SurfaceHeight(s);
                    if (!def.Deep && (h < def.MinAlt || h > def.MaxAlt))
                        continue;
                    if (HoleAt(s - 1f) != null || HoleAt(s) != null || HoleAt(s + 1f) != null || AtFork(s))
                        continue;
                    if (attempt < 36 && rng.Randf() < PickedOver(s))
                        continue;
                    // What grows in the earth keeps to the shade of the woods where it can.
                    if (def.Buried && attempt < 30 && Forest(s) < 0.3f)
                        continue;
                    var item = new Collectible { Name = $"{def.Id}_{n}" };
                    pathLayer.AddChild(item);
                    item.Setup(def, s, rng.RandfRange(0f, 6f));
                    item.Position = ToWorld(s, h);
                    Items.Add(item);
                    break;
                }
        }
    }

    public Collectible Nearest(float s, float h, float reach)
    {
        Collectible best = null;
        float bestD = reach;
        foreach (var c in Items)
        {
            c.Highlighted = false;
            float d = new Vector2(c.S - s, SurfaceHeight(c.S) - h).Length();
            if (d < bestD) { bestD = d; best = c; }
        }
        if (best != null)
            best.Highlighted = true;
        return best;
    }

    public void Take(Collectible c)
    {
        int bin = Bin(c.S);
        picked[bin] = picked.GetValueOrDefault(bin) + 1f;
        Items.Remove(c);
        c.QueueFree();
    }

    // Overnight, the picked-over stretches grow back a little.
    public void Regrow()
    {
        foreach (int bin in new List<int>(picked.Keys))
        {
            picked[bin] -= regrowth.RecoverPerDay;
            if (picked[bin] <= 0f)
                picked.Remove(bin);
        }
    }

    int Bin(float s) => Mathf.FloorToInt(s / Mathf.Max(1f, regrowth.BinMetres));

    // The share of this morning's growth missing at s because he picked there lately.
    float PickedOver(float s) => Mathf.Min(0.9f, picked.GetValueOrDefault(Bin(s)) * regrowth.SkipPerPick);

    // ---------- Layout ----------

    void PlaceDecor()
    {
        var rng = new RandomNumberGenerator { Seed = 11 };
        ShaderMaterial Look(string name, float fog, float grey, float shade)
        {
            var mat = new ShaderMaterial { Shader = GD.Load<Shader>("res://Shader/Depth.gdshader") };
            mat.SetShaderParameter("fog", fog);
            mat.SetShaderParameter("grey", grey);
            mat.SetShaderParameter("shade", shade);
            return looks[name] = mat;
        }
        var far = Look("far", 0.5f, 0.5f, 0f);
        var haze = Look("haze", 0.22f, 0.25f, 0f);
        var shade = Look("shade", 0f, 0.2f, 0.42f);
        // Which look a tree gets: none, or this one some of the time.
        System.Func<ShaderMaterial> Sometimes(ShaderMaterial m, float chance) => () => rng.Randf() < chance ? m : null;
        bool Foot(float s) => s > -10f && s < 9f;                     // the trailhead stays open for the family
        bool Trailhead(float s) => s > -7f && s < 8f;                 // where the props stand
        bool Never(float s) => false;

        // A row of `kind` along baseHeight, every gapMin..gapMax metres (closer together in the
        // woods, by `woods`), thinning out with height (`thin`), between minAlt and maxAlt.
        // Along the mountain (MinS..MaxS), or `from`..`to`.
        void Line(Node2D layer, System.Func<float, float> baseHeight, float gapMin, float gapMax, string kind, int sizeMin, int sizeMax,
            float maxAlt, System.Func<float, bool> skip, System.Func<ShaderMaterial> look = null, float woods = 0f, float thin = 0.45f, float minAlt = -99f,
            float from = float.NaN, float to = float.NaN)
        {
            if (float.IsNaN(from)) (from, to) = (MinS + 2f, MaxS);
            for (float s = from + rng.RandfRange(0f, gapMax); s < to; s += rng.RandfRange(gapMin, gapMax) / (1f + Forest(s) * woods))
            {
                float h = baseHeight(s);
                if (h > maxAlt || h < minAlt || skip(s) || rng.Randf() < h / maxAlt * thin)
                    continue;
                var sprite = new Sprite2D { Centered = false, Position = ToWorld(s, h), Material = look?.Invoke(), FlipH = rng.Randf() < 0.5f };
                layer.AddChild(sprite);
                decor.Add((sprite, kind, rng.RandiRange(sizeMin, sizeMax)));
                if (layer == frontLayer && kind is "pine" or "round")
                    frontTrees.Add(sprite);
            }
        }
        // Deep in the woods, the trees of the woods (trunks with crowns) take over from the pines and
        // round trees (the bushes stay as undergrowth).
        bool Woods(float s) => Forest(s) > 0.5f;
        // Farther back, rooted just behind the bank's edge: a row of grey trees in the mist (before
        // the trees of the woods, so they stand behind them).
        Line(deepLayer, s => BankHeight(s) - 0.4f, 1.5f, 3.5f, "pine", 1, 2, TreeLine, Woods, () => far, woods: 1f);
        Line(deepLayer, s => BankHeight(s) - 0.4f, 2.5f, 5f, "round", 0, 1, TreeLine, Woods, () => far);

        // In the woods, trees in rows by lightness (ArtLibrary.Trunks and Crowns), under everything
        // else in their layer: the palest far back in the fog, darker nearer, and now and then a
        // near-black one in front of him. Each is a bare trunk with a leafy crown over its top; a
        // row's crowns are laid over all its trunks and overlap, so together they make the roof of
        // leaves over the path. Closer together the deeper the woods; none in the open. They have
        // their own random numbers, so the rest of the layout does not depend on them.
        var trunkRng = new RandomNumberGenerator { Seed = 44 };
        void Trees(Node2D layer, int level, System.Func<float, float> baseHeight, float gapMin, float gapMax, System.Func<float, bool> skip,
            float from = float.NaN, float to = float.NaN)
        {
            if (float.IsNaN(from)) (from, to) = (MinS, MaxS);
            var tops = new List<Sprite2D>();
            for (float s = from + trunkRng.RandfRange(0f, gapMax); s < to; s += trunkRng.RandfRange(gapMin, gapMax) / (0.3f + Forest(s)))
            {
                if (trunkRng.Randf() > Forest(s) * 1.4f || skip(s))
                    continue;
                Tree(layer, level, s, baseHeight(s), tops);
            }
            foreach (var crown in tops)
                layer.AddChild(crown);
        }
        // One tree: its trunk now, its crown into `tops` (added after the row's trunks).
        void Tree(Node2D layer, int level, float s, float foot, List<Sprite2D> tops)
        {
            var shapes = ArtLibrary.Trunks(level);
            var tex = shapes[trunkRng.RandiRange(0, shapes.Count - 1)];
            var sprite = new Sprite2D { Texture = tex, Centered = false, Position = ToWorld(s, foot), FlipH = trunkRng.Randf() < 0.5f };
            Fit(sprite, 2);
            layer.AddChild(sprite);
            if (layer == frontLayer)
                frontTrees.Add(sprite);
            // The crown's lower edge, so that its top is just over the trunk's top.
            float bottom = foot + ArtLibrary.TrunkMetres[level] + ArtLibrary.CrownOver - ArtLibrary.CrownMetres[level];
            var crown = new Sprite2D { Centered = false, Position = ToWorld(s, bottom), FlipH = trunkRng.Randf() < 0.5f };
            tops.Add(crown);
            crowns.Add((crown, level, trunkRng.RandiRange(0, 999)));
        }
        Trees(deepLayer, 3, s => BankHeight(s) - 0.4f, 0.7f, 1.6f, Never);
        Trees(deepLayer, 2, s => BankHeight(s) - 0.3f, 1f, 2.4f, Never);
        Trees(backLayer, 1, BankHeight, 1.6f, 3.6f, Never);
        Trees(frontLayer, 0, s => LedgeHeight(s) - 0.3f, 5f, 11f, s => Foot(s) || NearHole(s, 1.8f));

        // Behind the path, on the bank: tall pines, low round trees, thick bushes, rocks (more of
        // them above the tree line). Bushes and rocks keep off the side trails round the holes.
        bool Trail(float s) => NearHole(s, DetourReach + 0.5f) || Mathf.Abs(s - ForkS - 0.5f) < 2.5f;   // and the old path at the fork
        Line(backLayer, BankHeight, 1.8f, 4.5f, "pine", 1, 2, TreeLine, Woods, Sometimes(haze, 0.4f), woods: 1.5f);
        Line(backLayer, BankHeight, 3f, 7f, "round", 0, 1, TreeLine, Woods, Sometimes(haze, 0.4f), woods: 1f);
        Line(backLayer, s => BankHeight(s) - 0.5f, 0.9f, 2.4f, "bush", 0, 1, ShrubLine, Trail, Sometimes(haze, 0.3f), woods: 0.5f, thin: 0.3f);
        Line(backLayer, s => BankHeight(s) - 0.2f, 4f, 10f, "rock", 0, 1, 90f, Trail, thin: 0.05f);
        Line(backLayer, s => BankHeight(s) - 0.2f, 1.5f, 4f, "rock", 0, 1, 90f, Trail, thin: 0f, minAlt: TreeLine);
        // On the path, along its back edge: pebbles and stones (grass tufts are drawn with the path).
        Line(pathLayer, s => SurfaceHeight(s) + 0.12f, 2.5f, 8f, "rock", 0, 0, 90f, s => Trailhead(s) || NearHole(s, 1.5f), thin: 0f);
        // In front, on the ledge just under the path: a row of bushes sunk in the thicket, a second row lower
        // down, rocks where the bushes give out, low round trees and tall pines (some in shade).
        // Kept clear round the holes so a hole is always seen coming.
        bool Clear(float s) => Foot(s) || NearHole(s, 1.8f);
        Line(frontLayer, s => LedgeHeight(s) - 0.2f, 0.9f, 2.2f, "bush", 0, 1, ShrubLine, Clear, Sometimes(shade, 0.35f), woods: 0.4f, thin: 0.2f);
        Line(frontLayer, s => LedgeHeight(s) - 0.7f, 1.3f, 3f, "bush", 1, 1, ShrubLine, Clear, Sometimes(shade, 0.6f), thin: 0.3f);
        Line(frontLayer, s => LedgeHeight(s) - 0.1f, 1.4f, 3.2f, "rock", 0, 1, 90f, Clear, Sometimes(shade, 0.3f), thin: 0f, minAlt: ShrubLine - 6f);
        Line(frontLayer, s => LedgeHeight(s) - 0.15f, 5f, 12f, "rock", 0, 1, ShrubLine, Clear, Sometimes(shade, 0.3f), thin: 0f);
        Line(frontLayer, LedgeHeight, 4.5f, 10f, "round", 0, 1, TreeLine, s => Clear(s) || Woods(s), Sometimes(shade, 0.4f));
        Line(frontLayer, LedgeHeight, 8f, 16f, "pine", 1, 2, TreeLine, s => Clear(s) || Woods(s), Sometimes(shade, 0.5f));

        // The fork: two old trees on the bank either side of where the old path goes in.
        var forkTops = new List<Sprite2D>();
        Tree(backLayer, 1, ForkS - 0.6f, BankHeight(ForkS - 0.6f), forkTops);
        Tree(backLayer, 1, ForkS + 2.6f, BankHeight(ForkS + 2.6f), forkTops);
        foreach (var crown in forkTops)
            backLayer.AddChild(crown);

        // The deep forest, with random numbers of its own (so the mountain's layout does not change
        // with it): old trees closer together at every depth, near-black ones passing in front of him
        // more often, undergrowth mostly in shade, rocks. No pines or round trees: only the old ones.
        rng = new RandomNumberGenerator { Seed = 12 };
        trunkRng = new RandomNumberGenerator { Seed = 45 };
        float a = DeepForestStart - 14f, b = DeepForestEnd + 14f;
        Trees(deepLayer, 3, s => BankHeight(s) - 0.4f, 0.5f, 1.1f, Never, a, b);
        Trees(deepLayer, 2, s => BankHeight(s) - 0.3f, 0.7f, 1.6f, Never, a, b);
        Trees(backLayer, 1, BankHeight, 1.1f, 2.6f, Never, a, b);
        Trees(frontLayer, 0, s => LedgeHeight(s) - 0.3f, 2.6f, 5.5f, Never, a, b);
        Line(backLayer, s => BankHeight(s) - 0.5f, 1f, 2.6f, "bush", 0, 1, 99f, Never, Sometimes(shade, 0.7f), thin: 0f, from: a, to: b);
        Line(backLayer, s => BankHeight(s) - 0.2f, 3f, 7f, "rock", 0, 1, 99f, Never, Sometimes(shade, 0.5f), thin: 0f, from: a, to: b);
        Line(frontLayer, s => LedgeHeight(s) - 0.4f, 1f, 2.4f, "bush", 0, 1, 99f, Never, Sometimes(shade, 0.85f), thin: 0f, from: a, to: b);
        Line(frontLayer, s => LedgeHeight(s) - 0.15f, 4f, 9f, "rock", 0, 1, 99f, Never, () => shade, thin: 0f, from: a, to: b);
        SetSeason("spring");
    }

    void PlaceProps()
    {
        void Prop(string name, float s, float lift = 0f)
        {
            var sprite = new Sprite2D { Texture = ArtLibrary.Prop(name), Centered = false };
            sprite.Offset = new Vector2(-sprite.Texture.GetWidth() / 2, -sprite.Texture.GetHeight() + 1);
            sprite.Position = ToWorld(s, GroundHeight(s) + lift);
            pathLayer.AddChild(sprite);
        }
        Prop("signpost", -1.5f);
        Prop("old_post", ForkS + 0.9f);
        // Traces of those the deep forest kept, and what he makes of each when he comes to it.
        void Trace(string name, float s, string line)
        {
            Prop(name, s);
            Traces.Add((name, s, line));
        }
        Trace("old_shrine", DeepForestStart + 20f, "A tiny stone shrine, its incense long cold. Someone prayed here for a person who never came home.");
        Trace("lost_basket", DeepForestStart + 39f, "A basket like yours, rotten through, still half full. Whoever carried it never came back for it.");
        Trace("broken_lantern", DeepForestStart + 57f, "A broken lantern hangs from a stake. Its owner must have been caught here by the dark.");
        Trace("old_hat", DeepForestStart + 76f, "A conical hat, grey with moss. Past it the path breaks up into a dozen animal trails.");
        Prop("cairn", -4.5f);
        Prop("log", 6.5f);
        Prop("lantern", 5f);
        footLantern = new PointLight2D
        {
            Texture = ArtLibrary.Glow(), TextureScale = 2.5f * ArtLibrary.Px, Color = new Color(1f, 0.75f, 0.4f), Energy = 0f,
            Position = ToWorld(5f, GroundHeight(5f)) + (new Vector2(4, -36) * ArtLibrary.Px).Round()
        };
        pathLayer.AddChild(footLantern);
    }

    // Stands a decor sprite on its spot, its foot `lift` world pixels down. Forest art made finer
    // than the world grid (ArtLibrary.Detail) is drawn that much smaller and smoothly filtered, so
    // the woods are less blocky than the rest.
    static void Fit(Sprite2D sprite, int lift)
    {
        var tex = sprite.Texture;
        int d = ArtLibrary.Detail(tex);
        sprite.Scale = Vector2.One / d;
        sprite.Offset = new Vector2(-tex.GetWidth() / 2, -tex.GetHeight() + lift * d);
        sprite.TextureFilter = d > 1 ? TextureFilterEnum.LinearWithMipmaps : TextureFilterEnum.ParentNode;
    }

    static Texture2D Dot(int w, int h, Color c)
    {
        var img = Image.CreateEmpty(w, h, false, Image.Format.Rgba8);
        img.Fill(c);
        return ImageTexture.CreateFromImage(img);
    }
}
