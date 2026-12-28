using Lumenoir.Engine;

namespace Lumenoir.Game;

/// <summary>
/// Your game starts here. Build your node tree in Build().
/// This is the file AI agents (or you) edit to make the game.
/// </summary>
public static class GameScene
{
    public static Scene Build(int width, int height)
    {
        var root = new GameSceneRoot("Main", width, height);

        // A simple player square
        var player = new PlayerNode("Player")
        {
            Position = new Vec2(width / 2f - 32, height / 2f - 32),
            Size = new Vec2(64, 64),
            Color = new Color(0.35f, 0.75f, 0.95f, 1f)
        };

        // A ground/platform
        var ground = new SpriteNode("Ground")
        {
            Position = new Vec2(0, height - 120),
            Size = new Vec2(width, 120),
            Color = new Color(0.18f, 0.20f, 0.24f, 1f)
        };

        // A little floating target
        var target = new SpriteNode("Target")
        {
            Position = new Vec2(width * 0.7f, height * 0.35f),
            Size = new Vec2(48, 48),
            Color = new Color(0.95f, 0.55f, 0.25f, 1f)
        };

        root.AddChild(ground);
        root.AddChild(target);
        root.AddChild(player);

        return new Scene("Main", root);
    }
}

/// <summary>
/// Root node for the main scene. Holds shared state like screen size.
/// </summary>
public class GameSceneRoot : Node2D
{
    public int ScreenWidth { get; private set; }
    public int ScreenHeight { get; private set; }

    public GameSceneRoot(string name, int w, int h) : base(name)
    {
        ScreenWidth = w;
        ScreenHeight = h;
    }

    public void OnResize(int w, int h)
    {
        ScreenWidth = w;
        ScreenHeight = h;
        // reposition ground to bottom on resize
        var ground = GetChild<SpriteNode>("Ground");
        if (ground != null)
        {
            ground.Position = new Vec2(0, h - 120);
            ground.Size = new Vec2(w, 120);
        }
    }
}

/// <summary>
/// Example player node. Follows touch/drag on mobile, with a gentle bob when idle.
/// </summary>
public class PlayerNode : SpriteNode
{
    private float _time;

    public PlayerNode(string name) : base(name) { }

    protected override void Update(float delta)
    {
        _time += delta;
        var pos = Position;

        if (Input.PointerDown)
        {
            // Move toward touch point (simple exponential follow)
            float follow = Math.Clamp(delta * 12f, 0f, 1f);
            float targetX = Input.PointerPosition.X - Size.X * 0.5f;
            float targetY = Input.PointerPosition.Y - Size.Y * 0.5f;
            pos = new Vec2(pos.X + (targetX - pos.X) * follow,
                           pos.Y + (targetY - pos.Y) * follow);
        }
        else
        {
            // subtle idle bob when not touching
            pos.Y += (float)Math.Sin(_time * 2.0f) * 15f * delta;
        }

        Position = pos;
    }
}
