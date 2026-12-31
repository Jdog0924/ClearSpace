namespace ClearSpace.Core;

/// <summary>Path-free, read-only overview for UI cards and storage breakdowns.</summary>
public sealed record StorageOverview(
    long FileCount, long TotalBytes, long SkippedPaths, int IssueCount,
    IReadOnlyList<StorageOverviewSlice> FileTypes)
{
    public static StorageOverview FromScan(StorageScanResult result, int maxCategories = 8)
    {
        ArgumentNullException.ThrowIfNull(result);
        if (maxCategories < 1) throw new ArgumentOutOfRangeException(nameof(maxCategories));
        var grouped = StorageFileTypeAggregator.Aggregate(result);
        var total = grouped.Sum(item => item.TotalBytes);
        var categories = grouped.Take(maxCategories).Select(item =>
            new StorageOverviewSlice(item.Extension, item.FileCount, item.TotalBytes,
                total == 0 ? 0 : (double)item.TotalBytes / total)).ToList();
        var remaining = grouped.Skip(maxCategories).ToArray();
        if (remaining.Length > 0)
        {
            var bytes = remaining.Sum(item => item.TotalBytes);
            categories.Add(new StorageOverviewSlice("Other", remaining.Sum(item => item.FileCount),
                bytes, total == 0 ? 0 : (double)bytes / total));
        }
        return new StorageOverview(grouped.Sum(item => item.FileCount), total,
            result.PathsSkipped, result.Issues.Count, categories.AsReadOnly());
    }
}

/// <summary>Fraction is a normalized visual share, never a deletion recommendation.</summary>
public sealed record StorageOverviewSlice(string Label, long FileCount, long Bytes, double Fraction);
