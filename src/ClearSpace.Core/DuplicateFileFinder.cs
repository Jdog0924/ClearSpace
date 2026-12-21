using System.Buffers;
using System.Security;
using System.Security.Cryptography;

namespace ClearSpace.Core;

/// <summary>
/// Finds byte-for-byte duplicates without modifying files. Files are grouped by
/// size first, then streamed through SHA-256 so large files are not loaded into memory.
/// </summary>
public sealed class DuplicateFileFinder
{
    private const int BufferSize = 128 * 1024;

    public async Task<StorageDuplicateResult> FindAsync(
        StorageScanResult scan,
        IProgress<StorageDuplicateProgress>? progress = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(scan);

        var pathComparer = OperatingSystem.IsWindows()
            ? StringComparer.OrdinalIgnoreCase
            : StringComparer.Ordinal;

        var candidates = scan.Files
            .Where(file => file.Length >= 0)
            .GroupBy(file => file.Length)
            .Where(group => group.Count() > 1)
            .SelectMany(group => group)
            .GroupBy(file => Path.GetFullPath(file.FullPath), pathComparer)
            .Select(group => group.First())
            .OrderBy(file => file.Length)
            .ThenBy(file => file.FullPath, pathComparer)
            .ToArray();

        var issues = new List<StorageScanIssue>();
        var hashes = new Dictionary<(long Length, string Sha256), List<StorageFileEntry>>();
        long bytesHashed = 0;
        var filesHashed = 0;

        foreach (var file in candidates)
        {
            cancellationToken.ThrowIfCancellationRequested();

            try
            {
                var before = new FileInfo(file.FullPath);
                before.Refresh();

                if (!before.Exists)
                {
                    issues.Add(new StorageScanIssue(file.FullPath, "The file is no longer available; duplicate checking skipped it."));
                    continue;
                }

                if ((File.GetAttributes(file.FullPath) & FileAttributes.ReparsePoint) != 0)
                {
                    issues.Add(new StorageScanIssue(file.FullPath, "The file became a reparse point after inventory; duplicate checking skipped it."));
                    continue;
                }

                if (before.Length != file.Length || before.LastWriteTimeUtc != file.LastModifiedUtc.UtcDateTime)
                {
                    issues.Add(new StorageScanIssue(file.FullPath, "The file changed after inventory; duplicate checking skipped it."));
                    continue;
                }

                using var hasher = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
                await using (var stream = new FileStream(
                    file.FullPath,
                    FileMode.Open,
                    FileAccess.Read,
                    FileShare.Read,
                    BufferSize,
                    FileOptions.Asynchronous | FileOptions.SequentialScan))
                {
                    var buffer = ArrayPool<byte>.Shared.Rent(BufferSize);
                    try
                    {
                        while (true)
                        {
                            var read = await stream.ReadAsync(buffer.AsMemory(0, buffer.Length), cancellationToken);
                            if (read == 0)
                                break;

                            hasher.AppendData(buffer, 0, read);
                        }
                    }
                    finally
                    {
                        ArrayPool<byte>.Shared.Return(buffer);
                    }
                }

                var after = new FileInfo(file.FullPath);
                after.Refresh();
                if (!after.Exists || after.Length != file.Length || after.LastWriteTimeUtc != before.LastWriteTimeUtc)
                {
                    issues.Add(new StorageScanIssue(file.FullPath, "The file changed while it was being hashed; duplicate checking skipped it."));
                    continue;
                }

                var digest = Convert.ToHexString(hasher.GetHashAndReset());
                var key = (file.Length, digest);
                if (!hashes.TryGetValue(key, out var matchingFiles))
                {
                    matchingFiles = new List<StorageFileEntry>();
                    hashes.Add(key, matchingFiles);
                }

                matchingFiles.Add(file);
                filesHashed++;
                bytesHashed = checked(bytesHashed + file.Length);
                progress?.Report(new StorageDuplicateProgress(file.FullPath, filesHashed, candidates.Length, bytesHashed));
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception exception) when (IsExpectedFileException(exception))
            {
                issues.Add(new StorageScanIssue(file.FullPath, "The file could not be read for duplicate checking with the current permissions or availability."));
            }
        }

        var groups = hashes
            .Where(pair => pair.Value.Count > 1)
            .Select(pair =>
            {
                var matchingFiles = pair.Value
                    .OrderBy(file => file.FullPath, pathComparer)
                    .ToArray();

                var reclaimableBytes = checked(pair.Key.Length * (matchingFiles.Length - 1));
                return new StorageDuplicateGroup(pair.Key.Sha256, matchingFiles, reclaimableBytes);
            })
            .OrderByDescending(group => group.ReclaimableBytes)
            .ThenBy(group => group.Files[0].FullPath, pathComparer)
            .ToArray();

        cancellationToken.ThrowIfCancellationRequested();
        return new StorageDuplicateResult(groups, issues, filesHashed, bytesHashed);
    }

    private static bool IsExpectedFileException(Exception exception) =>
        exception is UnauthorizedAccessException
            or IOException
            or SecurityException
            or ArgumentException
            or NotSupportedException;
}
