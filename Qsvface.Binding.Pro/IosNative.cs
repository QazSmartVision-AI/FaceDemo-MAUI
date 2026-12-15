using System.Runtime.InteropServices;

namespace FaceDemo.Platform;

internal static class IosNative
{
    private const string Bridge = "@rpath/QsvMauiBridge.framework/QsvMauiBridge";

    [DllImport(Bridge, EntryPoint = "qsv_maui_create")]
    internal static extern IntPtr Create([MarshalAs(UnmanagedType.LPUTF8Str)] string license, out IntPtr error);

    [DllImport(Bridge, EntryPoint = "qsv_maui_analyze")]
    internal static extern IntPtr Analyze(IntPtr handle, [MarshalAs(UnmanagedType.LPUTF8Str)] string path, out IntPtr error);

    [DllImport(Bridge, EntryPoint = "qsv_maui_verify")]
    internal static extern float Verify([MarshalAs(UnmanagedType.LPUTF8Str)] string first,
        [MarshalAs(UnmanagedType.LPUTF8Str)] string second);

    [DllImport(Bridge, EntryPoint = "qsv_maui_free")]
    private static extern void Free(IntPtr value);

    [DllImport(Bridge, EntryPoint = "qsv_maui_camera_create")]
    internal static extern IntPtr CreateCamera(IntPtr engine);

    [DllImport(Bridge, EntryPoint = "qsv_maui_camera_view")]
    internal static extern IntPtr CameraView(IntPtr camera);

    [DllImport(Bridge, EntryPoint = "qsv_maui_camera_lens")]
    internal static extern void CameraLens(IntPtr camera, int front);

    [DllImport(Bridge, EntryPoint = "qsv_maui_camera_frame")]
    internal static extern IntPtr CameraFrame(IntPtr camera);

    [DllImport(Bridge, EntryPoint = "qsv_maui_camera_close")]
    internal static extern void CloseCamera(IntPtr camera);

    internal static string? ReadAndFree(IntPtr value)
    {
        if (value == IntPtr.Zero) return null;
        try { return Marshal.PtrToStringUTF8(value); }
        finally { Free(value); }
    }
}
