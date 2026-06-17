using MidasTransfer.Models;
using Renci.SshNet;

namespace MidasTransfer.Services;

public sealed class SftpTransferService
{
    private readonly FileLogger _logger;

    public SftpTransferService(FileLogger logger) => _logger = logger;

    public async Task<TransferResult> TransferXmlFilesAsync(AppSettings settings, string password, CancellationToken cancellationToken = default)
    {
        return await Task.Run(() => TransferXmlFiles(settings, password, cancellationToken), cancellationToken);
    }

    private TransferResult TransferXmlFiles(AppSettings settings, string password, CancellationToken cancellationToken)
    {
        Directory.CreateDirectory(settings.SourceFolder);
        var saveFolder = Path.Combine(settings.SourceFolder, "Save");
        Directory.CreateDirectory(saveFolder);
        CleanupOldSavedFiles(saveFolder, settings.SaveRetentionDays);

        var files = Directory.GetFiles(settings.SourceFolder, "*.xml", SearchOption.TopDirectoryOnly);
        _logger.Info(settings.SourceFolder, $"Transfer started. Found {files.Length} XML file(s) in {settings.SourceFolder}.");
        if (files.Length == 0) return new TransferResult(0, "No XML files were ready to transfer.");

        using var client = new SftpClient(settings.Host, settings.Port, settings.Username, password);
        client.Connect();
        _logger.Info(settings.SourceFolder, $"Connected to {settings.Host}:{settings.Port} as {settings.Username}.");
        EnsureRemoteDirectory(client, settings.RemoteFolder);

        var transferred = 0;
        foreach (var file in files)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var fileName = Path.GetFileName(file);
            var remotePath = CombineRemote(settings.RemoteFolder, fileName);
            _logger.Info(settings.SourceFolder, $"Uploading {fileName} to {remotePath}.");
            using (var stream = File.OpenRead(file))
            {
                client.UploadFile(stream, remotePath, true);
            }
            var savedPath = GetUniqueSavePath(saveFolder, fileName);
            File.Move(file, savedPath);
            _logger.Info(settings.SourceFolder, $"Uploaded {fileName} successfully and moved it to {savedPath}.");
            transferred++;
        }

        client.Disconnect();
        _logger.Info(settings.SourceFolder, $"Transfer completed. {transferred} file(s) uploaded.");
        return new TransferResult(transferred, $"Successfully transferred {transferred} XML file(s).");
    }

    private static void EnsureRemoteDirectory(SftpClient client, string remoteFolder)
    {
        if (string.IsNullOrWhiteSpace(remoteFolder) || remoteFolder == "/") return;
        var current = remoteFolder.StartsWith('/') ? "/" : string.Empty;
        foreach (var part in remoteFolder.Split('/', StringSplitOptions.RemoveEmptyEntries))
        {
            current = CombineRemote(current, part);
            if (!client.Exists(current)) client.CreateDirectory(current);
        }
    }

    private static string CombineRemote(string folder, string name) => $"{folder.TrimEnd('/')}/{name}".Replace("//", "/");

    private static string GetUniqueSavePath(string saveFolder, string fileName)
    {
        var path = Path.Combine(saveFolder, fileName);
        if (!File.Exists(path)) return path;
        var stem = Path.GetFileNameWithoutExtension(fileName);
        var ext = Path.GetExtension(fileName);
        return Path.Combine(saveFolder, $"{stem}_{DateTime.Now:yyyyMMddHHmmssfff}{ext}");
    }

    private void CleanupOldSavedFiles(string saveFolder, int retentionDays)
    {
        if (retentionDays <= 0) return;
        var cutoff = DateTime.Now.AddDays(-retentionDays);
        foreach (var file in Directory.GetFiles(saveFolder, "*.xml", SearchOption.TopDirectoryOnly))
        {
            if (File.GetLastWriteTime(file) < cutoff)
            {
                File.Delete(file);
                _logger.Info(Path.GetDirectoryName(saveFolder)!, $"Deleted saved file past retention period: {file}.");
            }
        }
    }
}

public sealed record TransferResult(int FilesTransferred, string Message);
