using Godot;

// Pixel-art rendering of the 3D world. The one real camera, Eye, sits in a SubViewport that
// renders at 1/Shrink of the screen (640x360 at 1280x720) and is blown up with nearest-neighbour
// filtering; Shader/Pixel.gdshader then cuts the colours down and dithers them. Shrink is 2 (finer
// than the HUD's 3-pixel grid) so the world reads less blocky than the interface.
//
// The SubViewport shares the main World3D, so the scene stays where it is: the other "cameras"
// (beside the man, in the house) are only markers, and Follow() tells Eye which one to sit on.
public partial class PixelView : SubViewportContainer
{
    public const int Shrink = 2;

    static PixelView instance;

    Camera3D eye;
    Node3D follow;

    public static Camera3D Eye => instance?.eye;

    public override void _EnterTree() => instance = this;

    public override void _Ready()
    {
        Stretch = true;
        StretchShrink = Shrink;
        TextureFilter = TextureFilterEnum.Nearest;
        MouseFilter = MouseFilterEnum.Ignore;
        eye = GetNode<Camera3D>("View/Eye");
        ProcessPriority = 1000;                           // after the camera rig has moved this frame
    }

    // Puts the eye on a marker (and keeps it there) with this field of view.
    public static void Follow(Node3D marker, float fov)
    {
        if (instance == null)
            return;
        instance.follow = marker;
        instance.eye.Fov = fov;
        instance.Snap();
    }

    public override void _Process(double delta) => Snap();

    void Snap()
    {
        if (follow != null && follow.IsInsideTree())
            eye.GlobalTransform = follow.GlobalTransform;
    }

    // Where a world point appears on screen, in HUD (canvas) coordinates.
    public static bool ToScreen(Vector3 world, out Vector2 screen)
    {
        screen = Vector2.Zero;
        if (instance == null || instance.eye.IsPositionBehind(world))
            return false;
        screen = instance.eye.UnprojectPosition(world) * Shrink;
        return true;
    }
}
