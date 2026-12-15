using FaceDemo.Services;

namespace FaceDemo.Controls;

/// <summary>A cross-platform (Android-backed) live camera view that runs the Face SDK per frame.</summary>
public class QsvCameraView : View
{
    public static readonly BindableProperty LensFacingProperty =
        BindableProperty.Create(nameof(LensFacing), typeof(string), typeof(QsvCameraView), "front");

    public string LensFacing
    {
        get => (string)GetValue(LensFacingProperty);
        set => SetValue(LensFacingProperty, value);
    }

    /// <summary>Raised for every analyzed frame (on a background thread — marshal to the UI thread).</summary>
    public event EventHandler<LiveFrame>? FramesAnalyzed;

    public void OnFrames(LiveFrame frame) => FramesAnalyzed?.Invoke(this, frame);
}
