using QsvDemo;
using FaceDemo.Services;

namespace FaceDemo;

public partial class MainPage : ContentPage
{
    private readonly QsvService _qsv;
    private static readonly string[] FirstNames =
    {
        "Aruzhan", "Alikhan", "Aigerim", "Dana", "Timur", "Madina", "Yerlan", "Asel",
        "Alex", "Maria", "David", "Emma", "Lucas", "Sofia", "Leo", "Mia",
    };

    public MainPage(QsvService qsv)
    {
        InitializeComponent();
        _qsv = qsv;
        ApplyLayout();
    }

    /// <summary>Sizes the home page for shorter (under 720dp) or taller phones, as the Android demo does.</summary>
    private void ApplyLayout()
    {
        var display = DeviceDisplay.MainDisplayInfo;
        bool tall = display.Height / display.Density >= 720;
        Header.Padding = tall ? new Thickness(24, 14, 24, 18) : new Thickness(24, 12, 24, 16);
        TitleLabel.FontSize = tall ? 36 : 28;
        TaglineLabel.FontSize = tall ? 16 : 14;
        CardList.Padding = tall ? new Thickness(20) : new Thickness(16);
        CardList.Spacing = tall ? 10 : 8;
        foreach (var card in new[] { EnrollButton, IdentifyButton, EnrolledButton, QuickstartButton, LicenseCard })
        {
            card.ApplySize(tall);
        }
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        UpdateCount();
        try
        {
            await Task.Run(() => _qsv.Init());
            LicenseCard.Caption = "Activated ✓";
            LicenseCard.CaptionColor = Color.FromArgb("#1B7F3B");
            EnrollButton.IsEnabled = true;
            IdentifyButton.IsEnabled = true;
        }
        catch (Exception e)
        {
            LicenseCard.Caption = "Not activated";
            LicenseCard.CaptionColor = Color.FromArgb("#BA1A1A");
            ShowMessage(e.Message);
        }
    }

    private async void OnEnroll(object? sender, EventArgs e)
    {
        var source = await ChooseSource("Enroll face", CameraPhoto);
        if (source != CameraPhoto && source != Gallery) return;
        var analysis = await PickAndAnalyze(capture: source == CameraPhoto, onMultiple: ShowEnrollBatch);
        if (analysis is null) return;

        var best = _qsv.Search(analysis.Template);
        string suggested = best is { Score: >= QsvService.MatchThreshold }
            ? best.Person.Name
            : RandomName();
        await Navigation.PushModalAsync(new PhotoPage(_qsv, analysis, suggested));
    }

    private async void OnIdentify(object? sender, EventArgs e)
    {
        var source = await ChooseSource("Identify face", "Live camera", CameraPhoto);
        if (source == "Live camera")
        {
            await OpenLive();
            return;
        }
        if (source != CameraPhoto && source != Gallery) return;
        var analysis = await PickAndAnalyze(capture: source == CameraPhoto);
        if (analysis is null) return;

        await Navigation.PushModalAsync(new PhotoPage(_qsv, analysis));
    }

    private async Task OpenLive()
    {
        var status = await Permissions.RequestAsync<Permissions.Camera>();
        if (status != PermissionStatus.Granted) { ShowMessage("Camera permission is needed for live identify."); return; }
        await Navigation.PushModalAsync(new LivePage(_qsv));
    }

    private async void OnEnrolled(object? sender, EventArgs e)
    {
        await Navigation.PushModalAsync(new EnrolledPage(_qsv));
    }

    private async void OnQuickstart(object? sender, EventArgs e)
    {
        await Navigation.PushModalAsync(new QuickstartPage(isPro: false));
    }

    private async void OnLicense(object? sender, EventArgs e)
    {
        await this.ShowAlert("Face SDK license", $"{LicenseCard.Caption}\nApp ID {AppInfo.PackageName}", "OK");
    }

    private const string CameraPhoto = "Take a photo";
    private const string Gallery = "Choose from gallery";

    private TaskCompletionSource<string?>? _sourceChoice;

    private Task<string?> ChooseSource(string title, string camera, string? photo = null)
    {
        _sourceChoice = new(TaskCreationOptions.RunContinuationsAsynchronously);
        SourceTitle.Text = title;
        SourceCamera.Text = camera;
        SourcePhoto.Text = photo ?? "";
        SourcePhoto.IsVisible = photo is not null;
        SourceOverlay.IsVisible = true;
        return _sourceChoice.Task;
    }

    private void OnCameraSource(object? sender, EventArgs e) => FinishSource(SourceCamera.Text);
    private void OnPhotoSource(object? sender, EventArgs e) => FinishSource(CameraPhoto);
    private void OnGallerySource(object? sender, EventArgs e) => FinishSource(Gallery);
    private void OnCancelSource(object? sender, EventArgs e) => FinishSource(null);

    protected override bool OnBackButtonPressed()
    {
        if (_sourceChoice is null) return base.OnBackButtonPressed();
        FinishSource(null);
        return true;
    }

    private void FinishSource(string? source)
    {
        SourceOverlay.IsVisible = false;
        _sourceChoice?.TrySetResult(source);
        _sourceChoice = null;
    }

    /// <summary>A photo with several faces: enroll every face, then show the results.</summary>
    private async Task ShowEnrollBatch(string path)
    {
        var outcomes = await Task.Run(() => Batch.Enroll(_qsv, path));
        await Navigation.PushModalAsync(BatchPage.ForEnroll(outcomes));
    }

    private async Task<PhotoAnalysis?> PickAndAnalyze(bool capture, Func<string, Task>? onMultiple = null)
    {
        MessageLabel.IsVisible = false;
        SetBusy(true);
        string? path = null;
        try
        {
            if (capture && !MediaPicker.Default.IsCaptureSupported)
            {
                ShowMessage("Photo capture is unavailable on this device.");
                return null;
            }

            var file = capture
                ? await MediaPicker.Default.CapturePhotoAsync()
                : await MauiUi.PickPhoto();
            if (file is null) return null;

            // Android pickers can return content URIs. Use the stream and stage it for EXIF decoding.
            path = Path.Combine(FileSystem.CacheDirectory, Path.GetRandomFileName());
            await using (var input = await file.OpenReadAsync())
            await using (var output = File.Create(path))
            {
                await input.CopyToAsync(output);
            }
            var analysis = await Task.Run(() => _qsv.Analyze(path));
            if (analysis is null) { ShowMessage("No face found in that photo."); return null; }
            if (analysis.FaceCount > 1)
            {
                if (onMultiple is null) { ShowMessage($"{analysis.FaceCount} faces found. Use a photo with one face."); return null; }
                await onMultiple(path);
                return null;
            }
            return analysis;
        }
        catch (Exception ex) { ShowMessage(ex.Message); return null; }
        finally
        {
            SetBusy(false);
            if (path is not null)
            {
                try { File.Delete(path); }
                catch (IOException ex) { System.Diagnostics.Debug.WriteLine(ex); }
            }
        }
    }

    private void ShowMessage(string m) { MessageLabel.Text = m; MessageLabel.IsVisible = true; }
    private void SetBusy(bool busy)
    {
        Busy.IsVisible = busy;
        Busy.IsRunning = busy;
        EnrollButton.IsEnabled = !busy && _qsv.Activated;
        IdentifyButton.IsEnabled = !busy && _qsv.Activated;
        EnrolledButton.IsEnabled = !busy;
    }
    private void UpdateCount() => EnrolledButton.Caption = _qsv.EnrolledCount == 1 ? "1 person" : $"{_qsv.EnrolledCount} people";
    private static string RandomName() => $"{FirstNames[Random.Shared.Next(FirstNames.Length)]} {Random.Shared.Next(10, 99)}";

    internal static ImageSource FromBase64(string dataUri)
    {
        var b64 = dataUri.StartsWith("data:") ? dataUri[(dataUri.IndexOf(',') + 1)..] : dataUri;
        var bytes = Convert.FromBase64String(b64);
        return ImageSource.FromStream(() => new MemoryStream(bytes));
    }
}
