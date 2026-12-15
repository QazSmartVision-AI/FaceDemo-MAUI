namespace FaceDemo.Services;

/// <summary>
/// Development license for this app's application id, valid through December 31, 2027. A license
/// covers one SDK edition and one application id. Replace with your own license to ship.
/// </summary>
public static class Licenses
{
#if IOS
    private static readonly Dictionary<string, string> PlatformLicenses = new()
    {
        ["ai.qazsmartvision.facedemo.pro"] = "QSVL1.bGljZW5zZWU9aW9zIGFwcApwcm9kdWN0PWZhY2UtcHJvCnBsYXRmb3JtPWlvcwphcHA9YWkucWF6c21hcnR2aXNpb24uZmFjZWRlbW8ucHJvCmFwcD1haS5xYXpzbWFydHZpc2lvbi5mYWNlZGVtby5wcm8uKgpleHBpcmVzPTIwMjctMTItMzEK.rqaT/RzgOWfze1C9A/X557vk+v5FJazbLPAvIONBRtbHMayHwPM+4OVG0KtEBGi23qavO/SbPmtCrOPPYn9dDw==",
    };
#else
    private static readonly Dictionary<string, string> PlatformLicenses = new()
    {
        ["ai.qazsmartvision.facedemo.pro"] =
            "QSVL1.bGljZW5zZWU9UWF6U21hcnRWaXNpb24gRmFjZSBEZW1vIFBybyAoZGV2ZWxvcG1lbnQpCnByb2R1Y3Q9ZmFjZS1wcm8KcGxhdGZvcm09YW5kcm9pZAphcHA9YWkucWF6c21hcnR2aXNpb24uZmFjZWRlbW8ucHJvCmV4cGlyZXM9MjAyNy0xMi0zMQo=.TtuSJI10gnXgMf6Mkvydjx8ENyy4jVpNhQ4diffXkTNnozGlEyxdRjwyHO/otl+kRzZVhIJBKizxvJExkng7Cg==",
    };

    /// <summary>The license for the given application id (its own entry, or the longest it extends).</summary>
#endif

    public static string For(string appId)
    {
        if (PlatformLicenses.TryGetValue(appId, out var exact)) return exact;
        string? best = null;
        foreach (var key in PlatformLicenses.Keys)
            if (appId.StartsWith(key + ".") && (best is null || key.Length > best.Length)) best = key;
        return best is null ? "" : PlatformLicenses[best];
    }
}
