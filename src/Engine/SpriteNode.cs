namespace Lumenoir.Engine;

/// <summary>
/// Draws a simple colored rectangle (placeholder sprite). Swap in textures later.
/// </summary>
public class SpriteNode : Node2D
{
    public Vec2 Size { get; set; } = new(64, 64);
    public Color Color { get; set; } = Color.White;

    public SpriteNode(string name = "Sprite") : base(name) { }

    protected override void Draw(Renderer renderer)
    {
        renderer.DrawRect(GlobalPosition, Size * 1.0f, Color);
    }
}

public record struct Color(float R, float G, float B, float A = 1f)
{
    public static Color White => new(1, 1, 1, 1);
    public static Color Black => new(0, 0, 0, 1);
    public static Color Red => new(0.9f, 0.2f, 0.2f, 1);
    public static Color Green => new(0.2f, 0.8f, 0.3f, 1);
    public static Color Blue => new(0.2f, 0.5f, 0.9f, 1);
    public static Color FromHex(uint hex, float a = 1f)
    {
        float r = ((hex >> 16) & 0xFF) / 255f;
        float g = ((hex >> 8) & 0xFF) / 255f;
        float b = (hex & 0xFF) / 255f;
        return new Color(r, g, b, a);
    }
}
