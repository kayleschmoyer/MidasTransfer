namespace MidasTransfer.Services;

public sealed class FileLogger
{
    private readonly object _sync = new();

    public string LogPath(string sourceFolder) => Path.Combine(sourceFolder, "MidasTransfer.log");

    public void Info(string sourceFolder, string message) => Write(sourceFolder, "INFO", message, null);
    public void Error(string sourceFolder, string message, Exception? ex = null) => Write(sourceFolder, "ERROR", message, ex);

    private void Write(string sourceFolder, string level, string message, Exception? ex)
    {
        Directory.CreateDirectory(sourceFolder);
        lock (_sync)
        {
            File.AppendAllText(LogPath(sourceFolder), $"{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff} [{level}] {message}{Environment.NewLine}");
            if (ex != null) File.AppendAllText(LogPath(sourceFolder), ex + Environment.NewLine);
        }
    }
}
