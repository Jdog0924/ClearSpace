namespace ClearSpace.Core;

/// <summary>A file discovered during a read-only inventory scan.</summary>
public sealed record StorageFileEntry(
    string FullPath,
    string Name,
    long Length,
    DateTimeOffset LastModifiedUtc);

/// <summary>A directory or file path that could not be inspected.</summary>
public sealed record StorageScanIssue(string Path, string Message);

public sealed record StorageScanProgress(
    string CurrentDirectory,
    long FilesDiscovered,
    long BytesDiscovered,
    long DirectoriesVisited,
    long PathsSkipped);

public sealed record StorageScanResult(
    IReadOnlyList<StorageFileEntry> Files,
    IReadOnlyList<StorageScanIssue> Issues,
    long DirectoriesVisited,
    long PathsSkipped)
{
    public long TotalBytes => Files.Sum(file => file.Length);

    public IReadOnlyList<StorageFileEntry> LargestFiles(int count = 25) =>
        Files.OrderByDescending(file => file.Length)
            .ThenBy(file => file.FullPath, StringComparer.OrdinalIgnoreCase)
            .Take(Math.Max(0, count))
            .ToArray();
}
