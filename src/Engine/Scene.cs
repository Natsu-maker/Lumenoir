namespace Lumenoir.Engine;

/// <summary>
/// A scene is a named tree of nodes. Keep scenes small and composable.
/// </summary>
public class Scene
{
    public string Name { get; }
    public Node Root { get; }

    public Scene(string name, Node root)
    {
        Name = name;
        Root = root;
    }
}
