# Lumenoir

A lightweight, mobile-first **2D game engine** written in C# — inspired by the clarity of Godot's scene/node workflow, but built as its own thing.

- **2D focused**: nodes, scenes, sprites, a simple game loop.
- **C# scripting**: write your game logic in C#.
- **Mobile first**: targets Android (APK) now, desktop later.
- **Minimal by design**: small surface area, easy to read, easy to extend.
- **AI-agent friendly**: the whole project is plain files (`.cs`, scenes/assets) in a repo — agents can edit code directly.

## Project layout

```
Lumenoir/
  Lumenoir.csproj        # Android app / engine host
  src/
    Engine/              # core engine (nodes, scene, renderer, input, time)
    Game/                # your game code (edit this)
    Platform/Android/    # Android entry activity
  Assets/                # game assets
  .github/workflows/     # CI builds (Android APK)
```

## Build (local)

Requires the .NET 10 SDK + JDK 21 + Android workload:

```sh
dotnet workload install android
dotnet build Lumenoir.csproj -c Release -f net10.0-android -p:AndroidPackageFormat=apk -p:EmbedAssembliesIntoApk=true
```

The signed APK will be in `bin/Release/net10.0-android/`.

> Note: a plain `dotnet build -c Debug` creates a FastDev APK without embedded `.dll` files — it won't open on its own. Always use Release (or pass `-p:EmbedAssembliesIntoApk=true`) for a sideloadable APK.

## Build (GitHub Actions)

Push to `main` or run the **Build Android** workflow manually. The workflow builds a self-contained Release APK (arm64, embedded C# assemblies, signed), verifies the signature + embedded assembly store + launcher activity, and uploads it as the `Lumenoir-android-apk` artifact. Signing uses a repo secret keystore so new builds install over old ones.

> If you previously installed an older debug/test Lumenoir APK, **uninstall it first** (its signing key changed).

## Make a game

1. Open `src/Game/GameScene.cs` and add nodes / logic.
2. Add assets to `Assets/` and reference them from your scene.
3. Build & run on your device.

## Core concepts (Godot-inspired, Lumenoir-native)

- **Node** – base object in the tree.
- **Node2D** – a node with position/rotation/scale.
- **SpriteNode** – draws an image/shape.
- **Scene** – a tree of nodes.
- **SceneTree** – runs the loop: update → render.
- **Signals** – plain C# events.

## Status

Early, minimal foundation. Android APK first; desktop export added later.

## License

MIT (see LICENSE).
