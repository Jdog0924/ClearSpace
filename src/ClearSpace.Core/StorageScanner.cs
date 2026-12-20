using System.Security;

namespace ClearSpace.Core;

/// <summary>
/// Performs a read-only inventory of explicitly selected folders.
/// Reparse points are skipped to avoid following junctions and symbolic links.
/// </summary>
public sealed class StorageScanner
{
    public async Task<StorageScanResult> ScanAsync(
        IEnumerable<string> roots,
        IProgress<StorageScanProgress>? progress = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(roots);

        var files = new List<StorageFileEntry>();
        var issues = new List<StorageScanIssue>();
        var pending = new Stack<string>();
        var visited = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        long directoriesVisited = 0;
        long pathsSkipped = 0;
        long bytesDiscovered = 0;

        foreach (var root in roots)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (string.IsNullOrWhiteSpace(root))
            {
                pathsSkipped++;
                issues.Add(new StorageScanIssue(root ?? string.Empty, "The selected path is empty."));
                continue;
            }

            try
            {
                var fullPath = Path.GetFullPath(root);
                if (Directory.Exists(fullPath))
                {
                    var attributes = File.GetAttributes(fullPath);
                    if ((attributes & FileAttributes.ReparsePoint) != 0)
                    {
                        pathsSkipped++;
                        issues.Add(new StorageScanIssue(fullPath, "Reparse-point folders are skipped to avoid following links outside the selected scope."));
                    }
                    else
                    {
                        pending.Push(fullPath);
                    }
                }
                else
                {
                    pathsSkipped++;
                    issues.Add(new StorageScanIssue(fullPath, "The selected folder does not exist or is unavailable."));
                }
            }
            catch (Exception exception) when (IsExpectedPathException(exception))
            {
                pathsSkipped++;
                issues.Add(new StorageScanIssue(root, "The selected path could not be resolved."));
            }
        }

        while (pending.Count > 0)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var directory = pending.Pop();
            if (!visited.Add(directory))
                continue;

            directoriesVisited++;
            try
            {
                // Re-check immediately before enumeration. A folder can be replaced
                // after it was queued, so the earlier check is not sufficient.
                var directoryAttributes = File.GetAttributes(directory);
                if ((directoryAttributes & FileAttributes.ReparsePoint) != 0)
                {
                    pathsSkipped++;
                    issues.Add(new StorageScanIssue(directory, "Reparse-point folders are skipped to avoid following links outside the selected scope."));
                    continue;
                }

                if ((directoryAttributes & FileAttributes.Directory) == 0)
                {
                    pathsSkipped++;
                    issues.Add(new StorageScanIssue(directory, "The folder changed or is no longer a directory."));
                    continue;
                }

                foreach (var path in Directory.EnumerateFileSystemEntries(directory))
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    try
                    {
                        var attributes = File.GetAttributes(path);
                        if ((attributes & FileAttributes.ReparsePoint) != 0)
                        {
                            pathsSkipped++;
                            continue;
                        }

                        if ((attributes & FileAttributes.Directory) != 0)
                        {
                            pending.Push(path);
                            continue;
                        }

                        var info = new FileInfo(path);
                        if (!info.Exists)
                        {
                            pathsSkipped++;
                            continue;
                        }

                        var length = info.Length;
                        files.Add(new StorageFileEntry(
                            info.FullName,
                            info.Name,
                            length,
                            new DateTimeOffset(info.LastWriteTimeUtc, TimeSpan.Zero)));
                        bytesDiscovered = checked(bytesDiscovered + length);
                    }
                    catch (Exception exception) when (IsExpectedPathException(exception))
                    {
                        pathsSkipped++;
                        issues.Add(new StorageScanIssue(path, "This item could not be read with the current permissions or may have changed during scanning."));
                    }
                }
            }
            catch (Exception exception) when (IsExpectedPathException(exception))
            {
                pathsSkipped++;
                issues.Add(new StorageScanIssue(directory, "This folder could not be enumerated with the current permissions or may have become unavailable."));
            }

            progress?.Report(new StorageScanProgress(
                directory, files.Count, bytesDiscovered, directoriesVisited, pathsSkipped));

            // Yield between directories so callers can keep a UI responsive.
            await Task.Yield();
        }

        cancellationToken.ThrowIfCancellationRequested();
        return new StorageScanResult(files, issues, directoriesVisited, pathsSkipped);
    }

    private static bool IsExpectedPathException(Exception exception) =>
        exception is UnauthorizedAccessException
            or IOException
            or SecurityException
            or ArgumentException
            or NotSupportedException;
}
