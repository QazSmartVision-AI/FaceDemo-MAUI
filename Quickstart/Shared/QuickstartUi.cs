using QsvDemo;
using Microsoft.Maui.Controls.Shapes;

namespace QsvQuickstart;

internal static class QuickstartUi
{
    internal static readonly Color Green = Color.FromArgb("#1B7F3B");
    internal static readonly Color Red = Color.FromArgb("#BA1A1A");
    internal static readonly Color Blue = Color.FromArgb("#1F5FC9");

    public static Button Button(string text) => new()
    {
        Text = text, CornerRadius = 24, HeightRequest = 48,
        BackgroundColor = Colors.Transparent, TextColor = Blue, BorderColor = Blue, BorderWidth = 1,
    };

    public static Label Code(string text) => new()
    {
        Text = text, FontFamily = "monospace", FontSize = 13, LineBreakMode = LineBreakMode.WordWrap,
    };

    public static View Section(string title, params View[] children)
    {
        var stack = new VerticalStackLayout { Spacing = 12 };
        stack.Children.Add(new Label { Text = title, FontSize = 16, FontAttributes = FontAttributes.Bold });
        foreach (var child in children) stack.Children.Add(child);
        var border = new Border
        {
            Padding = 16, StrokeThickness = 0, Content = stack,
            StrokeShape = new RoundRectangle { CornerRadius = 14 },
        };
        border.SetAppThemeColor(VisualElement.BackgroundColorProperty, Color.FromArgb("#EEF0F9"), Color.FromArgb("#242731"));
        return border;
    }

    public static ScrollView Body(params View[] children)
    {
        var stack = new VerticalStackLayout { Padding = 16, Spacing = 16 };
        foreach (var child in children) stack.Children.Add(child);
        return new ScrollView { Content = stack };
    }

    public static ImageSource Image(byte[] bytes) =>
        ImageSource.FromStream(() => new MemoryStream(bytes));
}

internal sealed class PhotoSlot
{
    private readonly Label _status;
    private readonly Image _preview = new() { Aspect = Aspect.AspectFit, HeightRequest = 220, IsVisible = false };
    private readonly Button _gallery = QuickstartUi.Button("Gallery");
    private readonly Button _camera = QuickstartUi.Button("Camera");

    public PhotoSlot(string title, string placeholder, Func<PhotoSlot, bool, Task> pick)
    {
        _status = QuickstartUi.Code(placeholder);
        var sources = new Grid
        {
            ColumnSpacing = 12, ColumnDefinitions = { new(GridLength.Star), new(GridLength.Star) },
        };
        sources.Add(_gallery, 0);
        sources.Add(_camera, 1);
        _gallery.Clicked += async (_, _) => await pick(this, false);
        _camera.Clicked += async (_, _) => await pick(this, true);
        Section = QuickstartUi.Section(title, _preview, _status, sources);
    }

    public View Section { get; }
    public Analysis? Analysis { get; private set; }

    public void SetEnabled(bool enabled)
    {
        _gallery.IsEnabled = enabled;
        _camera.IsEnabled = enabled;
    }

    public void Show(Analysis? result, string status)
    {
        Analysis = result;
        _status.Text = status;
        _preview.Source = result is null ? null : QuickstartUi.Image(result.Preview);
        _preview.IsVisible = result is not null;
    }
}

internal abstract class PhotoExercise : ContentPage
{
    protected PhotoExercise(PhotoSdk sdk) => Sdk = sdk;

    protected PhotoSdk Sdk { get; }
    protected abstract PhotoSlot[] Slots { get; }
    private bool _busy;

    protected async Task Pick(PhotoSlot slot, bool camera)
    {
        if (_busy) return;
        _busy = true;
        foreach (var item in Slots) item.SetEnabled(false);

        try
        {
            if (camera && !MediaPicker.Default.IsCaptureSupported)
                throw new InvalidOperationException("Photo capture is unavailable on this device.");
            var file = camera
                ? await MediaPicker.Default.CapturePhotoAsync()
                : await MauiUi.PickPhoto();
            if (file is null) return;

            slot.Show(null, "Analyzing…");
            UpdateVerdict();
            var result = await Sdk.Analyze(file);
            slot.Show(result, result.Log);
            OnAnalyzed(slot, result);
            UpdateVerdict();
        }
        catch (Exception error)
        {
            slot.Show(null, $"{error.GetType().Name}: {error.Message}");
            UpdateVerdict();
        }
        finally
        {
            foreach (var item in Slots) item.SetEnabled(true);
            _busy = false;
        }
    }

    protected virtual void OnAnalyzed(PhotoSlot slot, Analysis result) { }
    protected abstract void UpdateVerdict();
}
