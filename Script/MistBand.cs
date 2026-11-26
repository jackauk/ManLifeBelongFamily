using Godot;

// A thin band of mist lying along a line of the mountain (the top of the bank): thickest at the
// ground, fading out a little higher. Drawn white; its colour comes from SelfModulate.
public partial class MistBand : Node2D
{
    public Climb2D World;
    public System.Func<float, float> Line;
    public float Thickness = 1.6f;                       // metres
    public float Alpha = 0.5f;

    public override void _Draw()
    {
        var solid = new Color(1, 1, 1, Alpha);
        var clear = new Color(1, 1, 1, 0);
        for (float s = World.MinS - 12f; s < World.MaxS + 12f; s += 1f)
        {
            float h0 = Line(s), h1 = Line(s + 1f);
            Vector2 a = World.ToWorld(s, h0 - 0.4f), b = World.ToWorld(s + 1f, h1 - 0.4f);
            Vector2 at = World.ToWorld(s, h0 + Thickness), bt = World.ToWorld(s + 1f, h1 + Thickness);
            DrawPolygon(new[] { at, bt, b, a }, new[] { clear, clear, solid, solid });
        }
    }
}
