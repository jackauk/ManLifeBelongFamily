using Godot;
using System.Collections.Generic;
using System.Linq;

// The man's family: his wife from the start, then a daughter and later a son, as planned in
// Config/game.json. Keeps the household's Food, Warmth and Joy (0-100), each member's wish for
// the day, and plays out each night: eating, keeping warm, worrying if he was late, and the big
// moments of their life together.
public partial class Family : Node
{
    public const float MaxStat = 100f;

    public float Food, Warmth, Joy;
    public readonly List<FamilyMember> Members = new();
    public FamilyMember Wife => Members[0];

    GameConfig config;
    Climb2D world;
    int nextChild;                                        // index into config.Children
    int expectingSince = -1;                              // day the news came, -1 when not expecting

    public void Setup(GameConfig config, Climb2D world)
    {
        this.config = config;
        this.world = world;
        Food = config.StartStats.Food;
        Warmth = config.StartStats.Warmth;
        Joy = config.StartStats.Joy;

        var wife = new FamilyMember { Name = "Wife", PersonName = config.Wife.Name, Role = FamilyMember.Kind.Wife, Age = config.Wife.Age };
        world.Actors.AddChild(wife);
        wife.Setup(world, null);
        Members.Add(wife);
    }

    public bool Expecting => expectingSince >= 0;

    // A new morning: everyone wishes for something the mountain gives in this season.
    public void NewDay(int day)
    {
        string season = config.SeasonOf(day).Name;
        var rng = new RandomNumberGenerator { Seed = (ulong)(day * 7919 + 13) };
        foreach (var m in Members)
        {
            m.WishGranted = false;
            m.Wish = null;
            if (!m.CanWish)
                continue;
            string key = m.Role == FamilyMember.Kind.Wife ? "wife" : m.Role == FamilyMember.Kind.Daughter ? "daughter" : "son";
            if (config.Wishes.TryGetValue(key, out var all))
            {
                var list = all.Where(id => config.Item(id)?.GrowsIn(season) ?? false).ToList();
                if (list.Count == 0)
                    continue;
                // A toddler wants something sweet: berries if there are any.
                m.Wish = m.Role != FamilyMember.Kind.Wife && m.Age < 3f && list.Contains("berry") ? "berry" : list[rng.RandiRange(0, list.Count - 1)];
            }
        }
    }

    // The man hands over his basket. Returns what to tell the player, line by line.
    public List<string> Receive(List<ItemDef> items)
    {
        var lines = new List<string>();
        if (items.Count == 0)
            return lines;
        float food = 0f, warmth = 0f, joy = 0f;
        foreach (var item in items)
        {
            food += item.Food;
            warmth += item.Warmth;
            joy += item.Joy;
            var wisher = Members.FirstOrDefault(m => m.Wish == item.Id && !m.WishGranted);
            if (wisher != null)
            {
                wisher.WishGranted = true;
                joy += config.Needs.WishJoy;
                wisher.Say(wisher.Role == FamilyMember.Kind.Wife ? $"{item.Name}! Thank you, dear." : $"{item.Name}! Thank you, Dad!");
                lines.Add($"{wisher.PersonName} is so happy with the {item.Name.ToLower()}!");
            }
        }
        Food = Mathf.Min(Food + food, MaxStat);
        Warmth = Mathf.Min(Warmth + warmth, MaxStat);
        Joy = Mathf.Min(Joy + joy, MaxStat);
        if (lines.Count == 0)
            Wife.Say("You're back! Let's go home.");
        var gains = new List<string>();
        if (food > 0f) gains.Add($"FOOD +{food:0}");
        if (warmth > 0f) gains.Add($"WARMTH +{warmth:0}");
        if (joy > 0f) gains.Add($"JOY +{joy:0}");
        lines.Insert(0, $"You gave {Wife.PersonName} {items.Count} thing{(items.Count == 1 ? "" : "s")}: {string.Join("  ", gains)}");
        return lines;
    }

    // The night after day `day`. hoursLate: past sunset when he got home; lost: never made it.
    // wentDeep: he went into the deep forest today; told: he told his wife this morning he would
    // (she then waits only a little after sunset and goes home, so she worries far less);
    // lostInForest: the deep forest is where he lost his way.
    public List<string> ResolveNight(int day, float hoursLate, bool lost, bool wet = false, bool wentDeep = false, bool told = false, bool lostInForest = false)
    {
        var n = config.Needs;
        var df = config.DeepForest;
        var lines = new List<string>();
        var season = config.SeasonOf(day);
        string wife = Wife.PersonName;

        if (lost && lostInForest && told)
        {
            Joy -= df.ToldLostJoy;
            lines.Add($"You lost your way in the deep forest and only found the path at midnight. {wife} had gone home as you agreed, and kept the lamp burning for you.");
        }
        else if (lost && lostInForest)
        {
            Joy -= df.UntoldLostJoy;
            lines.Add($"Nobody knew where you were. {wife} searched the foot of the mountain with a torch, in tears, until you stumbled out of the deep forest at midnight.");
        }
        else if (lost)
        {
            Joy -= n.LostJoy;
            lines.Add($"You lost your way in the dark and only came down at midnight. {wife} was in tears.");
        }
        else if (hoursLate > 0.05f && told)
        {
            float waited = Mathf.Min(hoursLate, df.ToldWaitHours);
            Joy -= n.LateJoyPerHour * waited;
            lines.Add(hoursLate > df.ToldWaitHours
                ? $"{wife} waited a little at the foot of the mountain, then went home as you agreed."
                : $"{wife} waited at the foot of the mountain {Mathf.Max(hoursLate, 0.1f):0.0} hours after sundown.");
        }
        else if (hoursLate > 0.05f && wentDeep)
        {
            Joy -= n.LateJoyPerHour * hoursLate * df.UntoldLateFactor;
            lines.Add($"{wife} waited at the foot of the mountain {Mathf.Max(hoursLate, 0.1f):0.0} hours after sundown, not knowing where you had gone.");
        }
        else if (hoursLate > 0.05f)
        {
            Joy -= n.LateJoyPerHour * hoursLate;
            lines.Add($"{wife} waited at the foot of the mountain {Mathf.Max(hoursLate, 0.1f):0.0} hours after sundown.");
        }
        else
        {
            Joy += n.HomeOnTimeJoy;
            lines.Add($"You came down before dark. {Wife.PersonName} smiles.");
        }

        foreach (var m in Members.Where(m => m.Wish != null && !m.WishGranted))
            lines.Add($"{m.PersonName} wished for {config.Item(m.Wish)?.Name.ToLower() ?? m.Wish}. Maybe tomorrow.");

        float eat = n.AdultFood * 2f + Members.Where(m => m.Role != FamilyMember.Kind.Wife).Sum(m => m.IsBaby ? n.BabyFood : n.ChildFood);
        Food -= eat;
        if (Food < 0f)
        {
            Food = 0f;
            Joy -= n.HungryJoy;
            lines.Add(Members.Count > 1 ? "There was not enough food. The children went to bed hungry." : "There was not enough food tonight.");
        }
        else
            lines.Add($"Supper for {Members.Count + 1}: the family ate {eat:0} food.");

        float burn = n.HouseWarmth + n.WarmthPerPerson * (Members.Count + 1) + season.ExtraWarmth;
        if (season.ExtraWarmth >= 4f)
            lines.Add("A cold winter night: the fire burned extra wood.");
        if (wet)
        {
            burn += 3f;
            lines.Add("You came home soaked; the fire dried your clothes.");
        }
        Warmth -= Mathf.Max(burn, 0f);
        if (Warmth < 0f)
        {
            Warmth = 0f;
            Joy -= n.ColdJoy;
            lines.Add("The fire went out. The house was cold tonight.");
        }
        Joy -= n.JoyDecay;

        // The children grow.
        foreach (var child in Members.Where(m => m.Role != FamilyMember.Kind.Wife))
        {
            float before = child.Age;
            child.Age += config.YearsPerDay;
            string milestone = Milestone(child, before, child.Age);
            if (milestone != null)
                lines.Add(milestone);
            child.Rebuild();
        }

        // Life's big moments.
        if (Expecting && nextChild < config.Children.Count)
        {
            var plan = config.Children[nextChild];
            if (day - expectingSince >= plan.PregnancyDays)
            {
                Born(plan);
                lines.Add($"*** A baby {(plan.Role == "son" ? "boy" : "girl")} is born! You name {(plan.Role == "son" ? "him" : "her")} {plan.Name}. ***");
                expectingSince = -1;
                nextChild++;
                Joy += 25f;
            }
        }
        else if (!Expecting && nextChild < config.Children.Count)
        {
            var plan = config.Children[nextChild];
            if (day >= plan.ExpectingDay)
            {
                if (Joy >= plan.MinJoy)
                {
                    expectingSince = day;
                    Wife.Expecting = true;
                    Wife.Rebuild();
                    lines.Add($"*** {Wife.PersonName} has wonderful news: she is expecting a baby! ***");
                    Joy += 10f;
                }
                else
                    lines.Add($"{Wife.PersonName} is too worried and tired these days. A happier home would help.");
            }
        }

        Food = Mathf.Clamp(Food, 0f, MaxStat);
        Warmth = Mathf.Clamp(Warmth, 0f, MaxStat);
        Joy = Mathf.Clamp(Joy, 0f, MaxStat);
        return lines;
    }

    void Born(ChildPlan plan)
    {
        Wife.Expecting = false;
        Wife.Rebuild();
        var child = new FamilyMember
        {
            Name = plan.Name, PersonName = plan.Name, Age = 0f,
            Role = plan.Role == "son" ? FamilyMember.Kind.Son : FamilyMember.Kind.Daughter
        };
        world.Actors.AddChild(child);
        child.Setup(world, Wife);
        Members.Add(child);
    }

    // present: the family are out at the foot of the mountain; greeting: he has just come back to them.
    public void Tick(float dt, bool present, float manS, bool greeting)
    {
        // The wife first: a baby in her arms follows her.
        foreach (var m in Members)
            m.Tick(dt, present, manS, greeting);
    }

    public static string AgeText(FamilyMember m)
    {
        if (m.Role == FamilyMember.Kind.Wife) return m.Expecting ? "WIFE, EXPECTING" : "WIFE";
        if (m.Age < 1f) return $"BABY, {Mathf.FloorToInt(m.Age * 12f)} MO";
        return $"{(m.Role == FamilyMember.Kind.Son ? "SON" : "DAUGHTER")}, {Mathf.FloorToInt(m.Age)} Y";
    }

    static string Milestone(FamilyMember c, float before, float after)
    {
        bool Crossed(float age) => before < age && after >= age;
        if (Crossed(1f)) return $"{c.PersonName} took {Their(c)} first steps!";
        if (Crossed(2f)) return $"{c.PersonName} said \"Daddy\" today.";
        if (Crossed(3f)) return $"{c.PersonName} runs around the yard now, and waits for you at sundown.";
        if (Crossed(6f)) return $"{c.PersonName} asks to climb the mountain with you one day.";
        if (Crossed(10f)) return $"{c.PersonName} helps {Their(c)} mother in the garden every day.";
        return null;
    }

    static string Their(FamilyMember c) => c.Role == FamilyMember.Kind.Son ? "his" : "her";
}
