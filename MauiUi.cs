using Microsoft.Maui.Controls;
using Microsoft.Maui.Media;
using Microsoft.Maui.Storage;

namespace QsvDemo;

internal static class MauiUi
{
    internal static Task ShowAlert(this Page page, string title, string message, string dismiss) =>
        page.DisplayAlertAsync(title, message, dismiss);

    internal static Task<bool> Confirm(this Page page, string title, string message, string accept, string cancel) =>
        page.DisplayAlertAsync(title, message, accept, cancel);

    internal static async Task<FileResult?> PickPhoto()
    {
        var files = await MediaPicker.Default.PickPhotosAsync(new MediaPickerOptions { SelectionLimit = 1 });
        return files.FirstOrDefault();
    }
}
