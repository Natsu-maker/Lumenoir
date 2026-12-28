using Android.App;
using Android.Content.PM;
using Android.Opengl;
using Android.OS;
using Android.Views;
using Javax.Microedition.Khronos.Opengles;
using Lumenoir.Engine;
using Lumenoir.Game;

namespace Lumenoir.Platform.Android;

[Activity(
    Label = "Lumenoir",
    MainLauncher = true,
    ConfigurationChanges = ConfigChanges.Orientation | ConfigChanges.ScreenSize | ConfigChanges.KeyboardHidden,
    Theme = "@android:style/Theme.DeviceDefault.NoActionBar.Fullscreen"
)]
public class MainActivity : Activity
{
    private GLSurfaceView? _glView;

    protected override void OnCreate(Bundle? savedInstanceState)
    {
        base.OnCreate(savedInstanceState);

        _glView = new GLSurfaceView(this);
        _glView.SetEGLContextClientVersion(2);
        _glView.PreserveEGLContextOnPause = true;
        _glView.SetRenderer(new LumenoirRenderer());
        _glView.RenderMode = Rendermode.Continuously;

        // Minimal touch -> input bridge
        _glView.Touch += (sender, e) =>
        {
            var action = e.Event?.ActionMasked;
            var x = e.Event?.GetX() ?? 0f;
            var y = e.Event?.GetY() ?? 0f;
            if (action == MotionEventActions.Down || action == MotionEventActions.Move)
                Input.SetPointer(true, x, y);
            else if (action == MotionEventActions.Up || action == MotionEventActions.Cancel)
                Input.SetPointer(false, x, y);
        };

        SetContentView(_glView);
    }

    protected override void OnPause()
    {
        base.OnPause();
        _glView?.OnPause();
    }

    protected override void OnResume()
    {
        base.OnResume();
        _glView?.OnResume();
    }
}

public class LumenoirRenderer : Java.Lang.Object, GLSurfaceView.IRenderer
{
    private readonly SceneTree _tree = new();
    private Renderer? _renderer;
    private long _lastTicks;
    private bool _loaded;

    public void OnSurfaceCreated(IGL10? gl, Javax.Microedition.Khronos.Egl.EGLConfig? config)
    {
        _lastTicks = DateTime.UtcNow.Ticks;
        _loaded = false;
        Log.Info("Surface created");
    }

    public void OnSurfaceChanged(IGL10? gl, int width, int height)
    {
        if (_renderer == null)
            _renderer = new Renderer(width, height);
        else
            _renderer.Resize(width, height);

        if (!_loaded)
        {
            // Load the game scene (edit src/Game/GameScene.cs to build your game)
            var scene = GameScene.Build(width, height);
            _tree.Load(scene);
            _loaded = true;
            Log.Info($"Scene '{scene.Name}' loaded ({width}x{height})");
        }
        else
        {
            // keep scene aware of new size if needed
            if (_tree.CurrentScene?.Root is GameSceneRoot root)
                root.OnResize(width, height);
        }
    }

    public void OnDrawFrame(IGL10? gl)
    {
        long now = DateTime.UtcNow.Ticks;
        float delta = (now - _lastTicks) / (float)TimeSpan.TicksPerSecond;
        _lastTicks = now;
        // clamp delta to avoid big jumps after pause
        if (delta > 0.1f) delta = 0.1f;
        if (delta < 0) delta = 0;

        _renderer?.Clear(new Color(0.07f, 0.07f, 0.09f, 1f));
        _tree.Update(delta);
        if (_renderer != null) _tree.Render(_renderer);
    }
}
