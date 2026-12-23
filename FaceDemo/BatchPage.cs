using FaceDemo.Services;
using Microsoft.Maui.Controls.Shapes;

namespace FaceDemo;

/// <summary>The result of a photo with several faces: every face enrolled.</summary>
internal sealed class BatchPage : ContentPage
{

    private BatchPage(string heading, IEnumerable<View> rows)
    {
        Title = heading;
        this.SetAppThemeColor(BackgroundColorProperty, Color.FromArgb("#F9F9FF"), Color.FromArgb("#111318"));
        var stack = new VerticalStackLayout { Padding = 16, Spacing = 12 };
        stack.Add(new Label { Text = heading, FontSize = 18, FontAttributes = FontAttributes.Bold });
        foreach (var row in rows) stack.Add(row);
        var done = new Button { Text = "Done", BackgroundColor = Color.FromArgb("#1F5FC9"), TextColor = Colors.White };
        done.Clicked += async (_, _) => await Navigation.PopModalAsync();
        stack.Add(done);
        Content = new ScrollView { Content = stack };
    }

    public static BatchPage ForEnroll(IEnumerable<EnrollOutcome> outcomes)
    {
        var list = outcomes.ToList();
        return new BatchPage($"{list.Count} faces found and enrolled", list.Select(o => Row(o.Crop, o.Name,
            o.Added && o.Score is { } score
                ? $"Added to this person · score {score:F2} · {o.PhotoCount} photos"
                : "New person enrolled", null)));
    }

    private static View Row(string image, string title, string detail, Color? titleColor)
    {
        var grid = new Grid
        {
            ColumnSpacing = 12, ColumnDefinitions = { new(GridLength.Auto), new(GridLength.Star) },
        };
        grid.Add(new Image
        {
            Source = ImageSource.FromStream(() => new MemoryStream(Convert.FromBase64String(
                image[(image.IndexOf(',') + 1)..]))),
            WidthRequest = 64, HeightRequest = 64, Aspect = Aspect.AspectFill,
        }, 0);
        grid.Add(new VerticalStackLayout
        {
            VerticalOptions = LayoutOptions.Center, Spacing = 2,
            Children =
            {
                new Label { Text = title, FontSize = 16, FontAttributes = FontAttributes.Bold, TextColor = titleColor },
                new Label { Text = detail, FontSize = 13, TextColor = Color.FromArgb("#44474E") },
            },
        }, 1);
        return new Border
        {
            Padding = 12, StrokeThickness = 0, Content = grid,
            StrokeShape = new RoundRectangle { CornerRadius = 14 },
            BackgroundColor = Colors.White,
        };
    }
}
