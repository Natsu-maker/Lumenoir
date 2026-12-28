# Lumenoir Architecture

Lumenoir borrows the *good ideas* from engines like Godot — scenes, a tree of nodes, signals, a deterministic main loop — without copying Godot's code or trying to be a 3D-capable kitchen sink.

## Core ideas (clean-room concepts)

| Concept | Lumenoir type | Role |
|---|---|---|
| Node | `Node` | Base unit of behavior. Has a name, parent, children, lifecycle (`Ready`, `Update`, `Draw`). |
| 2D Transform | `Node2D` | Adds `Position`, `Rotation`, `Scale` and computes `GlobalPosition` from the parent chain. |
| Visual | `SpriteNode` | Draws something. Right now a colored rectangle (easy placeholder until texture sprites land). |
| Scene | `Scene` | Named tree with a `Root` node. Build your scene in C# (a code-built scene, like a simple tree builder). |
| Tree / Loop | `SceneTree` | Holds the current scene and runs `Update` + `Render` every frame. |
| Signals | C# `event` / `Action` | Decoupled communication (add your own events on nodes as needed). |
| Input | `Input` (static) | Simple touch/pointer state fed from Android's `MotionEvent`. |
| Renderer | `Renderer` | Small OpenGL ES 2.0 renderer. One shader, unit quad, draws rectangles. |

## Loop

```
OnSurfaceCreated -> (GL context ready)
OnSurfaceChanged -> build Renderer + GameScene.Build(w, h) -> SceneTree.Load(scene)
OnDrawFrame (each frame) ->
    dt = clamp(now - last)
    Renderer.Clear(bg)
    SceneTree.Update(dt)   -> calls Update(dt) on every node (parent first)
    SceneTree.Render(r)    -> calls Draw(r) on every visible node
```

## Extending (good next steps)

1. **Texture sprites** — add a `Texture` loader (`BitmapFactory` on Android) + textured quad shader in `Renderer`.
2. **Camera2D** — apply a world-to-screen transform uniform in `Renderer`.
3. **Collision** — simple AABB checks (`Rect` overlap helper) for a 2D platformer.
4. **Scenes as data (optional)** — a tiny `.json`/`.lscn` scene loader so non-coders can arrange nodes without recompiling. Keep it optional — C#-built scenes are fastest to iterate for AI agents.

## AI agent notes

- `src/Game/**` is your sandbox. Build scenes in `GameScene.cs`.
- Keep engine code in `src/Engine/**` clean and dependency-free (only Android GL calls in `Renderer`).
- Don't add heavy NuGet dependencies without a good reason — the point is *lightweight*.
