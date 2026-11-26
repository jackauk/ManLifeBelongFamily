using Godot;

// Something worth bringing home, growing beside the mountain path (2D). It bobs gently so it
// stands out from the grass and flashes when the man is close enough to pick it up.
public partial class Collectible : Node2D
{
    public ItemDef Def;
    public float S;                                       // metres along the path
    public bool Highlighted;

    Sprite2D sprite;
    float phase;

    public void Setup(ItemDef def, float s, float phaseOffset)
    {
        Def = def;
        S = s;
        phase = phaseOffset;
        sprite = new Sprite2D { Texture = ArtLibrary.Item(def.Id), Centered = true };
        AddChild(sprite);
    }

    public override void _Process(double delta)
    {
        phase += (float)delta;
        float h = sprite.Texture.GetSize().Y;
        float bob = Def.Shape is "log" or "hive" ? 0f : Mathf.Round(Mathf.Sin(phase * 2.5f));
        sprite.Position = new Vector2(0, -h / 2f + bob);
        // Close enough to pick up: it flashes bright.
        sprite.Modulate = Highlighted && (int)(phase * 6f) % 2 == 0 ? new Color(1.8f, 1.8f, 1.6f) : Colors.White;
    }
}
