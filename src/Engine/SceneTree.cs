namespace Lumenoir.Engine;

/// <summary>
/// Owns the running scene and drives the update/render loop.
/// </summary>
public class SceneTree
{
    public Scene? CurrentScene { get; private set; }

    public void Load(Scene scene)
    {
        CurrentScene = scene;
        scene.Root._ReadyInternal();
    }

    public void Update(float delta)
    {
        CurrentScene?.Root._UpdateInternal(delta);
    }

    public void Render(Renderer renderer)
    {
        CurrentScene?.Root._DrawInternal(renderer);
    }
}
