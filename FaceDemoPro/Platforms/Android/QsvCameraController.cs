using Android.Content;
using Android.Graphics;
using Android.Widget;
using AndroidX.Camera.Core;
using AndroidX.Camera.Lifecycle;
using AndroidX.Camera.View;
using AndroidX.Core.Content;
using AndroidX.Lifecycle;
using FaceDemo.Services;
using Java.Util.Concurrent;
using JavaObject = Java.Lang.Object;

namespace FaceDemo.Platform;

/// <summary>
/// Native CameraX preview + per-frame analysis. Runs the Face SDK on each frame and raises
/// <see cref="Frames"/>; the MAUI layer draws boxes and does matching. Mirrors the Kotlin
/// CameraController used by the other ports.
/// </summary>
public sealed class QsvCameraController : FrameLayout, ILifecycleOwner, ImageAnalysis.IAnalyzer
{
    private readonly PreviewView _previewView;
    private readonly LifecycleRegistry _registry;
    private readonly IExecutorService _analysisExecutor;
    private readonly QsvService _qsv;
    private ProcessCameraProvider? _provider;
    private bool _useFront = true;
    private volatile bool _busy;

    public event EventHandler<LiveFrame>? Frames;

    public QsvCameraController(Context context, QsvService qsv) : base(context)
    {
        _qsv = qsv;
        _previewView = new PreviewView(context)
        {
            LayoutParameters = new LayoutParams(LayoutParams.MatchParent, LayoutParams.MatchParent),
        };
        _previewView.SetScaleType(PreviewView.ScaleType.FillCenter!);
        AddView(_previewView);
        _registry = new LifecycleRegistry(this);
        _registry.HandleLifecycleEvent(AndroidX.Lifecycle.Lifecycle.Event.OnCreate!);
        _analysisExecutor = Executors.NewSingleThreadExecutor()!;
    }

    public Lifecycle Lifecycle => _registry;

    public void SetLensFacing(string facing)
    {
        _useFront = facing != "back";
        if (_provider != null) Bind();
    }

    public void Start()
    {
        _registry.HandleLifecycleEvent(AndroidX.Lifecycle.Lifecycle.Event.OnStart!);
        _registry.HandleLifecycleEvent(AndroidX.Lifecycle.Lifecycle.Event.OnResume!);
        var future = ProcessCameraProvider.GetInstance(Context!)!;
        future.AddListener(new Java.Lang.Runnable(() =>
        {
            _provider = (ProcessCameraProvider)future.Get()!;
            Bind();
        }), ContextCompat.GetMainExecutor(Context!)!);
    }

    public void Release()
    {
        _registry.HandleLifecycleEvent(AndroidX.Lifecycle.Lifecycle.Event.OnDestroy!);
        _provider?.UnbindAll();
        _provider = null;
        if (!_analysisExecutor.IsShutdown) _analysisExecutor.Shutdown();
    }

    private void Bind()
    {
        var provider = _provider;
        if (provider is null) return;
        provider.UnbindAll();
        var selector = _useFront ? CameraSelector.DefaultFrontCamera : CameraSelector.DefaultBackCamera;
        var preview = new Preview.Builder().Build();
        var analysisBuilder = new ImageAnalysis.Builder();
        analysisBuilder.SetBackpressureStrategy(ImageAnalysis.StrategyKeepOnlyLatest);
        var analysis = analysisBuilder.Build();
        if (selector is null || preview is null || analysis is null) return;

        preview.SetSurfaceProvider(ContextCompat.GetMainExecutor(Context!)!, _previewView.SurfaceProvider);
        analysis.SetAnalyzer(_analysisExecutor, this);
        try
        {
            provider.BindToLifecycle(this, selector, new UseCase[] { preview, analysis });
        }
        catch { /* camera may be unavailable */ }
    }

    public void Analyze(IImageProxy? image)
    {
        if (image is null) return;
        if (_busy) { image.Close(); return; }
        _busy = true;
        try
        {
            var info = image.ImageInfo;
            if (info is null) return;
            using var raw = image.ToBitmap();
            if (raw is null) return;

            using var upright = Upright(raw, info.RotationDegrees);
            var frame = _qsv.ProcessFrame(upright, _useFront);
            Android.Util.Log.Info("QSVLIVE", $"frame faces={frame.Faces.Count} {frame.FrameWidth}x{frame.FrameHeight} subs={(Frames == null ? 0 : 1)}");
            Frames?.Invoke(this, frame);
        }
        catch (System.Exception ex) { Android.Util.Log.Error("QSVLIVE", "frame failed: " + ex); }
        finally
        {
            image.Close();
            _busy = false;
        }
    }

    private static Bitmap Upright(Bitmap raw, int rotation)
    {
        if (rotation % 360 == 0) return Bitmap.CreateBitmap(raw, 0, 0, raw.Width, raw.Height)!;
        var m = new Matrix();
        m.PostRotate(rotation);
        return Bitmap.CreateBitmap(raw, 0, 0, raw.Width, raw.Height, m, true)!;
    }
}
