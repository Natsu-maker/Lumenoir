namespace Lumenoir.Engine;

/// <summary>
/// A node with a 2D transform (position, rotation, scale).
/// </summary>
public class Node2D : Node
{
    public Vec2 Position { get; set; } = new(0, 0);
    public float Rotation { get; set; } = 0f; // radians
    public Vec2 Scale { get; set; } = new(1, 1);

    public Node2D(string name = "Node2D") : base(name) { }

    public Vec2 GlobalPosition
    {
        get
        {
            if (Parent is Node2D p) return p.GlobalPosition + Position;
            return Position;
        }
    }
}

public record struct Vec2(float X, float Y)
{
    public static Vec2 Zero => new(0, 0);
    public static Vec2 operator +(Vec2 a, Vec2 b) => new(a.X + b.X, a.Y + b.Y);
    public static Vec2 operator -(Vec2 a, Vec2 b) => new(a.X - b.X, a.Y - b.Y);
    public static Vec2 operator *(Vec2 a, float s) => new(a.X * s, a.Y * s);
}
