using QsvDemo;
using FaceDemo.Services;

namespace FaceDemo;

internal sealed class EnrolledPage : ContentPage
{
    private readonly QsvService _qsv;
    private readonly VerticalStackLayout _people = new() { Spacing = 12 };
    private readonly Button _deleteAll = new() { Text = "Delete all" };

    public EnrolledPage(QsvService qsv)
    {
        _qsv = qsv;

        this.SetAppThemeColor(BackgroundColorProperty, Color.FromArgb("#F9F9FF"), Color.FromArgb("#111318"));
        var accent = Color.FromArgb("#1F5FC9");
        var back = new Button
        {
            Text = "‹", FontSize = 26, WidthRequest = 52, Padding = 0,
            BackgroundColor = Colors.Transparent, TextColor = accent,
        };
        back.Clicked += async (_, _) => await Navigation.PopModalAsync();
        _deleteAll.BackgroundColor = Colors.Transparent;
        _deleteAll.TextColor = accent;
        _deleteAll.Clicked += async (_, _) => await Delete();
        var bar = new Grid
        {
            HeightRequest = 56, ColumnSpacing = 8,
            ColumnDefinitions = { new(GridLength.Auto), new(GridLength.Star), new(GridLength.Auto) },
        };
        bar.Add(back, 0);
        bar.Add(new Label { Text = "Enrolled faces", FontSize = 21, VerticalOptions = LayoutOptions.Center }, 1);
        bar.Add(_deleteAll, 2);

        var layout = new Grid { RowDefinitions = { new(GridLength.Auto), new(GridLength.Star) } };
        layout.Add(bar, 0, 0);
        _people.Padding = new Thickness(16, 8);
        layout.Add(new ScrollView { Content = _people }, 0, 1);
        Content = layout;
        Refresh();
    }

    private void Refresh()
    {
        _people.Children.Clear();
        _deleteAll.IsVisible = _qsv.EnrolledCount > 0;
        if (_qsv.EnrolledCount == 0)
        {
            _people.Children.Add(new VerticalStackLayout
            {
                Margin = new Thickness(0, 52, 0, 0), Spacing = 6,
                Children =
                {
                    new Label { Text = "♙", FontSize = 48, HorizontalTextAlignment = TextAlignment.Center },
                    new Label { Text = "No faces enrolled", FontSize = 16, FontAttributes = FontAttributes.Bold,
                        HorizontalTextAlignment = TextAlignment.Center },
                    new Label { Text = "Use Enroll face on the home screen to add people.",
                        HorizontalTextAlignment = TextAlignment.Center },
                },
            });
            return;
        }

        foreach (var person in _qsv.All())
        {
            var row = new Grid
            {
                ColumnSpacing = 12,
                ColumnDefinitions = { new(56), new(GridLength.Star), new(GridLength.Auto) },
            };
            if (!string.IsNullOrEmpty(person.Photo))
            {
                row.Add(new Border
                {
                    HeightRequest = 56, StrokeThickness = 0,
                    StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 12 },
                    Content = new Image { Source = MainPage.FromBase64(person.Photo), Aspect = Aspect.AspectFill },
                }, 0);
            }
            int count = person.Templates.Count;
            row.Add(new VerticalStackLayout
            {
                Spacing = 2, VerticalOptions = LayoutOptions.Center,
                Children =
                {
                    new Label { Text = person.Name, FontSize = 16 },
                    new Label { Text = count == 1 ? "1 photo" : $"{count} photos", FontSize = 14 },
                },
            }, 1);
            var remove = new Button
            {
                Text = "Delete", BackgroundColor = Colors.Transparent, TextColor = Color.FromArgb("#BA1A1A"),
                VerticalOptions = LayoutOptions.Center,
            };
            remove.Clicked += async (_, _) => await Delete(person);
            row.Add(remove, 2);
            _people.Children.Add(row);
        }
    }

    private async Task Delete(Person? person = null)
    {
        string title = person is null ? "Delete all enrolled faces?" : $"Delete {person.Name}?";
        if (!await this.Confirm(title, "Face data will be removed from this device.", "Delete", "Cancel"))
            return;

        if (person is null)
            _qsv.Clear();
        else
            _qsv.Remove(person);
        Refresh();
    }
}
