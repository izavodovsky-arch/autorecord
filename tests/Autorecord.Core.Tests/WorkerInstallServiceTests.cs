using System.IO.Compression;
using System.Text;
using Autorecord.Core.Transcription.Models;

namespace Autorecord.Core.Tests;

public sealed class WorkerInstallServiceTests
{
    [Fact]
    public async Task InstallAsyncExtractsZipWorkerToTargetFolder()
    {
        var root = CreateTempRoot();
        var archivePath = Path.Combine(root, "worker.zip");
        CreateZipArchive(archivePath, new Dictionary<string, string>
        {
            ["worker.exe"] = "exe",
            ["torch_cpu.dll"] = "dll"
        });
        var worker = new WorkerDownloadInfo
        {
            TargetFolder = "GigaAM",
            ArchiveType = "zip",
            RequiredFiles = ["worker.exe"]
        };
        var service = new WorkerInstallService(root);

        await service.InstallAsync(worker, archivePath, CancellationToken.None);

        Assert.True(service.IsInstalled(worker));
        Assert.Equal("exe", await File.ReadAllTextAsync(Path.Combine(root, "GigaAM", "worker.exe")));
        Assert.Equal("dll", await File.ReadAllTextAsync(Path.Combine(root, "GigaAM", "torch_cpu.dll")));
    }

    [Fact]
    public async Task InstallAsyncRejectsArchivePathTraversal()
    {
        var root = CreateTempRoot();
        var archivePath = Path.Combine(root, "worker.zip");
        CreateZipArchive(archivePath, new Dictionary<string, string>
        {
            ["../outside.txt"] = "outside",
            ["worker.exe"] = "exe"
        });
        var worker = new WorkerDownloadInfo
        {
            TargetFolder = "PyannoteCommunity",
            ArchiveType = "zip",
            RequiredFiles = ["worker.exe"]
        };
        var service = new WorkerInstallService(root);

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => service.InstallAsync(worker, archivePath, CancellationToken.None));

        Assert.False(File.Exists(Path.Combine(root, "outside.txt")));
        Assert.False(Directory.Exists(Path.Combine(root, "PyannoteCommunity")));
    }

    private static string CreateTempRoot()
    {
        var root = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        return root;
    }

    private static void CreateZipArchive(string path, IReadOnlyDictionary<string, string> entries)
    {
        using var archive = ZipFile.Open(path, ZipArchiveMode.Create);
        foreach (var (name, content) in entries)
        {
            var entry = archive.CreateEntry(name);
            using var stream = entry.Open();
            using var writer = new StreamWriter(stream, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
            writer.Write(content);
        }
    }
}
