using FaceDemo.Services;
using Microsoft.Maui.Controls.Shapes;

namespace FaceDemo;

internal sealed class LiveResultPanel : Border
{
    private static readonly Color OnPanel = Color.FromArgb("#C7FFFFFF");
    private static readonly Color LiveColor = Color.FromArgb("#6DD58C");
    private static readonly Color SpoofColor = Color.FromArgb("#FFB4AB");
    private readonly Label _title = new() { FontSize = 20, FontAttributes = FontAttributes.Bold };
    private readonly Label _detail = new() { FontSize = 13, TextColor = OnPanel };
    private readonly Label _placeholder = new()
    {
        FontSize = 25, TextColor = Color.FromArgb("#44474E"),
        HorizontalTextAlignment = TextAlignment.Center, VerticalTextAlignment = TextAlignment.Center,
    };
    private readonly Image _photo = new() { Aspect = Aspect.AspectFill };
    private readonly Label _liveness = new() { FontSize = 13, FontAttributes = FontAttributes.Bold };
    private readonly Label _sharpness = new() { FontSize = 13, FontAttributes = FontAttributes.Bold, TextColor = Colors.White };
    private string? _photoData;
    private readonly FaceAttributesView _attributes = new(onCamera: true);

    public LiveResultPanel()
    {
        Margin = new Thickness(12, 0, 12, 12);
        Padding = 16;
        VerticalOptions = LayoutOptions.End;
        BackgroundColor = Color.FromArgb("#A6101418");
        Stroke = Color.FromArgb("#26FFFFFF");
        StrokeThickness = 1;
        StrokeShape = new RoundRectangle { CornerRadius = 24 };
        InputTransparent = true;
        IsVisible = false;

        var thumb = new Border
        {
            WidthRequest = 56, HeightRequest = 56, StrokeThickness = 0,
            StrokeShape = new RoundRectangle { CornerRadius = 8 },
            BackgroundColor = Color.FromArgb("#E1E2EC"),
            Content = new Grid { Children = { _placeholder, _photo } },
        };
        var header = new Grid
        {
            ColumnSpacing = 12,
            ColumnDefinitions = { new(GridLength.Auto), new(GridLength.Star) },
        };
        header.Add(thumb, 0);
        header.Add(new VerticalStackLayout
        {
            Spacing = 2, VerticalOptions = LayoutOptions.Center, Children = { _title, _detail },
        }, 1);
        var scores = new FlexLayout
        {
            Wrap = Microsoft.Maui.Layouts.FlexWrap.Wrap,
            Children = { Badge(_liveness), Badge(_sharpness) },
        };
        var column = new VerticalStackLayout
        {
            Spacing = 12, Children = { header, scores },
        };
        column.Children.Add(_attributes);
        Content = column;
    }

    public void Update(LiveFace face, bool live, Match? closest, int enrolled, bool mirrored)
    {
        var person = live && closest is { Score: >= QsvService.MatchThreshold } ? closest.Person : null;
        string threshold = $"(threshold {QsvService.MatchThreshold:F2})";

        if (!live)
        {
            _title.Text = "Spoof detected";
            _title.TextColor = SpoofColor;
            _detail.Text = "The liveness check failed, so the face was not identified.";
        }
        else if (enrolled == 0)
        {
            _title.Text = "No one is enrolled yet";
            _title.TextColor = Colors.White;
            _detail.Text = "Enroll a face first, then identify.";
        }
        else if (person is not null)
        {
            _title.Text = person.Name;
            _title.TextColor = LiveColor;
            _detail.Text = $"Match score {closest!.Score:F2} {threshold}";
        }
        else
        {
            _title.Text = "Unknown person";
            _title.TextColor = Colors.White;
            _detail.Text = $"Closest score {closest?.Score ?? 0:F2} {threshold}";
        }

        _placeholder.Text = live ? "♙" : "ⓘ";
        var photoData = person?.Photo;
        if (photoData != _photoData)
        {
            _photoData = photoData;
            _photo.Source = string.IsNullOrEmpty(photoData) ? null : MainPage.FromBase64(photoData);
        }
        _photo.IsVisible = _photo.Source is not null;
        _placeholder.IsVisible = !_photo.IsVisible;
        _liveness.Text = $"{(live ? "✓ Live" : "ⓘ Spoof")} · {face.Liveness:F2}";
        _liveness.TextColor = live ? LiveColor : SpoofColor;
        _sharpness.Text = $"⌖ Sharpness · {face.Sharpness:F0}";
        _attributes.Update(face.Attributes, mirrored);
        IsVisible = true;
    }

    private static Border Badge(Label label) => new()
    {
        Margin = new Thickness(0, 0, 8, 0), Padding = new Thickness(12, 6),
        BackgroundColor = Color.FromArgb("#1FFFFFFF"), StrokeThickness = 0,
        StrokeShape = new RoundRectangle { CornerRadius = 100 }, Content = label,
    };
}
