namespace ClearSpace.Core;

/// <summary>Progress reported while hashing same-size file candidates.</summary>
public sealed record StorageDuplicateProgress(
    string CurrentFile,
    int FilesHashed,
    int FilesToHash,
    long BytesHashed);

/// <summary>A group of files with matching sizes and SHA-256 content hashes.</summary>
public sealed record StorageDuplicateGroup(
    string Sha256,
    IReadOnlyList<StorageFileEntry> Files,
    long ReclaimableBytes);

/// <summary>The result of a read-only duplicate-content check.</summary>
public sealed record StorageDuplicateResult(
    IReadOnlyList<StorageDuplicateGroup> Groups,
    IReadOnlyList<StorageScanIssue> Issues,
    int FilesHashed,
    long BytesHashed)
{
    public long TotalReclaimableBytes =>
        Groups.Aggregate(0L, (total, group) => checked(total + group.ReclaimableBytes));
}
