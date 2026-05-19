using System.IO.Compression;
using System.Security.Cryptography;

namespace Autorecord.Core.Transcription.Models;

public sealed class WorkerInstallService(string workersRoot)
{
    public string WorkersRoot { get; } = Path.GetFullPath(workersRoot);

    public bool IsInstalled(WorkerDownloadInfo worker)
    {
        var targetPath = GetWorkerPath(worker);
        return worker.RequiredFiles.Count > 0
            && worker.RequiredFiles.All(requiredFile => File.Exists(GetContainedChildPath(targetPath, requiredFile)));
    }

    public async Task InstallAsync(
        WorkerDownloadInfo worker,
        string archivePath,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (!string.Equals(worker.ArchiveType, "zip", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException($"Unsupported worker archive type '{worker.ArchiveType}'.");
        }

        Directory.CreateDirectory(WorkersRoot);
        await VerifySha256Async(archivePath, worker.Sha256, cancellationToken);

        var targetPath = GetWorkerPath(worker);
        var stagingPath = GetContainedChildPath(WorkersRoot, $".install-{SanitizeFileNamePart(worker.TargetFolder)}-{Guid.NewGuid():N}");
        Directory.CreateDirectory(stagingPath);

        try
        {
            await ExtractZipAsync(archivePath, stagingPath, cancellationToken);
            ValidateRequiredFiles(worker, stagingPath, cancellationToken);
            PublishStagingFolder(stagingPath, targetPath);
        }
        catch
        {
            DeleteDirectoryQuietly(stagingPath);
            throw;
        }
    }

    private string GetWorkerPath(WorkerDownloadInfo worker)
    {
        if (string.IsNullOrWhiteSpace(worker.TargetFolder))
        {
            throw new InvalidOperationException("Worker target folder must not be empty.");
        }

        return GetContainedChildPath(WorkersRoot, worker.TargetFolder);
    }

    private static async Task ExtractZipAsync(
        string archivePath,
        string stagingPath,
        CancellationToken cancellationToken)
    {
        using var archive = ZipFile.OpenRead(archivePath);
        foreach (var entry in archive.Entries)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (string.IsNullOrEmpty(entry.Name))
            {
                continue;
            }

            var destinationPath = GetContainedChildPath(stagingPath, entry.FullName);
            Directory.CreateDirectory(Path.GetDirectoryName(destinationPath)!);
            await using var source = entry.Open();
            await using var destination = new FileStream(
                destinationPath,
                FileMode.Create,
                FileAccess.Write,
                FileShare.None,
                bufferSize: 81920,
                useAsync: true);
            await source.CopyToAsync(destination, cancellationToken);
        }
    }

    private static void ValidateRequiredFiles(
        WorkerDownloadInfo worker,
        string stagingPath,
        CancellationToken cancellationToken)
    {
        foreach (var requiredFile in worker.RequiredFiles)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (!File.Exists(GetContainedChildPath(stagingPath, requiredFile)))
            {
                throw new InvalidOperationException(
                    $"Worker archive is missing required file '{requiredFile}'.");
            }
        }
    }

    private static void PublishStagingFolder(string stagingPath, string targetPath)
    {
        var backupPath = $"{targetPath}.backup.{Guid.NewGuid():N}";
        var hadExistingTarget = Directory.Exists(targetPath);

        if (hadExistingTarget)
        {
            Directory.Move(targetPath, backupPath);
        }

        try
        {
            Directory.Move(stagingPath, targetPath);
            if (hadExistingTarget && Directory.Exists(backupPath))
            {
                Directory.Delete(backupPath, recursive: true);
            }
        }
        catch
        {
            if (Directory.Exists(targetPath))
            {
                Directory.Delete(targetPath, recursive: true);
            }

            if (hadExistingTarget && Directory.Exists(backupPath))
            {
                Directory.Move(backupPath, targetPath);
            }

            throw;
        }
    }

    private static async Task VerifySha256Async(
        string path,
        string? expectedSha256,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(expectedSha256))
        {
            return;
        }

        await using var stream = File.OpenRead(path);
        var hash = await SHA256.HashDataAsync(stream, cancellationToken);
        var actualSha256 = Convert.ToHexString(hash).ToLowerInvariant();
        if (!string.Equals(actualSha256, expectedSha256.Trim(), StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException(
                $"Worker archive sha256 mismatch. Expected {expectedSha256}, got {actualSha256}.");
        }
    }

    private static string GetContainedChildPath(string root, string relativePath)
    {
        if (Path.IsPathRooted(relativePath))
        {
            throw new InvalidOperationException("Worker path must be relative and inside the workers root.");
        }

        var fullRoot = Path.GetFullPath(root);
        var fullPath = Path.GetFullPath(Path.Combine(fullRoot, relativePath));
        var normalizedRoot = Path.TrimEndingDirectorySeparator(fullRoot);
        if (!fullPath.StartsWith(normalizedRoot + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("Worker path is outside the workers root.");
        }

        return fullPath;
    }

    private static string SanitizeFileNamePart(string value)
    {
        var invalidChars = Path.GetInvalidFileNameChars();
        var chars = value.Select(c =>
            invalidChars.Contains(c) ||
            c == Path.DirectorySeparatorChar ||
            c == Path.AltDirectorySeparatorChar
                ? '_'
                : c).ToArray();
        var sanitized = new string(chars).Trim('.');
        return string.IsNullOrWhiteSpace(sanitized) ? "worker" : sanitized;
    }

    private static void DeleteDirectoryQuietly(string path)
    {
        try
        {
            if (Directory.Exists(path))
            {
                Directory.Delete(path, recursive: true);
            }
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
    }
}
