namespace FaceDemo;

/// <summary>
/// Quickstart: how to add the Face SDK, a first detection, liveness and comparison, the options and
/// the usual problems. The same steps as the other Face SDK demos, with the .NET MAUI calls.
/// </summary>
internal sealed class QuickstartPage : ContentPage
{
    private static readonly Color Accent = Color.FromArgb("#1F5FC9");
    private static readonly string MonospaceFont = DeviceInfo.Platform == DevicePlatform.iOS ? "Menlo" : "monospace";

    public QuickstartPage(bool isPro)
    {
        this.SetAppThemeColor(BackgroundColorProperty, Color.FromArgb("#F9F9FF"), Color.FromArgb("#111318"));

        var back = new Button
        {
            Text = "‹", FontSize = 26, WidthRequest = 52, Padding = 0,
            BackgroundColor = Colors.Transparent, TextColor = Accent,
        };
        back.Clicked += async (_, _) => await Navigation.PopModalAsync();
        var bar = new Grid
        {
            HeightRequest = 56, ColumnSpacing = 8,
            ColumnDefinitions = { new(GridLength.Auto), new(GridLength.Star) },
        };
        bar.Add(back, 0);
        bar.Add(new Label { Text = "Quickstart", FontSize = 21, VerticalOptions = LayoutOptions.Center }, 1);

        var body = new VerticalStackLayout { Padding = new Thickness(20, 16, 20, 32), Spacing = 16 };
        body.Add(Para("Detect, check and compare faces on the device, in a photo or a camera frame.", secondary: true));

        int n = 0;
        body.Add(Step(++n, "Add the SDK",
            Para(isPro
                ? "This app references the Qsvface.Binding.Pro project. The binding includes the Android AAR and the iOS XCFramework, and the models are inside them."
                : "This app references the Qsvface.Binding project. The binding includes the Android AAR and the iOS XCFramework, and the models are inside them."),
            Para("The SDK checks the license when the engine is created, for this app's application ID or bundle identifier.")));

        body.Add(Step(++n, "Create the engine",
            Para("Create one engine, reuse it, and share it between pages."),
            Code("""
                var engine = QsvFace.Create(context, license);   // checks the license, loads the models
                var bitmap = await LoadPhotoAsync(path);         // a photo, scaled down for analysis
                """)));

        body.Add(Step(++n, "Detect and check a face",
            Para("Detect returns the faces, largest first. An empty list means no face was found."),
            Code("""
                var faces = engine.Detect(bitmap);
                if (faces.Count == 0) return;
                var face = faces[0];

                var liveness = engine.CheckLiveness(bitmap, face).Score;
                var live = liveness >= 0.5f;          // a live face scores high
                var sharpness = face.Sharpness;       // 0..100, higher is sharper
                """)));

        body.Add(Step(++n, "Extract a template and compare",
            Para("A template is the face's features. Compare two templates for a 1:1 verification."),
            Code("""
                var template = engine.ExtractTemplate(bitmap, face);
                var score = FaceTemplate.Verify(enrolled, template);   // same person when score >= 0.80
                """)));

        body.Add(Step(++n, "Live camera",
            Para("The live page in Face Demo uses the SDK's live camera view. It runs the SDK on each preview frame and reports the faces, so the page can draw the face boxes. The camera permission is requested before the camera opens.")));

        body.Add(Step(++n, "Store a template",
            Para("Save a template as bytes and read it back later. Templates never leave the device."),
            Code("""
                var saved = template.ToByteArray();
                var restored = FaceTemplate.FromByteArray(saved);
                """)));

        if (isPro)
        {
            body.Add(Step(++n, "Face attributes (Face SDK Pro)",
                Para("Head pose, estimated age, gender, mask, glasses, eye state and expression come from the same detected face."),
                Code("""
                    var attributes = engine.AnalyzeAttributes(bitmap, face);
                    var yaw = attributes.Yaw;                 // head pose, degrees
                    var age = Math.Round(attributes.AgeYears);
                    """)));
        }
        else
        {
            body.Add(Step(++n, "Face attributes (Face SDK Pro)",
                Para("Face attributes need Face SDK Pro. The Basic edition does not have them, so this step is not available in Face Demo.")));
        }

        body.Add(Step(++n, "Thresholds",
            Bullets(
                "Liveness (0.5): a live face scores at least this. Lower it only with care.",
                "Match (0.80): two templates of the same person score at least this.",
                "Sharpness (0..100): higher is sharper. Blurred photos match less reliably.")));

        body.Add(Step(++n, "Troubleshooting",
            Bullets(
                "License error: the license is missing, is for another application ID or bundle identifier, or has expired. The message says which.",
                "Missing models or native library: check that the binding is referenced and that the app was rebuilt after adding it.",
                "No face found: use a photo where the face is larger and well lit.",
                "Low liveness: the face may be a photo or a screen, or the light is poor.",
                "The emulator's camera is a virtual scene; use a device for real faces.")));

        var layout = new Grid { RowDefinitions = { new(GridLength.Auto), new(GridLength.Star) } };
        layout.Add(bar, 0, 0);
        layout.Add(new ScrollView { Content = body }, 0, 1);
        Content = layout;
    }

    private static Label Para(string text, bool secondary = false) => new()
    {
        Text = text, FontSize = 15, LineBreakMode = LineBreakMode.WordWrap,
        TextColor = Color.FromArgb(secondary ? "#44474E" : "#191C20"),
        Margin = new Thickness(0, 4),
    };

    private static Border Code(string text)
    {
        var border = new Border
        {
            Padding = 12, StrokeThickness = 1, Stroke = Color.FromArgb("#E0E2EC"), Margin = new Thickness(0, 8, 0, 0),
            StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 10 },
            Content = new Label
            {
                Text = text.TrimEnd(), FontSize = 13, FontFamily = MonospaceFont, TextColor = Color.FromArgb("#191C20"),
                LineBreakMode = LineBreakMode.WordWrap,
            },
        };
        border.SetAppThemeColor(BackgroundColorProperty, Color.FromArgb("#F6F8FE"), Color.FromArgb("#1B1E26"));
        return border;
    }

    private static VerticalStackLayout Bullets(params string[] items)
    {
        var list = new VerticalStackLayout { Spacing = 4 };
        foreach (var item in items)
        {
            list.Add(new Label { Text = "•  " + item, FontSize = 14, LineBreakMode = LineBreakMode.WordWrap });
        }
        return list;
    }

    private static Border Step(int number, string title, params View[] parts)
    {
        var badge = new Border
        {
            WidthRequest = 28, HeightRequest = 28, StrokeThickness = 0, Padding = 0, BackgroundColor = Accent,
            StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 14 },
            Content = new Label
            {
                Text = number.ToString(), TextColor = Colors.White, FontSize = 14, FontAttributes = FontAttributes.Bold,
                HorizontalTextAlignment = TextAlignment.Center, VerticalTextAlignment = TextAlignment.Center,
            },
        };
        var stack = new VerticalStackLayout { Spacing = 6 };
        stack.Add(new HorizontalStackLayout
        {
            Spacing = 10,
            Children =
            {
                badge,
                new Label { Text = title, FontSize = 17, FontAttributes = FontAttributes.Bold, VerticalOptions = LayoutOptions.Center },
            },
        });
        foreach (var part in parts) stack.Add(part);

        var card = new Border
        {
            Padding = 16, StrokeThickness = 0, Content = stack,
            StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 16 },
        };
        card.SetAppThemeColor(BackgroundColorProperty, Color.FromArgb("#FFFFFF"), Color.FromArgb("#1B1E26"));
        return card;
    }
}
