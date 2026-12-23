using System.Text.Json;
#if IOS
using FaceDemo.Platform;
using System.Text.Json.Serialization;
#else
using AI.Qazsmartvision.Facesdk;
using Android.Graphics;
using Android.Media;
using AndroidApp = Android.App.Application;
#endif

namespace FaceDemo.Services;

public sealed class Person
{
    public string Name { get; set; } = "";
    public List<string> Templates { get; set; } = new(); // base64 FaceTemplate.toByteArray()
    public string Photo { get; set; } = ""; // base64 JPEG thumbnail
}

public sealed record PhotoAnalysis(float Liveness, float Sharpness, byte[] Template, string CropBase64, int FaceCount, FaceDetails? Attributes = null);

public sealed record Match(Person Person, float Score);

/// <summary>One face from a live camera frame (coordinates in frame pixels).</summary>
public sealed record LiveFace(
    float Left, float Top, float Right, float Bottom, float Sharpness,
    float? Liveness, byte[]? Template, string? Crop, FaceDetails? Attributes);

public sealed record FaceDetails(float Age, string Gender, string Expression, bool Mask, bool Glasses,
    bool LeftEyeOpen, bool RightEyeOpen, float Yaw, float Pitch, float Roll);

public sealed record LiveFrame(IReadOnlyList<LiveFace> Faces, int FrameWidth, int FrameHeight, bool Mirrored);

#if IOS
[JsonSourceGenerationOptions(PropertyNameCaseInsensitive = true)]
[JsonSerializable(typeof(LiveFrame))]
[JsonSerializable(typeof(List<Person>))]
internal partial class IosJsonContext : JsonSerializerContext { }
#endif

/// <summary>Owns the one QsvFace engine and the enroll / identify helpers (Android).</summary>
public sealed class QsvService
{
    public const float LivenessThreshold = 0.5f;
    public const float MatchThreshold = 0.8f;
    private const string StoreKey = "qsv.enrolled.v1";

#if IOS
    private readonly object _activationGate = new();
    private IntPtr _engine;
    internal IntPtr IosEngine => _engine != IntPtr.Zero ? _engine
        : throw new InvalidOperationException("Face SDK not ready.");
#else
    private QsvFace? _engine;
#endif
    private readonly List<Person> _people;

    public bool Activated { get; private set; }
    public string Status { get; private set; } = "Checking…";
    public int EnrolledCount => _people.Count;

    public QsvService() => _people = Load();

    public void Init()
    {
#if IOS
        lock (_activationGate)
        {
            if (_engine != IntPtr.Zero) return;
            _engine = IosNative.Create(Licenses.For(AppInfo.PackageName), out var error);
            if (_engine == IntPtr.Zero)
                throw new InvalidOperationException(IosNative.ReadAndFree(error) ?? "The Face SDK could not be created.");
        }
#else
        if (_engine != null) return;
        var ctx = AndroidApp.Context;
        var license = Licenses.For(AppInfo.PackageName);
        _engine = QsvFace.Create(ctx, license)
            ?? throw new InvalidOperationException("The Face SDK could not be created.");
#endif
        Activated = true;
        Status = "Activated";
    }

    /// <summary>Detects the largest face in an image file and returns its scores, template and crop.</summary>
    public PhotoAnalysis? Analyze(string path)
    {
#if IOS
        var payload = IosNative.ReadAndFree(IosNative.Analyze(IosEngine, path, out var error));
        if (payload is null)
            throw new InvalidOperationException(IosNative.ReadAndFree(error) ?? "The image could not be analyzed.");

        var frame = JsonSerializer.Deserialize(payload, IosJsonContext.Default.LiveFrame)
            ?? throw new InvalidOperationException("The SDK returned no photo result.");
        if (frame.Faces.Count == 0) return null;
        if (frame.Faces.Count > 1) return new PhotoAnalysis(0, 0, Array.Empty<byte>(), "", frame.Faces.Count);
        var found = frame.Faces[0];
        return new PhotoAnalysis(found.Liveness!.Value, found.Sharpness, found.Template!, found.Crop ?? "", 1, found.Attributes);
#else
        var engine = _engine ?? throw new InvalidOperationException("Face SDK not ready.");
        using var bitmap = DecodeUpright(path, 1600);
        var faces = engine.Detect(bitmap);
        if (faces is null || faces.Count == 0) return null;
        if (faces.Count > 1) return new PhotoAnalysis(0, 0, Array.Empty<byte>(), "", faces.Count);

        var face = faces[0];
        float liveness = engine.CheckLiveness(bitmap, face)!.Score;
        byte[] template = engine.ExtractTemplate(bitmap, face)!.ToByteArray()!;
        string crop = CropFace(bitmap, face);
        return new PhotoAnalysis(liveness, face.Sharpness, template, crop, 1,
            ReadAttributes(engine, bitmap, face));
#endif
    }

#if !IOS
    private static readonly FaceAttributes.Emotion[] Expressions = FaceAttributes.Emotion.Values() ?? Array.Empty<FaceAttributes.Emotion>();

    private static FaceDetails? ReadAttributes(QsvFace engine, Bitmap bitmap, Face face)
    {
        using var attributes = engine.AnalyzeAttributes(bitmap, face);
        if (attributes is null) return null;

        var expression = Expressions.MaxBy(attributes.EmotionScore)?.ToString()?.ToLowerInvariant();
        string name = string.IsNullOrEmpty(expression) ? "—" : char.ToUpperInvariant(expression[0]) + expression[1..];
        return new FaceDetails(attributes.AgeYears, attributes.FemaleScore >= 0.5f ? "Female" : "Male",
            name, attributes.HasMask, attributes.HasGlasses, attributes.IsImageLeftEyeOpen,
            attributes.IsImageRightEyeOpen, attributes.Yaw, attributes.Pitch, attributes.Roll);
    }

#endif

    /// <summary>Closest enrolled person (best score across their templates), or null if none enrolled.</summary>
    /// <summary>Every face in a photo, with its liveness, sharpness, template and crop, in detection order.</summary>
    public IReadOnlyList<PhotoAnalysis> AnalyzeEach(string path)
    {
#if IOS
        var payload = IosNative.ReadAndFree(IosNative.Analyze(IosEngine, path, out var error));
        if (payload is null)
            throw new InvalidOperationException(IosNative.ReadAndFree(error) ?? "The image could not be analyzed.");

        var frame = JsonSerializer.Deserialize(payload, IosJsonContext.Default.LiveFrame)
            ?? throw new InvalidOperationException("The SDK returned no photo result.");
        return frame.Faces
            .Where(f => f.Template is not null)
            .Select(f => new PhotoAnalysis(f.Liveness ?? 0, f.Sharpness, f.Template!, f.Crop ?? "", 1))
            .ToList();
#else
        var engine = _engine ?? throw new InvalidOperationException("Face SDK not ready.");
        using var bitmap = DecodeUpright(path, 1600);
        var faces = engine.Detect(bitmap);
        var result = new List<PhotoAnalysis>();
        if (faces is null) return result;
        foreach (var face in faces)
        {
            float liveness = engine.CheckLiveness(bitmap, face)!.Score;
            byte[] template = engine.ExtractTemplate(bitmap, face)!.ToByteArray()!;
            result.Add(new PhotoAnalysis(liveness, face.Sharpness, template, CropFace(bitmap, face), 1));
        }
        return result;
#endif
    }

    public Match? Search(byte[] probe) => Search(probe, 1).FirstOrDefault();

    public IReadOnlyList<Match> Search(byte[] probe, int limit)
    {
#if IOS
        string probeTemplate = Convert.ToBase64String(probe);
#else
        using var probeTemplate = FaceTemplate.FromByteArray(probe);
#endif
        var matches = new List<Match>();
        foreach (var p in _people)
        {
            if (p.Templates.Count == 0) continue;
            float bestScore = float.NegativeInfinity;
            foreach (var encoded in p.Templates)
            {
#if IOS
                bestScore = Math.Max(bestScore, IosNative.Verify(probeTemplate, encoded));
#else
                using var enrolledTemplate = FaceTemplate.FromByteArray(Convert.FromBase64String(encoded));
                bestScore = Math.Max(bestScore, FaceTemplate.Verify(probeTemplate, enrolledTemplate));
#endif
            }
            matches.Add(new Match(p, bestScore));
        }
        return matches.OrderByDescending(match => match.Score).Take(limit).ToArray();
    }

    public Person? FindByName(string name) =>
        _people.FirstOrDefault(p => string.Equals(p.Name.Trim(), name.Trim(), StringComparison.OrdinalIgnoreCase));

    /// <summary>Known name → adds this template to that person; new name → a new person.</summary>
    public Person Enroll(string name, byte[] template, string photoBase64)
    {
        var clean = string.IsNullOrWhiteSpace(name) ? "Unnamed" : name.Trim();
        var person = FindByName(clean);
        if (person != null)
        {
            person.Templates.Add(Convert.ToBase64String(template));
        }
        else
        {
            person = new Person { Name = clean, Templates = { Convert.ToBase64String(template) }, Photo = photoBase64 };
            _people.Add(person);
        }
        Save();
        return person;
    }

    public IReadOnlyList<Person> All() => _people;
    public void Remove(Person p) { _people.Remove(p); Save(); }
    public void Clear() { _people.Clear(); Save(); }

#if !IOS
    // --- live camera frame processing ---

    /// <summary>
    /// Runs detection on one upright camera frame and, when exactly one face is present, also its
    /// liveness, template and a (optionally mirrored) crop. Called from the camera analyzer thread.
    /// </summary>
    public LiveFrame ProcessFrame(Bitmap bitmap, bool mirrored)
    {
        var engine = _engine;
        if (engine is null) return new LiveFrame(Array.Empty<LiveFace>(), bitmap.Width, bitmap.Height, mirrored);
        var faces = engine.Detect(bitmap);
        var list = new List<LiveFace>();
        if (faces != null)
        {
            for (int i = 0; i < faces.Count; i++)
            {
                var f = faces[i];
                var b = f.Bounds()!;
                float? liveness = null; byte[]? template = null; string? crop = null;
                FaceDetails? attributes = null;
                if (faces.Count == 1)
                {
                    var _sw = System.Diagnostics.Stopwatch.StartNew();
                    liveness = engine.CheckLiveness(bitmap, f)!.Score; long _tL = _sw.ElapsedMilliseconds;
                    template = engine.ExtractTemplate(bitmap, f)!.ToByteArray(); long _tT = _sw.ElapsedMilliseconds;
                    crop = CropFace(bitmap, f, mirrored); long _tC = _sw.ElapsedMilliseconds;
                    attributes = ReadAttributes(engine, bitmap, f); long _tA = _sw.ElapsedMilliseconds;
                    Android.Util.Log.Info("QSVLIVE", $"timing live={_tL} tmpl={_tT-_tL} crop={_tC-_tT} attr={_tA-_tC} total={_tA} box=({b.Left},{b.Top},{b.Right},{b.Bottom})");
                }
                list.Add(new LiveFace(b.Left, b.Top, b.Right, b.Bottom, f.Sharpness, liveness, template, crop, attributes));
            }
        }
        return new LiveFrame(list, bitmap.Width, bitmap.Height, mirrored);
    }

    // --- helpers ---

#endif

    private List<Person> Load()
    {
        try
        {
            var json = Preferences.Get(StoreKey, "");
#if IOS
            return string.IsNullOrEmpty(json) ? new() : JsonSerializer.Deserialize(json, IosJsonContext.Default.ListPerson) ?? new();
#else
            return string.IsNullOrEmpty(json) ? new() : JsonSerializer.Deserialize<List<Person>>(json) ?? new();
#endif
        }
        catch { return new(); }
    }

#if IOS
    private void Save() => Preferences.Set(StoreKey, JsonSerializer.Serialize(_people, IosJsonContext.Default.ListPerson));
#else
    private void Save() => Preferences.Set(StoreKey, JsonSerializer.Serialize(_people));
#endif

#if !IOS

    /// <summary>Decodes a file to an upright ARGB bitmap, applying EXIF orientation, max edge limited.</summary>
    private static Bitmap DecodeUpright(string path, int maxEdge)
    {
        var opts = new BitmapFactory.Options { InJustDecodeBounds = true };
        BitmapFactory.DecodeFile(path, opts);
        int longest = Math.Max(opts.OutWidth, opts.OutHeight);
        var load = new BitmapFactory.Options();
        int sample = 1;
        while (maxEdge > 0 && longest / sample > maxEdge * 2) sample *= 2;
        load.InSampleSize = sample;
        var bmp = BitmapFactory.DecodeFile(path, load)
            ?? throw new InvalidOperationException("The image could not be decoded.");

        int rotation = 0;
        try
        {
            var exif = new ExifInterface(path);
            // EXIF orientation constants: NORMAL=1, ROTATE90=6, ROTATE180=3, ROTATE270=8.
            rotation = exif.GetAttributeInt(ExifInterface.TagOrientation, 1) switch
            {
                6 => 90,
                3 => 180,
                8 => 270,
                _ => 0,
            };
        }
        catch { }

        var m = new Matrix();
        if (rotation != 0) m.PostRotate(rotation);
        longest = Math.Max(bmp.Width, bmp.Height);
        if (maxEdge > 0 && longest > maxEdge) { float s = (float)maxEdge / longest; m.PostScale(s, s); }
        if (m.IsIdentity) return bmp;
        var outBmp = Bitmap.CreateBitmap(bmp, 0, 0, bmp.Width, bmp.Height, m, true)!;
        if (!outBmp.Equals(bmp)) bmp.Recycle();
        return outBmp;
    }

    /// <summary>A square JPEG crop (base64 data URI) around the face, optionally mirrored.</summary>
    private static string CropFace(Bitmap src, Face face, bool mirror = false)
    {
        var b = face.Bounds()!;
        int cx = (int)((b.Left + b.Right) / 2), cy = (int)((b.Top + b.Bottom) / 2);
        int half = Math.Max(1, (int)(Math.Max(b.Width(), b.Height()) * 0.7f));
        int x = Math.Clamp(cx - half, 0, src.Width - 1), y = Math.Clamp(cy - half, 0, src.Height - 1);
        int w = Math.Min(half * 2, src.Width - x), h = Math.Min(half * 2, src.Height - y);
        Matrix? m = null;
        if (mirror) { m = new Matrix(); m.PreScale(-1f, 1f); }
        using var crop = Bitmap.CreateBitmap(src, x, y, w, h, m, true)!;
        using var stream = new MemoryStream();
        crop.Compress(Bitmap.CompressFormat.Jpeg!, 85, stream);
        return "data:image/jpeg;base64," + Convert.ToBase64String(stream.ToArray());
    }
#endif
}
