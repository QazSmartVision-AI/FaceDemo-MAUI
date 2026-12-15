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
        ["ai.qazsmartvision.facedemo"] = "QSVL1.bGljZW5zZWU9aW9zIGFwcApwcm9kdWN0PWZhY2UKcGxhdGZvcm09aW9zCmFwcD1haS5xYXpzbWFydHZpc2lvbi5mYWNlZGVtbwphcHA9YWkucWF6c21hcnR2aXNpb24uZmFjZWRlbW8uKgpleHBpcmVzPTIwMjctMTItMzEK.nyK9Whql8Il2O9H7l//arSPu7aUu+WCZi2yfadjUwD6B1x4lIzS9askVH1qGLuxe0/0QLzouUbgpAsvF0dIJCQ==",
    };
#else
    private static readonly Dictionary<string, string> PlatformLicenses = new()
    {
        ["ai.qazsmartvision.facedemo"] =
            "QSVL1.bGljZW5zZWU9UWF6U21hcnRWaXNpb24gRmFjZSBEZW1vIChkZXZlbG9wbWVudCkKcHJvZHVjdD1mYWNlCnBsYXRmb3JtPWFuZHJvaWQKYXBwPWFpLnFhenNtYXJ0dmlzaW9uLmZhY2VkZW1vCmV4cGlyZXM9MjAyNy0xMi0zMQo=.iP3QxYSHTpqcQUllwTOfevH/gE2qjyLY3Mn65bN5e+/UShQic1cST2gDl5q6ubE+LEUaLGg30txtvmuCMN3yCg==",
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
