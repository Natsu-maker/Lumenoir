namespace Lumenoir.Engine;

/// <summary>
/// Base object in the scene tree. Inspired by Godot's Node, but minimal.
/// </summary>
public class Node
{
    public string Name { get; set; }
    public Node? Parent { get; private set; }
    public List<Node> Children { get; } = new();
    public bool IsReady { get; private set; }
    public bool Visible { get; set; } = true;

    public Node(string name = "Node")
    {
        Name = name;
    }

    public void AddChild(Node child)
    {
        if (child.Parent != null) child.Parent.RemoveChild(child);
        child.Parent = this;
        Children.Add(child);
        if (IsReady) child._ReadyInternal();
    }

    public void RemoveChild(Node child)
    {
        if (Children.Remove(child))
        {
            child.Parent = null;
        }
    }

    public T? GetChild<T>(string name) where T : Node => Children.OfType<T>().FirstOrDefault(c => c.Name == name);

    internal void _ReadyInternal()
    {
        if (IsReady) return;
        Ready();
        IsReady = true;
        foreach (var c in Children.ToList()) c._ReadyInternal();
    }

    internal void _UpdateInternal(float delta)
    {
        Update(delta);
        foreach (var c in Children.ToList()) c._UpdateInternal(delta);
    }

    internal void _DrawInternal(Renderer renderer)
    {
        if (!Visible) return;
        Draw(renderer);
        foreach (var c in Children.ToList()) c._DrawInternal(renderer);
    }

    /// <summary>Called once when the node enters the tree.</summary>
    protected virtual void Ready() { }

    /// <summary>Called every frame.</summary>
    protected virtual void Update(float delta) { }

    /// <summary>Called every frame to draw.</summary>
    protected virtual void Draw(Renderer renderer) { }
}
