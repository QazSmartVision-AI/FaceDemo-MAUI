using QsvDemo;
using FaceDemo.Services;
using Microsoft.Maui.Controls.Shapes;

namespace FaceDemo;

internal sealed class PhotoPage : ContentPage
{
    private static readonly Color Blue = Color.FromArgb("#1F5FC9");
    private static readonly Color Green = Color.FromArgb("#1B7F3B");
    private static readonly Color Red = Color.FromArgb("#BA1A1A");

    public PhotoPage(QsvService qsv, PhotoAnalysis analysis, string? suggestedName = null)
    {
        bool enroll = suggestedName is not null;
        bool live = analysis.Liveness >= QsvService.LivenessThreshold;
        Title = enroll ? "Enroll face" : "Identify face";
        this.SetAppThemeColor(BackgroundColorProperty, Color.FromArgb("#F9F9FF"), Color.FromArgb("#111318"));

        var section = new VerticalStackLayout { Padding = 16, Spacing = 16 };
        if (enroll)
        {
            section.Children.Add(Thumb(analysis.CropBase64, 180));
        }
        else
        {
            var candidates = live ? qsv.Search(analysis.Template, 3) : Array.Empty<Match>();
            var best = candidates.FirstOrDefault();
            bool matched = best is { Score: >= QsvService.MatchThreshold };
            var photos = new Grid
            {
                ColumnDefinitions = { new(GridLength.Star), new(GridLength.Star) },
            };
            photos.Add(LabeledThumb("Photo", analysis.CropBase64), 0);
            photos.Add(LabeledThumb("Best match", matched ? best!.Person.Photo : null), 1);
            section.Children.Add(photos);
            string result = !live ? "Spoof detected" : matched ? best!.Person.Name
                : best is null ? "No one is enrolled yet" : "Unknown person";
            string detail = !live ? "The liveness check failed, so the face was not identified."
                : matched ? $"Match score {best!.Score:F2} (threshold {QsvService.MatchThreshold:F2})"
                : best is null ? "Enroll a face first, then identify."
                : $"No enrolled person scored above {QsvService.MatchThreshold:F2}.";
            section.Children.Add(new VerticalStackLayout
            {
                Spacing = 4,
                Children =
                {
                    new Label { Text = result, FontSize = 24, FontAttributes = FontAttributes.Bold,
                        HorizontalTextAlignment = TextAlignment.Center,
                        TextColor = !live ? Red : matched ? Green : null },
                    new Label { Text = detail, HorizontalTextAlignment = TextAlignment.Center },
                },
            });
            section.Children.Add(Scores(analysis.Liveness, analysis.Sharpness));
            AddAttributes(section, analysis.Attributes);
            if (candidates.Count > 0) section.Children.Add(Candidates(candidates, qsv.EnrolledCount));
            var done = FilledButton("Done");
            done.Clicked += async (_, _) => await Navigation.PopModalAsync();
            section.Children.Add(done);
        }

        if (enroll)
        {
            section.Children.Add(Scores(analysis.Liveness, analysis.Sharpness));
            AddAttributes(section, analysis.Attributes);
            if (qsv.FindByName(suggestedName!) is not null)
            {
                section.Children.Add(Card(new Label
                {
                    Text = $"This face looks like {suggestedName}. Enroll under the same name to add another photo.",
                }));
            }
            var name = new Entry { Text = suggestedName, Placeholder = "Name", ReturnType = ReturnType.Done };
            section.Children.Add(Card(new VerticalStackLayout
            {
                Children = { new Label { Text = "Name", FontSize = 12 }, name },
            }));
            var save = FilledButton("Enroll");
            name.TextChanged += (_, _) => save.IsEnabled = !string.IsNullOrWhiteSpace(name.Text);
            async Task Save()
            {
                if (!save.IsEnabled || string.IsNullOrWhiteSpace(name.Text)) return;
                save.IsEnabled = false;
                var person = qsv.Enroll(name.Text, analysis.Template, analysis.CropBase64);
                await this.ShowAlert("Face enrolled", $"{person.Name} was saved.", "OK");
                await Navigation.PopModalAsync();
            }
            save.Clicked += async (_, _) => await Save();
            name.Completed += async (_, _) => await Save();
            section.Children.Add(save);
        }

        var back = new Button { Text = "‹", FontSize = 26, WidthRequest = 52, BackgroundColor = Colors.Transparent,
            TextColor = Blue, Padding = 0 };
        back.Clicked += async (_, _) => await Navigation.PopModalAsync();
        var bar = new HorizontalStackLayout
        {
            HeightRequest = 56, Spacing = 8,
            Children = { back, new Label { Text = Title, FontSize = 21, VerticalOptions = LayoutOptions.Center } },
        };
        var layout = new Grid { RowDefinitions = { new(GridLength.Auto), new(GridLength.Star) } };
        layout.Add(bar, 0, 0);
        layout.Add(new ScrollView { Content = section }, 0, 1);
        Content = layout;
    }

    internal static void AddAttributes(VerticalStackLayout section, FaceDetails? attributes, bool mirrored = false)
    {
        if (attributes is null) return;

        var details = new FaceAttributesView();
        details.Update(attributes, mirrored);
        section.Children.Add(Card(new VerticalStackLayout
        {
            Spacing = 12,
            Children = { new Label { Text = "Face attributes", FontAttributes = FontAttributes.Bold }, details },
        }));
    }

    internal static View Scores(float liveness, float sharpness)
    {
        bool live = liveness >= QsvService.LivenessThreshold;
        return new HorizontalStackLayout
        {
            Spacing = 8, HorizontalOptions = LayoutOptions.Center,
            Children =
            {
                Pill($"{(live ? "Live" : "Spoof")} · {liveness:F2}", live ? Green : Red,
                    Color.FromArgb(live ? "#D3F5DC" : "#FFDAD6")),
                Pill($"Sharpness · {sharpness:F0}", Color.FromArgb("#344362"), Color.FromArgb("#DCE4FB")),
            },
        };
    }

    private static View Pill(string text, Color color, Color background) => new Border
    {
        BackgroundColor = background, StrokeThickness = 0, Padding = new Thickness(12, 6),
        StrokeShape = new RoundRectangle { CornerRadius = 24 },
        Content = new Label { Text = text, TextColor = color, FontSize = 13, FontAttributes = FontAttributes.Bold },
    };

    internal static View LabeledThumb(string caption, string? photo, double size = 140) => new VerticalStackLayout
    {
        Spacing = 6,
        Children = { Thumb(photo, size), new Label { Text = caption, HorizontalTextAlignment = TextAlignment.Center } },
    };

    private static View Thumb(string? photo, double size) => new Border
    {
        WidthRequest = size, HeightRequest = size, HorizontalOptions = LayoutOptions.Center,
        StrokeShape = new RoundRectangle { CornerRadius = 18 }, StrokeThickness = 0,
        BackgroundColor = Color.FromArgb("#DCE8FF"),
        Content = string.IsNullOrEmpty(photo)
            ? new Label { Text = "♙", FontSize = 36, TextColor = Blue, HorizontalTextAlignment = TextAlignment.Center,
                VerticalTextAlignment = TextAlignment.Center }
            : new Image { Source = MainPage.FromBase64(photo), Aspect = Aspect.AspectFill },
    };

    private static View Candidates(IReadOnlyList<Match> matches, int count)
    {
        var rows = new VerticalStackLayout { Spacing = 12 };
        rows.Children.Add(new Label { Text = $"Top matches · {count} {(count == 1 ? "person" : "people")} searched",
            FontAttributes = FontAttributes.Bold });
        foreach (var match in matches)
        {
            var row = new Grid
            {
                ColumnSpacing = 8,
                ColumnDefinitions = { new(new GridLength(3, GridUnitType.Star)),
                    new(new GridLength(4, GridUnitType.Star)), new(GridLength.Auto) },
            };
            row.Add(new Label { Text = match.Person.Name, LineBreakMode = LineBreakMode.TailTruncation }, 0);
            row.Add(new ProgressBar { Progress = Math.Clamp(match.Score, 0, 1), VerticalOptions = LayoutOptions.Center,
                ProgressColor = match.Score >= QsvService.MatchThreshold ? Green : Color.FromArgb("#8A9397") }, 1);
            row.Add(new Label { Text = $"{match.Score:F2}" }, 2);
            rows.Children.Add(row);
        }
        return Card(rows);
    }

    private static Border Card(View content)
    {
        var card = new Border
        {
            Padding = 16, Content = content, StrokeThickness = 0,
            StrokeShape = new RoundRectangle { CornerRadius = 14 },
        };
        card.SetAppThemeColor(BackgroundColorProperty, Color.FromArgb("#EEF0F9"), Color.FromArgb("#242731"));
        return card;
    }

    internal static Button FilledButton(string text) => new()
    {
        Text = text, HeightRequest = 52, CornerRadius = 26, BackgroundColor = Blue, TextColor = Colors.White,
    };
}
