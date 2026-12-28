using Android.App;
using Android.Content.PM;
using Android.Opengl;
using Android.OS;
using Android.Views;
using Android.Widget;
using Javax.Microedition.Khronos.Opengles;
using Lumenoir.Engine;
using Lumenoir.Game;
using EngineColor = Lumenoir.Engine.Color;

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
    private FrameLayout? _rootLayout;
    private bool _fatalShown;

    protected override void OnCreate(Bundle? savedInstanceState)
    {
        base.OnCreate(savedInstanceState);

        try
        {
            _rootLayout = new FrameLayout(this);

            _glView = new GLSurfaceView(this);
            _glView.SetEGLContextClientVersion(2);
            _glView.PreserveEGLContextOnPause = true;
            _glView.SetRenderer(new LumenoirRenderer(this));
            _glView.RenderMode = Rendermode.Continuously;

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

            _rootLayout.AddView(_glView, new FrameLayout.LayoutParams(
                ViewGroup.LayoutParams.MatchParent, ViewGroup.LayoutParams.MatchParent));

            SetContentView(_rootLayout);
            Log.Info("Lumenoir MainActivity started");
        }
        catch (Exception ex)
        {
            ShowFatalError(ex);
        }
    }

    public void ReportFatalError(Exception ex) => ShowFatalError(ex);

    private void ShowFatalError(Exception ex)
    {
        if (_fatalShown) return;
        _fatalShown = true;

        RunOnUiThread(() =>
        {
            try
            {
                var tv = new TextView(this)
                {
                    Text = "Lumenoir hit an error:\n\n" + ex,
                    TextSize = 12f
                };
                tv.SetTextColor(global::Android.Graphics.Color.Rgb(255, 180, 180));
                tv.SetBackgroundColor(global::Android.Graphics.Color.Rgb(25, 18, 22));
                tv.SetPadding(24, 24, 24, 24);

                if (_rootLayout == null)
                {
                    SetContentView(tv);
                }
                else
                {
                    _rootLayout.AddView(tv, new FrameLayout.LayoutParams(
                        ViewGroup.LayoutParams.MatchParent, ViewGroup.LayoutParams.MatchParent));
                }
            }
            catch { }
        });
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
    private readonly MainActivity _activity;
    private readonly SceneTree _tree = new();
    private Renderer? _renderer;
    private long _lastTicks;
    private bool _loaded;

    public LumenoirRenderer(MainActivity activity)
    {
        _activity = activity;
    }

    public void OnSurfaceCreated(IGL10? gl, Javax.Microedition.Khronos.Egl.EGLConfig? config)
    {
        try
        {
            _lastTicks = DateTime.UtcNow.Ticks;
            _loaded = false;
            Log.Info("GL surface created");
        }
        catch (Exception ex)
        {
            Log.Error(ex.ToString());
            _activity.ReportFatalError(ex);
        }
    }

    public void OnSurfaceChanged(IGL10? gl, int width, int height)
    {
        try
        {
            if (_renderer == null)
                _renderer = new Renderer(width, height);
            else
                _renderer.Resize(width, height);

            if (!_loaded)
            {
                var scene = GameScene.Build(width, height);
                _tree.Load(scene);
                _loaded = true;
                Log.Info($"Scene '{scene.Name}' loaded ({width}x{height})");
            }
            else if (_tree.CurrentScene?.Root is GameSceneRoot root)
            {
                root.OnResize(width, height);
            }
        }
        catch (Exception ex)
        {
            Log.Error(ex.ToString());
            _activity.ReportFatalError(ex);
        }
    }

    public void OnDrawFrame(IGL10? gl)
    {
        try
        {
            long now = DateTime.UtcNow.Ticks;
            float delta = (now - _lastTicks) / (float)TimeSpan.TicksPerSecond;
            _lastTicks = now;
            if (delta > 0.1f) delta = 0.1f;
            if (delta < 0) delta = 0;

            _renderer?.Clear(new EngineColor(0.07f, 0.07f, 0.09f, 1f));
            _tree.Update(delta);
            if (_renderer != null) _tree.Render(_renderer);
        }
        catch (Exception ex)
        {
            Log.Error(ex.ToString());
            _activity.ReportFatalError(ex);
        }
    }
}
