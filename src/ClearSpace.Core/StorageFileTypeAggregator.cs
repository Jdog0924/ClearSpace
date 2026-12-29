namespace ClearSpace.Core;

/// <summary>A read-only summary of files sharing a normalized extension.</summary>
public sealed record StorageFileTypeSummary(
    string Extension,
    long FileCount,
    long TotalBytes);

/// <summary>
/// Groups an existing inventory by file extension. This operation uses only the
/// scan result and never reopens, moves, or modifies files.
/// </summary>
public static class StorageFileTypeAggregator
{
    public const string NoExtensionLabel = "[No extension]";

    public static IReadOnlyList<StorageFileTypeSummary> Aggregate(StorageScanResult scan)
    {
        ArgumentNullException.ThrowIfNull(scan);

        return scan.Files
            .Where(file => file.Length >= 0)
            .GroupBy(GetExtension, StringComparer.OrdinalIgnoreCase)
            .Select(group => new StorageFileTypeSummary(
                group.Key,
                group.LongCount(),
                group.Aggregate(0L, (total, file) => checked(total + file.Length))))
            .OrderByDescending(summary => summary.TotalBytes)
            .ThenBy(summary => summary.Extension, StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }

    private static string GetExtension(StorageFileEntry file)
    {
        var name = Path.GetFileName(file.Name);
        if (name.StartsWith(".", StringComparison.Ordinal) && name.IndexOf('.', 1) < 0)
            return NoExtensionLabel;

        var extension = Path.GetExtension(name);
        return string.IsNullOrEmpty(extension)
            ? NoExtensionLabel
            : extension.ToUpperInvariant();
    }
}
