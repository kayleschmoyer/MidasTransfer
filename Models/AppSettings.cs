namespace MidasTransfer.Models;

public sealed class AppSettings
{
    public string SourceFolder { get; set; } = @"C:\HighwayData";
    public string Host { get; set; } = string.Empty;
    public int Port { get; set; } = 22;
    public string Username { get; set; } = string.Empty;
    public string ProtectedPassword { get; set; } = string.Empty;
    public string RemoteFolder { get; set; } = "/";
    public TimeSpan ScheduledTime { get; set; } = new(23, 0, 0);
    public int SaveRetentionDays { get; set; } = 30;
    public bool EnableNightlyTransfer { get; set; } = true;
}
