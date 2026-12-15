namespace QsvQuickstart;

internal sealed class IdentifyPage : PhotoExercise
{
    private sealed record Person(string Name, byte[] Template);
    private readonly List<Person> _people = new();
    private readonly PhotoSlot[] _slots;
    private readonly HorizontalStackLayout _thumbnails = new() { Spacing = 10 };
    private readonly Label _count = new() { Text = "0 people enrolled", FontAttributes = FontAttributes.Bold };
    private readonly Label _verdict = new() { FontSize = 22, FontAttributes = FontAttributes.Bold };
    private readonly Label _detail = QuickstartUi.Code("");

    public IdentifyPage(PhotoSdk sdk) : base(sdk)
    {
        Title = "1:N Identification";
        _slots = new PhotoSlot[]
        {
            new("1. Enroll faces", "Add a photo to enroll a face.", Pick),
            new("2. Identify a photo", "Choose a photo to identify.", Pick),
        };
        Content = QuickstartUi.Body(new Label
        {
            Text = "1:N is built on 1:1. FaceTemplate.Verify compares the new face against every enrolled template, and the highest score wins.",
        }, QuickstartUi.Section("Enrolled faces", _count,
            new ScrollView { Orientation = ScrollOrientation.Horizontal, Content = _thumbnails }),
            _slots[0].Section, _slots[1].Section, QuickstartUi.Section("1:N IDENTIFICATION", _verdict, _detail));
        UpdateVerdict();
    }

    protected override PhotoSlot[] Slots => _slots;

    protected override void OnAnalyzed(PhotoSlot slot, Analysis result)
    {
        if (slot != _slots[0] || result.Template is not { } template) return;

        var person = new Person($"Person {_people.Count + 1}", template);
        _people.Add(person);
        _count.Text = _people.Count == 1 ? "1 person enrolled" : $"{_people.Count} people enrolled";
        var thumbnail = new VerticalStackLayout { Spacing = 4 };
        if (result.Crop is { } crop)
            thumbnail.Children.Add(new Image { Source = QuickstartUi.Image(crop), WidthRequest = 64, HeightRequest = 64 });
        thumbnail.Children.Add(new Label { Text = person.Name, FontSize = 12, HorizontalTextAlignment = TextAlignment.Center });
        _thumbnails.Children.Add(thumbnail);
        slot.Show(result, result.Log + $"\n→ enrolled as {person.Name}");
    }

    protected override void UpdateVerdict()
    {
        var probe = _slots[1].Analysis;
        _verdict.TextColor = Colors.Gray;
        _detail.Text = "";
        if (probe is null)
        {
            _verdict.Text = "Waiting for a photo";
            return;
        }
        if (probe.Template is not { } template)
        {
            _verdict.Text = "No single face to identify";
            return;
        }
        if (_people.Count == 0)
        {
            _verdict.Text = "No one enrolled yet";
            _detail.Text = "Enroll at least one face in step 1.";
            return;
        }

        var matches = _people.Select(person => (person.Name, Score: PhotoSdk.Verify(template, person.Template)))
            .OrderByDescending(match => match.Score).Take(3).ToArray();
        var best = matches[0];
        bool known = best.Score >= PhotoSdk.MatchThreshold;
        _verdict.Text = known ? best.Name : "Unknown person";
        _verdict.TextColor = known ? QuickstartUi.Green : QuickstartUi.Red;
        _detail.Text = string.Join("\n", matches.Select(match => $"Verify(probe, {match.Name}) → {match.Score:F2}")) +
            $"\n{best.Score:F2} {(known ? "≥" : "<")} threshold {PhotoSdk.MatchThreshold:F2} (set by the app)" +
            (probe.IsLive ? "" : "\nNote: the probe failed the liveness check.");
    }
}
