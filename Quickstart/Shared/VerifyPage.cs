namespace QsvQuickstart;

internal sealed class VerifyPage : PhotoExercise
{
    private readonly PhotoSlot[] _slots;
    private readonly Label _verdict = new() { FontSize = 22, FontAttributes = FontAttributes.Bold };
    private readonly Label _detail = QuickstartUi.Code("");

    public VerifyPage(PhotoSdk sdk) : base(sdk)
    {
        Title = "1:1 Verification";
        _slots = new PhotoSlot[]
        {
            new("Photo 1", "Choose photo 1.", Pick),
            new("Photo 2", "Choose photo 2.", Pick),
        };
        Content = QuickstartUi.Body(new Label
        {
            Text = "Choose a photo for each side. The app detects the face, checks liveness, extracts a template, and compares the two templates.",
        }, _slots[0].Section, _slots[1].Section, QuickstartUi.Section("1:1 VERIFICATION", _verdict, _detail));
        UpdateVerdict();
    }

    protected override PhotoSlot[] Slots => _slots;

    protected override void UpdateVerdict()
    {
        var first = _slots[0].Analysis;
        var second = _slots[1].Analysis;
        if (first?.Template is not { } a || second?.Template is not { } b)
        {
            _verdict.Text = "Waiting for two faces";
            _verdict.TextColor = Colors.Gray;
            _detail.Text = "Both photos need exactly one face. Then FaceTemplate.Verify compares them.";
            return;
        }

        float score = PhotoSdk.Verify(a, b);
        bool same = score >= PhotoSdk.MatchThreshold;
        _verdict.Text = same ? "Same person" : "Different people";
        _verdict.TextColor = same ? QuickstartUi.Green : QuickstartUi.Red;
        _detail.Text = $"FaceTemplate.Verify(template1, template2) → {score:F2}\n" +
            $"{score:F2} {(same ? "≥" : "<")} threshold {PhotoSdk.MatchThreshold:F2} (set by the app)" +
            (first.IsLive && second.IsLive ? "" : "\nNote: at least one photo failed the liveness check.");
    }
}
