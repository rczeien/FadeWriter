using System.Windows;

namespace FadeWriter;

/// <summary>Loads FadeWriter.ico (embedded as a WPF resource) for the tray.</summary>
internal static class AppIcon
{
    private static readonly Uri Pack = new("pack://application:,,,/FadeWriter.ico");

    /// <summary>The tray icon at the size Windows wants for the current DPI (16 px at 100%).</summary>
    public static System.Drawing.Icon CreateTrayIcon()
    {
        var info = Application.GetResourceStream(Pack)
                   ?? throw new InvalidOperationException("FadeWriter.ico is missing from the build.");
        using var stream = info.Stream;
        return new System.Drawing.Icon(stream, System.Windows.Forms.SystemInformation.SmallIconSize);
    }
}
