using FaceDemo.Controls;
using FaceDemo.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Maui.Handlers;

namespace FaceDemo.Platform;

/// <summary>Hosts the native <see cref="QsvCameraController"/> for a <see cref="QsvCameraView"/>.</summary>
public class QsvCameraViewHandler : ViewHandler<QsvCameraView, QsvCameraController>
{
    public static readonly IPropertyMapper<QsvCameraView, QsvCameraViewHandler> PropertyMapper =
        new PropertyMapper<QsvCameraView, QsvCameraViewHandler>(ViewMapper)
        {
            [nameof(QsvCameraView.LensFacing)] = MapLensFacing,
        };

    public QsvCameraViewHandler() : base(PropertyMapper) { }

    protected override QsvCameraController CreatePlatformView()
    {
        var qsv = IPlatformApplication.Current!.Services.GetRequiredService<QsvService>();
        return new QsvCameraController(Context!, qsv);
    }

    protected override void ConnectHandler(QsvCameraController platformView)
    {
        base.ConnectHandler(platformView);
        platformView.Frames += OnFrames;
        platformView.Start();
    }

    protected override void DisconnectHandler(QsvCameraController platformView)
    {
        platformView.Frames -= OnFrames;
        platformView.Release();
        base.DisconnectHandler(platformView);
    }

    private void OnFrames(object? sender, LiveFrame frame) => VirtualView?.OnFrames(frame);

    private static void MapLensFacing(QsvCameraViewHandler handler, QsvCameraView view) =>
        handler.PlatformView?.SetLensFacing(view.LensFacing);
}
