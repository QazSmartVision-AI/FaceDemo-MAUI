using System.Text.Json;
using FaceDemo.Controls;
using FaceDemo.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Maui.Handlers;
using ObjCRuntime;
using UIKit;

namespace FaceDemo.Platform;

public sealed class QsvCameraViewHandler : ViewHandler<QsvCameraView, UIView>
{
    private static readonly IPropertyMapper<QsvCameraView, QsvCameraViewHandler> Mapper =
        new PropertyMapper<QsvCameraView, QsvCameraViewHandler>(ViewMapper)
        {
            [nameof(QsvCameraView.LensFacing)] = MapLensFacing,
        };

    private readonly object _gate = new();
    private IntPtr _camera;
    private Timer? _timer;

    public QsvCameraViewHandler() : base(Mapper) { }

    protected override UIView CreatePlatformView()
    {
        var service = IPlatformApplication.Current!.Services.GetRequiredService<QsvService>();
        _camera = IosNative.CreateCamera(service.IosEngine);
        return Runtime.GetNSObject<UIView>(IosNative.CameraView(_camera))
            ?? throw new InvalidOperationException("The iOS camera preview could not be created.");
    }

    protected override void ConnectHandler(UIView platformView)
    {
        base.ConnectHandler(platformView);
        var cameraView = VirtualView;
        MapLensFacing(this, cameraView);
        _timer = new Timer(_ => ReadFrame(cameraView), null, TimeSpan.Zero, TimeSpan.FromMilliseconds(100));
    }

    protected override void DisconnectHandler(UIView platformView)
    {
        _timer?.Dispose();
        _timer = null;
        lock (_gate)
        {
            if (_camera != IntPtr.Zero)
            {
                IosNative.CloseCamera(_camera);
                _camera = IntPtr.Zero;
            }
        }
        base.DisconnectHandler(platformView);
    }

    private void ReadFrame(QsvCameraView cameraView)
    {
        lock (_gate)
        {
            if (_camera == IntPtr.Zero) return;
            var json = IosNative.ReadAndFree(IosNative.CameraFrame(_camera));
            if (json is not null && JsonSerializer.Deserialize(json, IosJsonContext.Default.LiveFrame) is { } frame)
                cameraView.OnFrames(frame);
        }
    }

    private static void MapLensFacing(QsvCameraViewHandler handler, QsvCameraView view)
    {
        lock (handler._gate)
        {
            if (handler._camera != IntPtr.Zero)
                IosNative.CameraLens(handler._camera, view.LensFacing == "back" ? 0 : 1);
        }
    }
}
