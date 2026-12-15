using FaceDemo.Services;

namespace FaceDemo;

internal sealed class FaceAttributesView : VerticalStackLayout
{
    private readonly bool _onCamera;
    private readonly Label[] _values = new Label[6];
    private readonly Label _pose;
    private readonly Label _angles;

    public FaceAttributesView(bool onCamera = false)
    {
        _onCamera = onCamera;
        IsVisible = false;
        Spacing = 10;
        _pose = ValueLabel();
        _angles = AttributeLabel("");
        var grid = new Grid
        {
            ColumnSpacing = 8, RowSpacing = 10,
            ColumnDefinitions = { new(GridLength.Star), new(GridLength.Star), new(GridLength.Star) },
            RowDefinitions = { new(GridLength.Auto), new(GridLength.Auto) },
        };
        string[] captions = { "Est. age", "Gender", "Expression", "Mask", "Eyewear", "Eyes" };
        for (int index = 0; index < captions.Length; index++)
        {
            _values[index] = ValueLabel();
            grid.Add(new VerticalStackLayout { Children = { AttributeLabel(captions[index]), _values[index] } },
                index % 3, index / 3);
        }

        var poseRow = new Grid
        {
            ColumnSpacing = 8, ColumnDefinitions = { new(GridLength.Star), new(GridLength.Auto) },
        };
        poseRow.Add(_pose, 0);
        poseRow.Add(_angles, 1);
        Children.Add(grid);
        Children.Add(new VerticalStackLayout { Children = { AttributeLabel("Head pose"), poseRow } });
    }

    public void Update(FaceDetails? attributes, bool mirrored)
    {
        IsVisible = attributes is not null;
        if (attributes is null) return;

        bool leftOpen = mirrored ? attributes.RightEyeOpen : attributes.LeftEyeOpen;
        bool rightOpen = mirrored ? attributes.LeftEyeOpen : attributes.RightEyeOpen;
        _values[0].Text = $"{attributes.Age:F0}";
        _values[1].Text = attributes.Gender;
        _values[2].Text = attributes.Expression;
        _values[3].Text = attributes.Mask ? "Worn" : "None";
        _values[4].Text = attributes.Glasses ? "Glasses" : "None";
        _values[5].Text = leftOpen == rightOpen ? (leftOpen ? "Open" : "Closed")
            : leftOpen ? "Right closed" : "Left closed";

        float yaw = mirrored ? -attributes.Yaw : attributes.Yaw;
        float roll = mirrored ? -attributes.Roll : attributes.Roll;
        float pitch = attributes.Pitch;
        var parts = new List<string>(3);
        if (Math.Abs(yaw) >= 15) parts.Add(yaw > 0 ? "turned right" : "turned left");
        if (Math.Abs(pitch) >= 15) parts.Add(pitch > 0 ? "looking up" : "looking down");
        if (Math.Abs(roll) >= 15) parts.Add("head tilted");
        string pose = string.Join(", ", parts);
        _pose.Text = pose.Length == 0 ? "Facing the camera" : char.ToUpperInvariant(pose[0]) + pose[1..];
        _angles.Text = $"Y {Angle(yaw)}  P {Angle(pitch)}  R {Angle(roll)}";
    }

    private static string Angle(float degrees) => $"{MathF.Round(degrees):+0;−0;+0}°";

    private Label ValueLabel()
    {
        var label = new Label { FontSize = 15, FontAttributes = FontAttributes.Bold };
        if (_onCamera) label.TextColor = Colors.White;
        return label;
    }

    private Label AttributeLabel(string text)
    {
        var label = new Label { Text = text, FontSize = 12 };
        if (_onCamera)
            label.TextColor = Color.FromArgb("#C7FFFFFF");
        else
            label.SetAppThemeColor(Label.TextColorProperty, Color.FromArgb("#44474E"), Color.FromArgb("#C5C6D0"));
        return label;
    }
}
