using System.Diagnostics;
using System.IO;

namespace FadeWriter;

/// <summary>
/// Append-only log: one plain text file per day in %AppData%\Fade Writer.
/// Nothing is ever read back.
/// </summary>
public sealed class LogWriter
{
    public string Folder { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Fade Writer");

    public void Append(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return;
        try
        {
            Directory.CreateDirectory(Folder);
            var path = Path.Combine(Folder, DateTime.Now.ToString("yyyy-MM-dd") + ".txt");
            var body = text.Replace("\r\n", "\n").Trim('\n').Replace("\n", Environment.NewLine);
            File.AppendAllText(path, body + Environment.NewLine + Environment.NewLine);
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }

    /// <summary>Saves a pasted image beside the day's log and notes it in the log.</summary>
    public void AppendImage(string? dataUrl)
    {
        if (string.IsNullOrEmpty(dataUrl) || !dataUrl.StartsWith("data:image/")) return;
        try
        {
            int comma = dataUrl.IndexOf(',');
            if (comma < 0) return;
            string mime = dataUrl[5..dataUrl.IndexOf(';')];
            string ext = mime switch
            {
                "image/jpeg" => ".jpg",
                "image/gif" => ".gif",
                "image/webp" => ".webp",
                "image/bmp" => ".bmp",
                _ => ".png",
            };
            byte[] bytes = Convert.FromBase64String(dataUrl[(comma + 1)..]);
            Directory.CreateDirectory(Folder);
            var now = DateTime.Now;
            string name = now.ToString("yyyy-MM-dd HHmmss") + ext;
            for (int i = 2; File.Exists(Path.Combine(Folder, name)); i++)
                name = now.ToString("yyyy-MM-dd HHmmss") + "-" + i + ext;
            File.WriteAllBytes(Path.Combine(Folder, name), bytes);
            Append("[image: " + name + "]");
        }
        catch (Exception) { }   // a bad or unwritable image is simply not logged
    }

    public void OpenFolder()
    {
        try
        {
            Directory.CreateDirectory(Folder);
            Process.Start(new ProcessStartInfo("explorer.exe", $"\"{Folder}\"") { UseShellExecute = true });
        }
        catch (Exception) { }
    }
}
