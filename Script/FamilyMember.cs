using Godot;

// One of the man's family. Outdoors (2D side view) they appear at the foot of the mountain in the
// afternoon: they walk in from the house (off to the left), the wife waits looking up the slope
// with a baby in her arms, a toddler stays by her, an older child plays nearby and runs to meet
// its father. Indoors (3D) the house builds a body from MakeLook().
public partial class FamilyMember : Node2D
{
    public enum Kind { Wife, Daughter, Son }

    public string PersonName;
    public Kind Role;
    public float Age;
    public bool Expecting;
    public string Wish;                                   // item id, or null
    public bool WishGranted;

    public bool IsBaby => Role != Kind.Wife && Age < 1f;
    public bool CanWish => Role == Kind.Wife || Age >= 1.5f;
    public string Portrait => Role == Kind.Wife ? "wife" : IsBaby ? "baby" : Role == Kind.Son ? "son" : "daughter";
    public float S { get; private set; }                 // metres along the path

    Climb2D world;
    FamilyMember mother;
    Sprite2D sprite;
    Texture2D[] frames;
    float target;
    float idleTime;
    bool present;
    float walkPhase;
    bool facingRight = true;
    readonly RandomNumberGenerator rng = new();

    public void Setup(Climb2D world, FamilyMember mother)
    {
        this.world = world;
        this.mother = mother;
        rng.Seed = (ulong)(PersonName?.GetHashCode() ?? 1);
        sprite = new Sprite2D { Centered = false };
        AddChild(sprite);
        Rebuild();
        Visible = false;
    }

    // How this person looks at their age (and with a belly while expecting).
    public Body.Look MakeLook()
    {
        bool male = Role == Kind.Son;
        float age = Role == Kind.Wife ? 30f : Age;
        var look = new Body.Look
        {
            Height = Body.HeightForAge(age, male),
            HeadScale = Body.HeadScaleForAge(age),
            Skin = new Color(0.9f, 0.72f, 0.58f),
            Hair = new Color(0.12f, 0.08f, 0.06f),
            LongHair = !male,
            Skirt = !male && age >= 1f,
            Belly = Expecting,
        };
        switch (Role)
        {
            case Kind.Wife: look.Shirt = new Color(0.78f, 0.3f, 0.36f); look.Pants = new Color(0.38f, 0.22f, 0.32f); break;
            case Kind.Daughter: look.Shirt = new Color(0.95f, 0.6f, 0.7f); look.Pants = new Color(0.9f, 0.85f, 0.4f); break;
            default: look.Shirt = new Color(0.3f, 0.62f, 0.32f); look.Pants = new Color(0.25f, 0.3f, 0.45f); break;
        }
        if (IsBaby)
        {
            look.Shirt = look.Pants = new Color(0.95f, 0.93f, 0.85f);   // swaddled
            look.Skirt = false;
        }
        return look;
    }

    public void Rebuild()
    {
        var look = MakeLook();
        string sheet = IsBaby ? "baby" : Role == Kind.Wife ? "wife" : Role == Kind.Son ? "son" : "daughter";
        frames = ArtLibrary.Person(sheet, ArtLibrary.FromBody(look, IsBaby));
        SetFrame(0);
    }

    public void Say(string text, float seconds = 3.5f)
    {
        float h = frames[0].GetSize().Y * sprite.Scale.Y;
        Hud.Say2D(this, new Vector2(0, -h - 4), text, seconds);
    }

    // present: out at the foot of the mountain (otherwise at the house, hidden). manS: where he is.
    public void Tick(float dt, bool present, float manS, bool greeting)
    {
        if (present && !this.present)
            Arrive();
        this.present = present;
        Visible = present;
        if (!present)
            return;

        if (IsBaby && mother != null)
        {
            // In her arms, in front of her chest.
            S = mother.S;
            Position = mother.Position + (new Vector2(mother.facingRight ? 2 : -10, -17) * ArtLibrary.Px).Round();
            facingRight = mother.facingRight;
            SetFrame(0);
            return;
        }

        float speed = Role == Kind.Wife ? 1.8f : Mathf.Lerp(0.9f, 3.2f, Mathf.Clamp((Age - 1f) / 6f, 0f, 1f));
        float manDist = Mathf.Abs(manS - S);
        bool runToDad = false;
        if (Role == Kind.Wife)
            target = world.MeetS;
        else if ((Age >= 3f && manDist < 16f && manDist > 1.2f) || greeting)
        {
            target = manS - Mathf.Sign(manS - S) * 1.1f;
            speed *= 1.3f;
            runToDad = true;
        }
        else if ((idleTime -= dt) <= 0f && Mathf.Abs(target - S) < 0.2f)
        {
            float centre = Age < 3f && mother != null ? mother.S : world.MeetS;
            target = centre + rng.RandfRange(-1f, 1f) * (Age < 3f ? 1.5f : 4f);
            idleTime = rng.RandfRange(1.5f, 5f);
        }

        float to = target - S;
        bool walking = Mathf.Abs(to) > 0.12f;
        if (walking)
        {
            S += Mathf.Sign(to) * Mathf.Min(speed * dt, Mathf.Abs(to));
            facingRight = to > 0f;
            walkPhase += speed * dt * 1.6f;
        }
        else
        {
            // Look up the mountain for him, or at him once he is close.
            facingRight = manDist >= 12f || manS > S;
        }
        Position = world.ToWorld(S, world.GroundHeight(S));
        bool wave = Age >= 1f && manDist < 30f && manDist > 3f && !runToDad;
        SetFrame(walking ? 1 + (int)walkPhase % 4 : wave && (int)(Time.GetTicksMsec() / 300) % 2 == 0 ? 6 : 0);
    }

    void Arrive()
    {
        // Walk out from the house, off to the left.
        S = world.HomeS + rng.RandfRange(-2f, 1f);
        target = world.MeetS;
        idleTime = 2f;
    }

    void SetFrame(int i)
    {
        sprite.Texture = frames[Mathf.Clamp(i, 0, frames.Length - 1)];
        Vector2 size = sprite.Texture.GetSize() * sprite.Scale;
        sprite.FlipH = !facingRight;
        sprite.Position = new Vector2(-Mathf.Floor(size.X / 2f), -size.Y + 1);
    }
}
