using System.Diagnostics;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using OpenTK.Wpf;
using PTICA.Rendering;
using PTICA.ViewModels;

namespace PTICA.Views;

// Класс WorldView: WPF-хост OpenGL-контроля.
public partial class WorldView : UserControl
{
    private readonly Renderer _renderer = new();
    private readonly AssetManager _assets = new();
    private readonly Stopwatch _clock = new();

    private MainViewModel? _vm;
    private bool _glInitialized;
    private bool _disposed;

    public Renderer Renderer => _renderer;
    public AssetManager Assets => _assets;

    public WorldView()
    {
        InitializeComponent();

        var settings = new GLWpfControlSettings { MajorVersion = 3, MinorVersion = 3 };
        GlControl.Start(settings);

        CompositionTarget.Rendering += OnCompositionRendering;
        Loaded += (_, _) => TakeKeyboardFocus();
        KeyDown += OnKeyDown;
        KeyUp += OnKeyUp;
        MouseMove += OnMouseMove;
        MouseLeftButtonDown += (_, _) =>
        {
            var mouse = GetMousePhysical();
            _vm?.Input.MouseMove(mouse.x, mouse.y);
            _vm?.Input.MouseDown(true);
            CaptureMouse();
            TakeKeyboardFocus();
        };
        MouseLeftButtonUp += (_, _) =>
        {
            _vm?.Input.MouseUp(true);
            ReleaseMouseCaptureIfNoButtonsDown();
        };
        LostMouseCapture += (_, _) =>
        {
            _vm?.Input.MouseUp(true);
            _vm?.Input.MouseUp(false);
            _vm?.Input.MiddleMouseUp();
        };
        MouseRightButtonDown += (_, _) =>
        {
            var mouse = GetMousePhysical();
            _vm?.Input.MouseMove(mouse.x, mouse.y);
            _vm?.Input.MouseDown(false);
            CaptureMouse();
        };
        MouseRightButtonUp += (_, _) =>
        {
            _vm?.Input.MouseUp(false);
            ReleaseMouseCaptureIfNoButtonsDown();
        };
        MouseDown += (_, e) =>
        {
            if (e.ChangedButton != MouseButton.Middle)
                return;
            var mouse = GetMousePhysical();
            _vm?.Input.MouseMove(mouse.x, mouse.y);
            _vm?.Input.MiddleMouseDown();
            CaptureMouse();
            TakeKeyboardFocus();
            e.Handled = true;
        };
        MouseUp += (_, e) =>
        {
            if (e.ChangedButton != MouseButton.Middle)
                return;
            _vm?.Input.MiddleMouseUp();
            ReleaseMouseCaptureIfNoButtonsDown();
            e.Handled = true;
        };
    }

    public void BindViewModel(MainViewModel vm) => _vm = vm;

    private void OnCompositionRendering(object? sender, EventArgs e) => GlControl.InvalidateVisual();

    public void TakeKeyboardFocus() { Focus(); GlControl.Focus(); }

    public void Shutdown()
    {
        if (_disposed) return;
        _disposed = true;
        CompositionTarget.Rendering -= OnCompositionRendering;
        _renderer.Shutdown();
        _assets.Dispose();
    }

    private (float x, float y) GetMousePhysical()
    {
        var p = Mouse.GetPosition(GlControl);
        var dpi = VisualTreeHelper.GetDpi(GlControl);
        return ((float)(p.X * dpi.DpiScaleX), (float)(p.Y * dpi.DpiScaleY));
    }

    private void ReleaseMouseCaptureIfNoButtonsDown()
    {
        if (_vm?.Input.MouseLeft != true &&
            _vm?.Input.MouseRight != true &&
            _vm?.Input.MouseMiddle != true &&
            IsMouseCaptured)
        {
            ReleaseMouseCapture();
        }
    }

    private void OnKeyDown(object sender, KeyEventArgs e) => _vm?.Input.KeyDown(e.Key);
    private void OnKeyUp(object sender, KeyEventArgs e) => _vm?.Input.KeyUp(e.Key);
    private void OnMouseMove(object sender, MouseEventArgs e)
    {
        var mouse = GetMousePhysical();
        _vm?.Input.MouseMove(mouse.x, mouse.y);
    }

    private void GlControl_OnRender(TimeSpan delta)
    {
        var vm = _vm;
        if (vm == null) return;

        var dpi = VisualTreeHelper.GetDpi(GlControl);
        int w = (int)(GlControl.ActualWidth * dpi.DpiScaleX);
        int h = (int)(GlControl.ActualHeight * dpi.DpiScaleY);
        if (w <= 0 || h <= 0) return;

        if (!_glInitialized)
        {
            _glInitialized = true;
            _renderer.Initialize(w, h);
            vm.Initialize();
            _clock.Start();
        }
        else
        {
            _renderer.Resize(w, h);
        }

        float time = (float)_clock.Elapsed.TotalSeconds;
        float dt = time - _lastTime;
        if (dt < 0f) dt = 0f;
        if (dt > 0.1f) dt = 0.1f;
        _lastTime = time;

        vm.Tick(dt);
    }

    private float _lastTime;
}
