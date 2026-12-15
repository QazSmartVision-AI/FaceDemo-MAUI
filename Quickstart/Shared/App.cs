namespace QsvQuickstart;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp() => MauiApp.CreateBuilder().UseMauiApp<App>().Build();
}

public sealed class App : Application
{
    protected override Window CreateWindow(IActivationState? activationState) =>
        new(new NavigationPage(new HomePage(new PhotoSdk())));
}

internal sealed class HomePage : ContentPage
{
    private readonly PhotoSdk _sdk;
    private readonly Label _status = new() { Text = "Checking…", FontAttributes = FontAttributes.Bold };
    private readonly Label _details = QuickstartUi.Code(AppInfo.PackageName);

    public HomePage(PhotoSdk sdk)
    {
        _sdk = sdk;
        Title = PhotoSdk.Title;
        var verify = QuickstartUi.Button("1:1 Verification");
        verify.Clicked += async (_, _) => await Navigation.PushAsync(new VerifyPage(_sdk));
        var identify = QuickstartUi.Button("1:N Identification");
        identify.Clicked += async (_, _) => await Navigation.PushAsync(new IdentifyPage(_sdk));
        Content = QuickstartUi.Body(
            new Label { Text = "Shows the Face SDK calls step by step. Each screen lists the calls it makes and the values the SDK returns." },
            QuickstartUi.Section("Face SDK calls", QuickstartUi.Code(
                "qsv = QsvFace.Create(context, license)\n" +
                "faces = qsv.Detect(photo)\n" +
                "liveness = qsv.CheckLiveness(photo, face)\n" +
                "template = qsv.ExtractTemplate(photo, face)\n" +
                PhotoSdk.AttributeCall +
                "score = FaceTemplate.Verify(t1, t2)")),
            QuickstartUi.Section("LICENSE", _status, _details),
            QuickstartUi.Section("Compare two photos", verify),
            QuickstartUi.Section("Enroll and search a group of photos", identify));
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        try
        {
            await Task.Run(_sdk.Activate);
            _status.Text = "Activated";
            _status.TextColor = QuickstartUi.Green;
            _details.Text = AppInfo.PackageName;
        }
        catch (Exception error)
        {
            _status.Text = "Not activated";
            _status.TextColor = QuickstartUi.Red;
            _details.Text = $"{AppInfo.PackageName}\n{error.Message}";
        }
    }
}
