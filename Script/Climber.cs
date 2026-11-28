using Godot;
using System.Collections.Generic;
using System.Linq;

// The player in the 2D side view: a man with a basket on his back who walks the path up the
// mountain (right) and back down (left). S is how far along the path he is (metres from the foot
// of the mountain), Height how high he is. Walking uphill and running tire him; a heavy basket and
// a wet or snowy path slow him; when he is spent he can only trudge until he gets his breath back.
// Holes in the path can be jumped (a full basket jumps lower: run and jump) or walked around: W near
// a hole steps him onto the side trail on the bank behind it (OnDetour), slower, and he comes back
// onto the path at its far end. Fall into one and he is stuck at the bottom (InHole) until the
// game lets him climb out the way he came.
// Digging a good out of the earth (Digging) holds him in place, bent to it, and tires him.
// After dusk a lantern lights his way.
public partial class Climber : Node2D
{
    [Export] public float WalkSpeed = 4.2f;
    [Export] public float RunSpeed = 7f;
    [Export] public float JumpSpeed = 4.6f;
    [Export] public float MaxStamina = 100f;

    public float Capacity = 12f;
    public float Stamina;
    public bool Controllable = true;
    public float WeatherPace = 1f;
    public bool Exhausted { get; private set; }
    public float Speed { get; private set; }
    public float Grade { get; private set; }
    public float S { get; private set; }                 // metres along the path from the foot
    public float Height { get; private set; }            // metres above the foot's ground level
    public bool FacingRight { get; private set; } = true;
    public bool InHole { get; private set; }
    public bool OnDetour => detour != null;
    public bool Digging { get; private set; }
    (float Start, float End)? detour;                    // the hole whose side trail he is on
    public bool AutoAround = GameArgs.Has("--around");  // testing: with --walk, takes the side trail
    public float AutoWalk = GameArgs.Has("--walk") ? 1f : 0f;   // testing: walks right by himself
    public readonly List<ItemDef> Basket = new();
    public float Load => Basket.Sum(i => i.Weight);

    public static readonly Body.Look Look = new()
    {
        Height = 1.74f, HeadScale = 1f,
        Skin = new Color(0.86f, 0.66f, 0.5f), Shirt = new Color(0.2f, 0.36f, 0.55f),
        Pants = new Color(0.3f, 0.25f, 0.2f), Hair = new Color(0.1f, 0.08f, 0.07f)
    };

    Climb2D world;
    Sprite2D body, basket;
    PointLight2D lantern;
    Texture2D[] frames;
    float vy;
    bool onGround = true;
    float walkPhase, digPhase;
    bool fellGoingRight;
    const float Gravity = 12f;

    public void Setup(Climb2D world, float capacity)
    {
        this.world = world;
        Capacity = capacity;
        Stamina = MaxStamina;
        frames = ArtLibrary.Person("man", ArtLibrary.FromBody(Look));
        basket = new Sprite2D { Centered = false, ZIndex = -1 };
        AddChild(basket);
        body = new Sprite2D { Centered = false, Texture = frames[0] };
        AddChild(body);
        lantern = new PointLight2D { Texture = ArtLibrary.Glow(), TextureScale = 2.2f * ArtLibrary.Px, Color = new Color(1f, 0.78f, 0.45f), Energy = 0f, Position = new Vector2(6, -14) * ArtLibrary.Px };
        AddChild(lantern);
        UpdateSprites();
    }

    public void Add(ItemDef item)
    {
        if (item != null)
            Basket.Add(item);
        UpdateSprites();
    }

    public List<ItemDef> EmptyBasket()
    {
        var all = new List<ItemDef>(Basket);
        Basket.Clear();
        UpdateSprites();
        return all;
    }

    // He kneels to dig at the good s metres along the path, facing it; StopDigging lets him go on.
    public void DigAt(float s)
    {
        Digging = true;
        FacingRight = s >= S;
    }

    public void StopDigging() => Digging = false;

    public void SetDarkness(float darkness) => lantern.Energy = Mathf.SmoothStep(0.25f, 0.7f, darkness) * 1.3f;

    public void Teleport(float s, bool facingRight = true)
    {
        S = s;
        detour = null;
        ZIndex = 0;
        Height = world.GroundHeight(s);
        vy = 0f;
        onGround = true;
        FacingRight = facingRight;
        Position = world.ToWorld(S, Height);
        UpdateSprites();
    }

    public override void _PhysicsProcess(double delta)
    {
        if (world == null)
            return;
        float dt = (float)delta;
        float input = 0f;
        bool run = false, jump = false, around = false;
        if (Controllable)
        {
            input = (Input.IsPhysicalKeyPressed(Key.D) || Input.IsPhysicalKeyPressed(Key.Right) ? 1f : 0f)
                - (Input.IsPhysicalKeyPressed(Key.A) || Input.IsPhysicalKeyPressed(Key.Left) ? 1f : 0f);
            input = Mathf.Clamp(input + AutoWalk, -1f, 1f);
            run = Input.IsPhysicalKeyPressed(Key.Shift);
            jump = Input.IsPhysicalKeyPressed(Key.Space);
            around = Input.IsPhysicalKeyPressed(Key.W) || Input.IsPhysicalKeyPressed(Key.Up) || AutoAround;
        }

        if (InHole || Digging)
            input = 0f;
        if (Digging)
            jump = around = false;
        // Step onto the side trail around a hole (not from inside the hole or mid-jump).
        if (around && onGround && !InHole && detour == null && world.HoleAt(S) == null && world.DetourAt(S) is { } h)
        {
            detour = h;
            ZIndex = -8;                                  // behind the path, in front of the bank
        }
        Grade = input != 0f ? (world.SurfaceHeight(S + input * 0.7f) - world.SurfaceHeight(S)) / 0.7f : 0f;
        if (Stamina <= 0f) Exhausted = true;
        else if (Stamina > MaxStamina * 0.3f) Exhausted = false;

        float loadShare = Mathf.Clamp(Load / Capacity, 0f, 1f);
        bool running = run && !Exhausted && input != 0f;
        float speed = running ? RunSpeed : WalkSpeed;
        if (Grade > 0f) speed *= Mathf.Clamp(1f - Grade * 0.55f, 0.4f, 1f);
        speed *= (1f - 0.4f * loadShare) * WeatherPace;
        if (Exhausted) speed *= 0.55f;
        if (detour != null) speed *= 0.6f;                // the side trail is narrow and winding

        float effort = 0f;
        if (running) effort += 11f;
        if (Digging) effort += 6f;
        if (Grade > 0.05f && input != 0f) effort += Grade * 9f * (1f + loadShare);
        if (effort > 0f) Stamina -= effort * dt;
        else Stamina += (input != 0f ? 7f : 14f) * dt;
        Stamina = Mathf.Clamp(Stamina, 0f, MaxStamina);

        // Along the path - unless a hole's wall is in the way - and up and down.
        float Ground(float s) => detour is { } d ? world.DetourHeight(s, d) : world.GroundHeight(s);
        var (lo, hi) = world.Bounds(S);                  // the mountain path, or the deep forest
        float next = Mathf.Clamp(S + input * speed * dt, lo, hi);
        if (Ground(next) <= Height + 0.3f)
            S = next;
        // Off either end of the side trail: back on the path.
        if (detour is { } dd && (S <= dd.Start - Climb2D.DetourReach || S >= dd.End + Climb2D.DetourReach))
        {
            detour = null;
            ZIndex = 0;
        }
        float ground = Ground(S);
        if (onGround && ground < Height - 0.3f)
        {
            // Walked off the edge of a hole.
            onGround = false;
            vy = 0f;
            fellGoingRight = FacingRight;
        }
        if (onGround && jump && !InHole && detour == null && Stamina > 8f && !Exhausted)
        {
            vy = JumpSpeed * (1f - 0.3f * loadShare);
            onGround = false;
            Stamina -= 8f;
        }
        if (onGround)
            Height = ground;
        else
        {
            vy -= Gravity * dt;
            Height += vy * dt;
            if (Height <= ground)
            {
                Height = ground;
                onGround = true;
                if (detour == null && world.HoleAt(S) != null)
                {
                    InHole = true;
                    fellGoingRight = FacingRight;
                }
            }
        }
        Speed = Mathf.Abs(input) * speed;
        if (input != 0f)
            FacingRight = input > 0f;

        // Animation: walk frames by distance covered.
        walkPhase += Speed * dt * 1.6f;
        digPhase = Digging ? digPhase + dt : 0f;
        int frame = !onGround ? 5 : Speed > 0.1f ? 1 + (int)walkPhase % 4 : 0;
        body.Texture = frames[frame];
        Position = world.ToWorld(S, Height);
        UpdateSprites();
    }

    // Out of the hole, back on the side he came from.
    public void ClimbOut()
    {
        if (world.HoleAt(S) is { } hole)
            Teleport(fellGoingRight ? hole.Start - 0.4f : hole.End + 0.4f, fellGoingRight);
        InHole = false;
    }

    void UpdateSprites()
    {
        if (body == null)
            return;
        Vector2 size = body.Texture.GetSize();
        body.FlipH = !FacingRight;
        // Digging, he bends to the spade and up again.
        float dip = Digging && (int)(digPhase * 5f) % 2 == 0 ? Mathf.Round(2 * ArtLibrary.Px) : 0f;
        body.Position = new Vector2(-Mathf.Floor(size.X / 2f), -size.Y + 1 + dip);
        basket.Texture = ArtLibrary.Basket(Basket.Count > 0);
        // A drawn man (Art/) already carries an empty basket: only show ours, full, over it.
        bool artMan = ArtLibrary.HasArt("family_sprite_1") || ArtLibrary.HasArt("man");
        basket.Visible = !artMan || Basket.Count > 0;
        basket.ZIndex = artMan ? 1 : -1;
        // On his back: behind him, at the shoulders.
        basket.FlipH = !FacingRight;
        basket.Position = new Vector2(Mathf.Round((FacingRight ? -9 : 2) * ArtLibrary.Px), -size.Y + Mathf.Round(9 * ArtLibrary.Px) + dip);
        lantern.Position = new Vector2(FacingRight ? 5 : -5, -12) * ArtLibrary.Px;
    }
}
