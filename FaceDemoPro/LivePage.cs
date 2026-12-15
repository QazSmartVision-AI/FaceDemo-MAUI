using FaceDemo.Controls;
using FaceDemo.Services;

namespace FaceDemo;

/// <summary>Real-time 1:N identification from the live camera, with Stop-on-match and Real-time modes.</summary>
public sealed class LivePage : ContentPage
{
    private readonly QsvService _qsv;
    private readonly QsvCameraView _camera;
    private readonly GraphicsView _overlay;
    private readonly BoxDrawable _boxes = new();
    private readonly Label _hint;
    private readonly Button _realtimeBtn;
    private readonly Button _stopBtn;
    private readonly LiveResultPanel _rtPanel;

    private bool _stopOnMatch = true;
    private volatile bool _holding;
    private bool _visible;
    private volatile bool _busy;

    public LivePage(QsvService qsv)
    {
        _qsv = qsv;
        Title = "Live identify";
        BackgroundColor = Colors.Black;

        _camera = new QsvCameraView { LensFacing = "front" };
        _camera.FramesAnalyzed += OnFrames;

        _overlay = new GraphicsView { Drawable = _boxes, InputTransparent = true };

        _hint = new Label { Text = "Look at the camera", TextColor = Colors.White, FontSize = 15,
            HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Start, Margin = new Thickness(0, 70, 0, 0),
            Padding = new Thickness(16, 8), BackgroundColor = Color.FromArgb("#8C000000") };

        _realtimeBtn = ModeButton("Real-time", false);
        _stopBtn = ModeButton("Stop on match", true);
        var closeBtn = new Button { Text = "✕", TextColor = Colors.White, BackgroundColor = Color.FromArgb("#6B000000"),
            WidthRequest = 44, HeightRequest = 44, CornerRadius = 22, Padding = 0 };
        closeBtn.Clicked += async (_, _) => await Navigation.PopModalAsync();
        var flipBtn = new Button { Text = "⟲", TextColor = Colors.White, BackgroundColor = Color.FromArgb("#6B000000"),
            WidthRequest = 44, HeightRequest = 44, CornerRadius = 22, Padding = 0 };
        flipBtn.Clicked += (_, _) => { _camera.LensFacing = _camera.LensFacing == "front" ? "back" : "front"; ScanAgain(); };

        var modeBar = new HorizontalStackLayout { Spacing = 4, HorizontalOptions = LayoutOptions.Center,
            BackgroundColor = Color.FromArgb("#73000000"), Padding = 3, Children = { _realtimeBtn, _stopBtn } };
        var topBar = new Grid { Margin = new Thickness(12, 12, 12, 0), VerticalOptions = LayoutOptions.Start,
            ColumnDefinitions = { new(GridLength.Auto), new(GridLength.Star), new(GridLength.Auto) } };
        topBar.Add(closeBtn, 0, 0); topBar.Add(modeBar, 1, 0); topBar.Add(flipBtn, 2, 0);

        _rtPanel = new LiveResultPanel();

        Content = new Grid { Children = { _camera, _overlay, topBar, _hint, _rtPanel } };
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        _visible = true;
    }

    protected override void OnDisappearing()
    {
        _visible = false;
        base.OnDisappearing();
    }

    private Button ModeButton(string text, bool active)
    {
        var b = new Button { Text = text, FontSize = 13, Padding = new Thickness(14, 8), CornerRadius = 100,
            BackgroundColor = active ? Colors.White : Colors.Transparent,
            TextColor = active ? Color.FromArgb("#0A2A5C") : Colors.White };
        b.Clicked += (_, _) => SetMode(text == "Stop on match");
        return b;
    }

    private void SetMode(bool stop)
    {
        _stopOnMatch = stop;
        _stopBtn.BackgroundColor = stop ? Colors.White : Colors.Transparent;
        _stopBtn.TextColor = stop ? Color.FromArgb("#0A2A5C") : Colors.White;
        _realtimeBtn.BackgroundColor = stop ? Colors.Transparent : Colors.White;
        _realtimeBtn.TextColor = stop ? Colors.White : Color.FromArgb("#0A2A5C");
        ScanAgain();
    }

    private void OnFrames(object? sender, LiveFrame frame)
    {
        if (_holding || _busy) return;
        _busy = true;

        // Classify faces + do matching off the UI thread, then update UI.
        var one = frame.Faces.Count == 1 ? frame.Faces[0] : null;
        Match? match = null;
        bool live = false;
        if (one is { Template: not null, Liveness: not null })
        {
            live = one.Liveness.Value >= QsvService.LivenessThreshold;
            match = _qsv.Search(one.Template);
        }

        var painted = new List<PaintedBox>();
        foreach (var f in frame.Faces)
        {
            Color color = Color.FromArgb("#A9D0F5");
            if (one != null && f == one && one.Liveness is float lv)
            {
                if (lv < QsvService.LivenessThreshold) color = Color.FromArgb("#FFB4AB");
                else if (match is { Score: >= QsvService.MatchThreshold }) color = Color.FromArgb("#6DD58C");
                else color = Color.FromArgb("#A9D0F5");
            }
            painted.Add(new PaintedBox(f.Left, f.Top, f.Right, f.Bottom, color));
        }

        bool matched = _stopOnMatch && one != null && live && match is { Score: >= QsvService.MatchThreshold };

        MainThread.BeginInvokeOnMainThread(async () =>
        {
#if ANDROID
            Android.Util.Log.Info("QSVLIVE", $"UI matched={matched} painted={painted.Count} holding={_holding} visible={_visible} one={(one!=null)} live={live} match={(match!=null)}");
#endif
            if (_holding || !_visible) { _busy = false; return; }
            if (matched && one != null && match != null)
            {
                _holding = true;
                _hint.IsVisible = false;
                _rtPanel.IsVisible = false;
                _boxes.Boxes = new();
                _overlay.Invalidate();
                _busy = false;
                await Navigation.PushModalAsync(new LiveMatchPage(one, match, frame.Mirrored, CloseMatch));
                return;
            }
            else
            {
                _boxes.SetBoxes(painted, frame.FrameWidth, frame.FrameHeight, frame.Mirrored);
                _overlay.Invalidate();
                _hint.IsVisible = frame.Faces.Count != 1;
                _hint.Text = frame.Faces.Count == 0 ? "Look at the camera" : "Only one face at a time, please";
                if (!_stopOnMatch && one is { Liveness: not null })
                    _rtPanel.Update(one, live, match, _qsv.EnrolledCount, frame.Mirrored);
                else _rtPanel.IsVisible = false;
            }
            _busy = false;
        });
    }

    private void ScanAgain()
    {
        _holding = false;
        _rtPanel.IsVisible = false;
        _boxes.Boxes = new();
        _overlay.Invalidate();
        _hint.IsVisible = true;
        _hint.Text = "Look at the camera";
    }

    private async Task CloseMatch(bool done)
    {
        if (done)
            await Navigation.PopModalAsync();
        else
            ScanAgain();
    }

    private sealed record PaintedBox(float Left, float Top, float Right, float Bottom, Color Color);

    private sealed class BoxDrawable : IDrawable
    {
        public List<PaintedBox> Boxes = new();
        private int _fw, _fh; private bool _mirror;

        public void SetBoxes(List<PaintedBox> boxes, int fw, int fh, bool mirror)
        { Boxes = boxes; _fw = fw; _fh = fh; _mirror = mirror; }

        public void Draw(ICanvas canvas, RectF dirty)
        {
#if ANDROID
            Android.Util.Log.Info("QSVLIVE", $"Draw boxes={Boxes.Count} dirty={dirty.Width}x{dirty.Height} fw={_fw} fh={_fh}");
#endif
            if (Boxes.Count == 0 || _fw == 0 || _fh == 0) return;
            float scale = Math.Max(dirty.Width / _fw, dirty.Height / _fh);
            float offX = (dirty.Width - _fw * scale) / 2, offY = (dirty.Height - _fh * scale) / 2;
            canvas.StrokeSize = 3;
            foreach (var b in Boxes)
            {
                float x = offX + b.Left * scale;
                if (_mirror) x = dirty.Width - (offX + b.Right * scale);
                float y = offY + b.Top * scale, w = (b.Right - b.Left) * scale, h = (b.Bottom - b.Top) * scale;
                canvas.StrokeColor = b.Color;
                canvas.DrawRoundedRectangle(x, y, w, h, 12);
            }
        }
    }
}
