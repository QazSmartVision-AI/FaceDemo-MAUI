using System.Text;
using Path = System.IO.Path;
#if IOS
using System.Text.Json;
using FaceDemo.Platform;
#else
using AI.Qazsmartvision.Facesdk;
using Android.Graphics;
using Android.Media;
using AndroidApp = Android.App.Application;
using Paint = Android.Graphics.Paint;
#endif

namespace QsvQuickstart;

internal sealed record Analysis(byte[] Preview, byte[]? Crop, byte[]? Template, float? Liveness, string Log)
{
    public bool IsLive => Liveness >= PhotoSdk.LivenessThreshold;
}

internal sealed class PhotoSdk
{
    public const float LivenessThreshold = 0.50f;
    public const float MatchThreshold = 0.80f;
#if QSV_PRO
    public const string Title = "Quickstart Pro";
    public const string AttributeCall = "attributes = qsv.AnalyzeAttributes(photo, face)\n";
#else
    public const string Title = "Quickstart";
    public const string AttributeCall = "";
#endif

    private readonly object _gate = new();

    /// <summary>Copies the picked photo to a temp file and analyzes it off the UI thread.</summary>
    public async Task<Analysis> Analyze(FileResult file)
    {
        string path = Path.Combine(FileSystem.CacheDirectory, Path.GetRandomFileName());
        try
        {
            await using (var input = await file.OpenReadAsync())
            await using (var output = File.Create(path))
                await input.CopyToAsync(output);
            return await Task.Run(() => AnalyzeFile(path));
        }
        finally
        {
            try { File.Delete(path); }
            catch (IOException error) { System.Diagnostics.Debug.WriteLine(error); }
        }
    }

#if IOS
    private IntPtr _engine;

    public void Activate()
    {
        lock (_gate)
        {
            if (_engine != IntPtr.Zero) return;
            _engine = IosNative.Create(DevelopmentLicense.Key, out IntPtr error);
            if (_engine == IntPtr.Zero)
                throw new InvalidOperationException(IosNative.ReadAndFree(error) ?? "The Face SDK could not be created.");
        }
    }

    public static float Verify(byte[] first, byte[] second)
        => IosNative.Verify(Convert.ToBase64String(first), Convert.ToBase64String(second));

    private Analysis AnalyzeFile(string path)
    {
        lock (_gate)
        {
            Activate();
            string? json = IosNative.ReadAndFree(IosNative.Analyze(_engine, path, out IntPtr error));
            if (json is null)
                throw new InvalidOperationException(IosNative.ReadAndFree(error) ?? "The photo could not be analyzed.");

            using var document = JsonDocument.Parse(json);
            var root = document.RootElement;
            var faces = root.GetProperty("faces");
            int count = faces.GetArrayLength();
            byte[] preview = DecodeDataUri(root.TryGetProperty("preview", out var p) ? p.GetString() : null) ?? Array.Empty<byte>();
            var log = new StringBuilder().AppendLine($"Detect(photo) → {count} {(count == 1 ? "face" : "faces")}");

            if (count != 1)
            {
                log.Append("Exactly one face is needed for liveness and template extraction.");
                return new Analysis(preview, null, null, null, log.ToString());
            }

            var face = faces[0];
            float sharpness = Number(face, "sharpness");
            float score = Number(face, "liveness");
            byte[] template = Convert.FromBase64String(face.GetProperty("template").GetString()!);
            log.AppendLine($"Face.Sharpness → {sharpness:F0} (0–100)");
            log.AppendLine($"CheckLiveness(photo, face) → score {score:F2}");
            log.AppendLine("ExtractTemplate(photo, face) → template");
#if QSV_PRO
            if (face.TryGetProperty("attributes", out var a))
            {
                log.AppendLine($"AnalyzeAttributes(photo, face) → yaw {Number(a, "yaw"):+0;-0;0}°, pitch {Number(a, "pitch"):+0;-0;0}°, roll {Number(a, "roll"):+0;-0;0}°")
                    .AppendLine($"Estimated age {Number(a, "age"):F0} · {a.GetProperty("gender").GetString()}")
                    .AppendLine($"{(a.GetProperty("mask").GetBoolean() ? "Mask" : "No mask")} · {(a.GetProperty("glasses").GetBoolean() ? "Glasses" : "No eyewear")}")
                    .AppendLine($"Eyes: image-left {(a.GetProperty("leftEyeOpen").GetBoolean() ? "open" : "closed")} · image-right {(a.GetProperty("rightEyeOpen").GetBoolean() ? "open" : "closed")}")
                    .AppendLine($"Expression: {a.GetProperty("expression").GetString()}");
            }
#endif
            log.Append(score >= LivenessThreshold
                ? $"Liveness: LIVE ({score:F2} ≥ {LivenessThreshold:F2})"
                : $"Liveness: SPOOF ({score:F2} < {LivenessThreshold:F2})");
            byte[]? crop = DecodeDataUri(face.TryGetProperty("crop", out var c) ? c.GetString() : null);
            return new Analysis(preview, crop, template, score, log.ToString());
        }
    }

    private static float Number(JsonElement element, string name)
        => element.TryGetProperty(name, out var value) ? (float)value.GetDouble() : 0f;

    private static byte[]? DecodeDataUri(string? value)
    {
        if (string.IsNullOrEmpty(value)) return null;
        int comma = value.IndexOf(',');
        return Convert.FromBase64String(comma >= 0 ? value[(comma + 1)..] : value);
    }
#else
    private QsvFace? _engine;

    public void Activate()
    {
        lock (_gate)
        {
            _engine ??= QsvFace.Create(AndroidApp.Context, DevelopmentLicense.Key)
                ?? throw new InvalidOperationException("The Face SDK could not be created.");
        }
    }

    public static float Verify(byte[] first, byte[] second)
    {
        using var a = FaceTemplate.FromByteArray(first);
        using var b = FaceTemplate.FromByteArray(second);
        return FaceTemplate.Verify(a, b);
    }

    private Analysis AnalyzeFile(string path)
    {
        lock (_gate)
        {
            Activate();
            var engine = _engine!;
            using var photo = DecodeUpright(path);
            var faces = engine.Detect(photo) ?? Array.Empty<Face>();
            var preview = RenderPreview(photo, faces);
            var log = new StringBuilder().AppendLine($"Detect(photo) → {faces.Count} {(faces.Count == 1 ? "face" : "faces")}");
            try
            {
                if (faces.Count != 1)
                {
                    log.Append("Exactly one face is needed for liveness and template extraction.");
                    return new Analysis(preview, null, null, null, log.ToString());
                }

                var face = faces[0];
                log.AppendLine($"Face.Sharpness → {face.Sharpness:F0} (0–100)");
                using var liveness = engine.CheckLiveness(photo, face)
                    ?? throw new InvalidOperationException("The SDK returned no liveness result.");
                float score = liveness.Score;
                log.AppendLine($"CheckLiveness(photo, face) → score {score:F2}");
                using var template = engine.ExtractTemplate(photo, face)
                    ?? throw new InvalidOperationException("The SDK returned no face template.");
                log.AppendLine("ExtractTemplate(photo, face) → template");
#if QSV_PRO
                using var attributes = engine.AnalyzeAttributes(photo, face);
                if (attributes is not null)
                {
                    string expression = FaceAttributes.Emotion.Values()?.MaxBy(attributes.EmotionScore)?.ToString() ?? "—";
                    log.AppendLine($"AnalyzeAttributes(photo, face) → yaw {attributes.Yaw:+0;-0;0}°, pitch {attributes.Pitch:+0;-0;0}°, roll {attributes.Roll:+0;-0;0}°")
                        .AppendLine($"Estimated age {attributes.AgeYears:F0} · {(attributes.FemaleScore >= 0.5f ? "Female" : "Male")}")
                        .AppendLine($"{(attributes.HasMask ? "Mask" : "No mask")} · {(attributes.HasGlasses ? "Glasses" : "No eyewear")}")
                        .AppendLine($"Eyes: image-left {(attributes.IsImageLeftEyeOpen ? "open" : "closed")} · image-right {(attributes.IsImageRightEyeOpen ? "open" : "closed")}")
                        .AppendLine($"Expression: {expression}");
                }
#endif
                log.Append(score >= LivenessThreshold
                    ? $"Liveness: LIVE ({score:F2} ≥ {LivenessThreshold:F2})"
                    : $"Liveness: SPOOF ({score:F2} < {LivenessThreshold:F2})");
                return new Analysis(preview, Crop(photo, face), template.ToByteArray(), score, log.ToString());
            }
            finally
            {
                foreach (var face in faces) face.Dispose();
            }
        }
    }

    private static Bitmap DecodeUpright(string path)
    {
        const int maxEdge = 1600;
        using var bounds = new BitmapFactory.Options { InJustDecodeBounds = true };
        BitmapFactory.DecodeFile(path, bounds);
        int longest = Math.Max(bounds.OutWidth, bounds.OutHeight);
        int sample = 1;
        while (longest / sample > 2 * maxEdge) sample *= 2;
        using var options = new BitmapFactory.Options { InSampleSize = sample };
        var bitmap = BitmapFactory.DecodeFile(path, options)
            ?? throw new InvalidOperationException("The image could not be decoded.");

        using var matrix = new Matrix();
        try
        {
            using var exif = new ExifInterface(path);
            switch (exif.GetAttributeInt(ExifInterface.TagOrientation, 1))
            {
                case 2: matrix.SetScale(-1, 1); break;
                case 3: matrix.SetRotate(180); break;
                case 4: matrix.SetScale(1, -1); break;
                case 5: matrix.SetRotate(90); matrix.PostScale(-1, 1); break;
                case 6: matrix.SetRotate(90); break;
                case 7: matrix.SetRotate(270); matrix.PostScale(-1, 1); break;
                case 8: matrix.SetRotate(270); break;
            }
        }
        catch (Java.IO.IOException) { }

        float scale = Math.Min(1f, (float)maxEdge / Math.Max(bitmap.Width, bitmap.Height));
        matrix.PostScale(scale, scale);
        if (matrix.IsIdentity) return bitmap;
        using (bitmap)
            return Bitmap.CreateBitmap(bitmap, 0, 0, bitmap.Width, bitmap.Height, matrix, true)!;
    }

    private static byte[] RenderPreview(Bitmap photo, IList<Face> faces)
    {
        float scale = Math.Min(1f, 1024f / Math.Max(photo.Width, photo.Height));
        int width = Math.Max(1, (int)(photo.Width * scale));
        int height = Math.Max(1, (int)(photo.Height * scale));
        using var preview = Bitmap.CreateBitmap(width, height, Bitmap.Config.Argb8888!)!;
        using var canvas = new Canvas(preview);
        using var destination = new Android.Graphics.Rect(0, 0, width, height);
        using var paint = new Paint(PaintFlags.AntiAlias | PaintFlags.FilterBitmap);
        canvas.DrawBitmap(photo, null, destination, paint);
        paint.Color = Android.Graphics.Color.Rgb(109, 213, 140);
        paint.StrokeWidth = Math.Max(2, Math.Max(width, height) / 190f);
        paint.SetStyle(Paint.Style.Stroke);
        foreach (var face in faces)
        {
            using var box = face.Bounds();
            if (box is not null)
                canvas.DrawRoundRect(box.Left * scale, box.Top * scale, box.Right * scale, box.Bottom * scale, 6, 6, paint);
        }
        return Encode(preview);
    }

    private static byte[]? Crop(Bitmap photo, Face face)
    {
        using var bounds = face.Bounds();
        if (bounds is null) return null;
        int edge = Math.Clamp((int)(Math.Max(bounds.Width(), bounds.Height()) * 1.6f), 1, Math.Min(photo.Width, photo.Height));
        int x = Math.Clamp((int)bounds.CenterX() - edge / 2, 0, photo.Width - edge);
        int y = Math.Clamp((int)bounds.CenterY() - edge / 2, 0, photo.Height - edge);
        using var matrix = new Matrix();
        matrix.SetScale(160f / edge, 160f / edge);
        using var crop = Bitmap.CreateBitmap(photo, x, y, edge, edge, matrix, true)!;
        return Encode(crop);
    }

    private static byte[] Encode(Bitmap bitmap)
    {
        using var stream = new MemoryStream();
        bitmap.Compress(Bitmap.CompressFormat.Jpeg!, 85, stream);
        return stream.ToArray();
    }
#endif
}
