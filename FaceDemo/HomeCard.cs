namespace FaceDemo;

public sealed class HomeCard : ContentView
{
    private readonly Label _heading = new() { FontSize = 16, FontAttributes = FontAttributes.Bold };
    private readonly Label _caption = new() { FontSize = 14 };
    private readonly Label _icon = new()
    {
        FontSize = 25, TextColor = Color.FromArgb("#1F5FC9"),
        HorizontalTextAlignment = TextAlignment.Center, VerticalTextAlignment = TextAlignment.Center,
    };
    private readonly Border _iconTile;
    private readonly Border _card;
    private readonly Grid _row;

    public string Heading { get => _heading.Text; set => _heading.Text = value; }
    public string Caption { get => _caption.Text; set => _caption.Text = value; }
    public string Icon { get => _icon.Text; set => _icon.Text = value; }
    public Color CaptionColor { get => _caption.TextColor; set => _caption.TextColor = value; }

    public event EventHandler? Clicked;

    public HomeCard()
    {
        _caption.SetAppThemeColor(Label.TextColorProperty, Color.FromArgb("#44474E"), Color.FromArgb("#C5C6D0"));
        _iconTile = new Border
        {
            WidthRequest = 48, HeightRequest = 48, StrokeThickness = 0,
            StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 14 },
            BackgroundColor = Color.FromArgb("#DCE8FF"), Content = _icon,
        };
        _row = new Grid
        {
            ColumnSpacing = 14,
            ColumnDefinitions = { new(GridLength.Auto), new(GridLength.Star), new(GridLength.Auto) },
        };
        _row.Add(_iconTile, 0);
        _row.Add(new VerticalStackLayout
        {
            VerticalOptions = LayoutOptions.Center, Spacing = 2, Children = { _heading, _caption },
        }, 1);
        _row.Add(new Label { Text = "›", FontSize = 24, VerticalOptions = LayoutOptions.Center }, 2);
        _card = new Border
        {
            Padding = 14, StrokeThickness = 0, Content = _row,
            StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 14 },
        };
        _card.SetAppThemeColor(BackgroundColorProperty, Color.FromArgb("#EEF0F9"), Color.FromArgb("#242731"));
        var tap = new TapGestureRecognizer();
        tap.Tapped += (_, _) => { if (IsEnabled) Clicked?.Invoke(this, EventArgs.Empty); };
        _card.GestureRecognizers.Add(tap);
        Content = _card;
    }

    /// <summary>Sizes the card for shorter (under 720dp) or taller phones, as the Android demo does.</summary>
    public void ApplySize(bool tall)
    {
        _card.Padding = new Thickness(tall ? 16 : 14);
        _iconTile.WidthRequest = tall ? 52 : 48;
        _iconTile.HeightRequest = tall ? 52 : 48;
        _row.ColumnSpacing = tall ? 16 : 14;
    }
}
