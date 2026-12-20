using System;
using Windows.ApplicationModel.DataTransfer;

namespace Panex.Services;

/// <summary>
/// Safely copies text to the Windows clipboard without crashing on WinRT clipboard contention.
/// </summary>
internal static class ClipboardHelper
{
    public static void TrySetText(string text)
    {
        try
        {
            var dp = new DataPackage();
            dp.SetText(text);
            Clipboard.SetContent(dp);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Clipboard error: {ex.Message}");
        }
    }
}
