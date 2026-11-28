using Godot;

// Something worth bringing home, growing beside the mountain path (2D). It bobs gently so it
// stands out from the grass and flashes when the man is close enough to pick it up.
// Some goods grow deep in the earth (mushrooms, ginseng, bamboo shoots - ItemDef.Dig): only their
// top shows, over a patch of loose soil. He digs them up by holding E: the earth flies, a hole
// opens with the dug-out soil heaped either side, and the good comes up out of the ground bit by
// bit (Dug). He can stop and carry on later; the hole stays.
public partial class Collectible : Node2D
{
    public ItemDef Def;
    public float S;                                       // metres along the path
    public bool Highlighted;
    public float Dug;                                     // buried goods: 0 still in the earth .. 1 dug out
    public bool Digging;                                  // he is digging at it right now

    const float Peek = 0.4f;                              // how much of a buried good shows before he digs
    static readonly Color Hole = new("2b1d14"), Earth = new("7a5536"), EarthLight = new("a8794a");

    Sprite2D sprite;
    Node2D soil;
    CpuParticles2D dirt;
    float phase, drawnDug = -1f;

    public void Setup(ItemDef def, float s, float phaseOffset)
    {
        Def = def;
        S = s;
        phase = phaseOffset;
        sprite = new Sprite2D { Texture = ArtLibrary.Item(def.Id), Centered = false };
        AddChild(sprite);
        if (!def.Buried)
            return;
        // Low in the ground, it would be lost behind the bushes on the ledge in front of the path:
        // drawn over them so it can always be found.
        ZIndex = 11;
        // In front of the good: the hole and the heaps of earth round its foot, then the flying dirt.
        soil = new Node2D();
        soil.Draw += DrawSoil;
        AddChild(soil);
        var dot = Image.CreateEmpty(1, 1, false, Image.Format.Rgba8);
        dot.Fill(Colors.White);
        dirt = new CpuParticles2D
        {
            Amount = 16, Lifetime = 0.55f, Emitting = false, Position = new Vector2(0, -1), Direction = Vector2.Up, Spread = 55f,
            InitialVelocityMin = 28f, InitialVelocityMax = 55f, Gravity = new Vector2(0f, 190f), Color = Earth,
            Texture = ImageTexture.CreateFromImage(dot),
        };
        AddChild(dirt);
    }

    public override void _Process(double delta)
    {
        phase += (float)delta;
        Vector2 size = sprite.Texture.GetSize();
        if (Def.Buried)
        {
            // Only the top shows; the more he has dug, the more of it is out of the ground.
            int rows = Mathf.Clamp(Mathf.RoundToInt(size.Y * Mathf.Lerp(Peek, 1f, Dug)), 1, (int)size.Y);
            sprite.RegionEnabled = true;
            sprite.RegionRect = new Rect2(0, 0, size.X, rows);
            // It shakes a little under the digging.
            float shake = Digging && (int)(phase * 10f) % 2 == 0 ? 1f : 0f;
            sprite.Position = new Vector2(-Mathf.Floor(size.X / 2f) + shake, -rows + 1);
            dirt.Emitting = Digging;
            if (!Mathf.IsEqualApprox(drawnDug, Dug))
            {
                drawnDug = Dug;
                soil.QueueRedraw();
            }
        }
        else
        {
            float bob = Def.Shape is "log" or "hive" ? 0f : Mathf.Round(Mathf.Sin(phase * 2.5f));
            sprite.Position = new Vector2(-Mathf.Floor(size.X / 2f), -size.Y + bob);
        }
        // Close enough to pick up: it flashes bright (not while he is busy digging at it).
        sprite.Modulate = Highlighted && !Digging && (int)(phase * 6f) % 2 == 0 ? new Color(1.8f, 1.8f, 1.6f) : Colors.White;
    }

    // Untouched, a low patch of loose soil marks the spot; as he digs, the hole widens round the
    // good and the earth he throws out piles up either side.
    void DrawSoil()
    {
        int w = (int)sprite.Texture.GetWidth();
        int pit = Mathf.RoundToInt(w * (0.6f + 0.5f * Dug));
        int pile = Mathf.RoundToInt(3f + Dug * 5f);
        float heap = 2f + Dug * 3f;
        soil.DrawRect(new Rect2(-pit / 2, -1, pit, 3), Hole);
        for (int side = -1; side <= 1; side += 2)
        {
            int x0 = side < 0 ? -pit / 2 - pile : -pit / 2 + pit;
            for (int i = 0; i < pile; i++)
            {
                // A rounded heap, highest in its middle.
                int h = Mathf.Max(1, Mathf.RoundToInt(heap * Mathf.Sin((i + 0.5f) / pile * Mathf.Pi)));
                soil.DrawRect(new Rect2(x0 + i, 1 - h, 1, h + 1), Earth);
                soil.DrawRect(new Rect2(x0 + i, 1 - h, 1, 1), EarthLight);
            }
        }
    }
}
