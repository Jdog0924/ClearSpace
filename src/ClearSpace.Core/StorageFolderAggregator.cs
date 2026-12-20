namespace ClearSpace.Core;

/// <summary>
/// Summarizes the files from a completed inventory without touching the filesystem.
/// Totals include descendants; direct totals count only files immediately in a folder.
/// </summary>
public sealed record StorageFolderSummary(
    string FullPath,
    long DirectFileCount,
    long DirectBytes,
    long TotalFileCount,
    long TotalBytes);

/// <summary>Builds a folder tree from an existing scan result.</summary>
public static class StorageFolderAggregator
{
    public static IReadOnlyList<StorageFolderSummary> Aggregate(
        StorageScanResult scan,
        IEnumerable<string> selectedRoots)
    {
        ArgumentNullException.ThrowIfNull(scan);
        ArgumentNullException.ThrowIfNull(selectedRoots);

        var roots = selectedRoots
            .Where(path => !string.IsNullOrWhiteSpace(path))
            .Select(Path.GetFullPath)
            .Select(Path.TrimEndingDirectorySeparator)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderByDescending(path => path.Length)
            .ToArray();

        if (roots.Length == 0)
            return Array.Empty<StorageFolderSummary>();

        var folders = new Dictionary<string, FolderTotals>(StringComparer.OrdinalIgnoreCase);
        foreach (var root in roots)
            folders.TryAdd(root, new FolderTotals(root));

        foreach (var file in scan.Files)
        {
            if (file.Length < 0)
                continue;

            var fullPath = Path.GetFullPath(file.FullPath);
            var directory = Path.GetDirectoryName(fullPath);
            if (directory is null)
                continue;

            var containingRoots = roots
                .Where(root => IsWithinRoot(Path.TrimEndingDirectorySeparator(directory), root))
                .ToArray();
            var countedFoldersForFile = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var matchingRoot in containingRoots)
            {
                var current = Path.TrimEndingDirectorySeparator(directory);
                while (IsWithinRoot(current, matchingRoot))
                {
                    if (!folders.TryGetValue(current, out var totals))
                    {
                        totals = new FolderTotals(current);
                        folders.Add(current, totals);
                    }

                    if (countedFoldersForFile.Add(current))
                    {
                        totals.TotalFileCount = checked(totals.TotalFileCount + 1);
                        totals.TotalBytes = checked(totals.TotalBytes + file.Length);

                        if (string.Equals(current, Path.TrimEndingDirectorySeparator(directory), StringComparison.OrdinalIgnoreCase))
                        {
                            totals.DirectFileCount = checked(totals.DirectFileCount + 1);
                            totals.DirectBytes = checked(totals.DirectBytes + file.Length);
                        }
                    }

                    if (string.Equals(current, matchingRoot, StringComparison.OrdinalIgnoreCase))
                        break;

                    var parent = Path.GetDirectoryName(current);
                    if (parent is null || string.Equals(parent, current, StringComparison.OrdinalIgnoreCase))
                        break;

                    current = Path.TrimEndingDirectorySeparator(parent);
                }
            }
        }

        return folders.Values
            .Select(folder => new StorageFolderSummary(
                folder.FullPath,
                folder.DirectFileCount,
                folder.DirectBytes,
                folder.TotalFileCount,
                folder.TotalBytes))
            .OrderBy(folder => folder.FullPath, StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }

    private static bool IsWithinRoot(string path, string root)
    {
        var relative = Path.GetRelativePath(root, path);
        return !Path.IsPathRooted(relative)
            && relative != ".."
            && !relative.StartsWith(".." + Path.DirectorySeparatorChar, StringComparison.Ordinal)
            && !relative.StartsWith(".." + Path.AltDirectorySeparatorChar, StringComparison.Ordinal);
    }

    private sealed class FolderTotals(string fullPath)
    {
        public string FullPath { get; } = fullPath;
        public long DirectFileCount { get; set; }
        public long DirectBytes { get; set; }
        public long TotalFileCount { get; set; }
        public long TotalBytes { get; set; }
    }
}
