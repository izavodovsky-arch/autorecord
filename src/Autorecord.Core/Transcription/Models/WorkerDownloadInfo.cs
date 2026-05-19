namespace Autorecord.Core.Transcription.Models;

public sealed record WorkerDownloadInfo
{
    public string Url { get; init; } = "";
    public string ArchiveType { get; init; } = "zip";
    public string? Sha256 { get; init; }
    public string TargetFolder { get; init; } = "";
    public IReadOnlyList<string> RequiredFiles { get; init; } = [];
}
