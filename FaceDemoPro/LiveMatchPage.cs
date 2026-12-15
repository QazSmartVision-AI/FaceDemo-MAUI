using FaceDemo.Services;

namespace FaceDemo;

internal sealed class LiveMatchPage : ContentPage
{
    private readonly Func<bool, Task> _onClose;
    private bool _closing;

    public LiveMatchPage(LiveFace face, Match match, bool mirrored, Func<bool, Task> onClose)
    {
        _onClose = onClose;
        Title = "Person identified";
        this.SetAppThemeColor(BackgroundColorProperty, Color.FromArgb("#F9F9FF"), Color.FromArgb("#111318"));
        var blue = Color.FromArgb("#1F5FC9");

        var back = new Button
        {
            Text = "‹", FontSize = 26, WidthRequest = 52, Padding = 0,
            TextColor = blue, BackgroundColor = Colors.Transparent,
        };
        back.Clicked += async (_, _) => await Close(false);
        var bar = new HorizontalStackLayout
        {
            HeightRequest = 56, Spacing = 8,
            Children = { back, new Label { Text = Title, FontSize = 21, VerticalOptions = LayoutOptions.Center } },
        };

        var photos = TwoColumns();
        photos.Add(PhotoPage.LabeledThumb("Camera", face.Crop, 140), 0);
        photos.Add(PhotoPage.LabeledThumb("Enrolled", match.Person.Photo, 140), 1);

        var scan = PhotoPage.FilledButton("Scan again");
        scan.BackgroundColor = Colors.Transparent;
        scan.TextColor = blue;
        scan.BorderWidth = 1;
        scan.BorderColor = blue;
        scan.Clicked += async (_, _) => await Close(false);
        var done = PhotoPage.FilledButton("Done");
        done.Clicked += async (_, _) => await Close(true);
        var actions = TwoColumns();
        actions.Margin = new Thickness(0, 8, 0, 0);
        actions.Add(scan, 0);
        actions.Add(done, 1);

        var scores = PhotoPage.Scores(face.Liveness.GetValueOrDefault(), face.Sharpness);
        var section = new VerticalStackLayout
        {
            Padding = 16, Spacing = 16,
            Children =
            {
                photos,
                new VerticalStackLayout
                {
                    Spacing = 4,
                    Children =
                    {
                        new Label { Text = match.Person.Name, FontSize = 24, FontAttributes = FontAttributes.Bold,
                            TextColor = Color.FromArgb("#1B7F3B"), HorizontalTextAlignment = TextAlignment.Center },
                        new Label { Text = $"Match score {match.Score:F2} (threshold {QsvService.MatchThreshold:F2})",
                            HorizontalTextAlignment = TextAlignment.Center },
                    },
                },
                scores,
            },
        };
        PhotoPage.AddAttributes(section, face.Attributes, mirrored);
        section.Children.Add(actions);

        var layout = new Grid { RowDefinitions = { new(GridLength.Auto), new(GridLength.Star) } };
        layout.Add(bar, 0, 0);
        layout.Add(new ScrollView { Content = section }, 0, 1);
        Content = layout;
    }

    protected override bool OnBackButtonPressed()
    {
        _ = Close(false);
        return true;
    }

    private async Task Close(bool done)
    {
        if (_closing) return;
        _closing = true;
        await Navigation.PopModalAsync();
        await _onClose(done);
    }

    private static Grid TwoColumns() => new()
    {
        ColumnSpacing = 12, ColumnDefinitions = { new(GridLength.Star), new(GridLength.Star) },
    };
}
