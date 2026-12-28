namespace Lumenoir.Engine;

/// <summary>
/// Minimal input state (touch/pointer). Wire up from the Android view later.
/// </summary>
public static class Input
{
    public static bool PointerDown { get; internal set; }
    public static Vec2 PointerPosition { get; internal set; } = Vec2.Zero;

    public static void SetPointer(bool down, float x, float y)
    {
        PointerDown = down;
        PointerPosition = new Vec2(x, y);
    }
}
