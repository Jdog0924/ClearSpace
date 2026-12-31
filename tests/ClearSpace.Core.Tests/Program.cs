using ClearSpace.Core;

var tests = new (string Name, Func<Task> Run)[]
{
    ("folder totals include direct files and descendants", TestFolderTotals),
    ("empty roots return no folder summaries", TestEmptyRoots),
    ("overview reports exact path-free totals and grouped shares", TestOverview),
    ("file type totals group extensions and account for extensionless files", TestFileTypeTotals),
    ("files outside the selected root are excluded", TestRootBoundary),
    ("scanner inventories files and reports progress", TestScanner),
    ("duplicate detection confirms matches with SHA-256", TestDuplicateDetection),
    ("duplicate detection honors cancellation", TestDuplicateCancellation),
    ("duplicate detection skips files removed after inventory", TestDuplicateMissingFile),
    ("scanner honors cancellation", TestCancellation),
    ("case-sensitive roots remain distinct and duplicate root spellings are deduplicated", TestCaseSensitivePaths),
};

var failures = new List<string>();
foreach (var test in tests)
{
    try
    {
        await test.Run();
        Console.WriteLine($"PASS {test.Name}");
    }
    catch (Exception exception)
    {
        failures.Add($"{test.Name}: {exception.Message}");
        Console.Error.WriteLine($"FAIL {test.Name}: {exception}");
    }
}

Console.WriteLine($"{tests.Length - failures.Count}/{tests.Length} checks passed.");
return failures.Count == 0 ? 0 : 1;

static Task TestFolderTotals()
{
    var root = Path.Combine(Path.GetTempPath(), "clearspace-tests", "root");
    var child = Path.Combine(root, "child");
    var scan = new StorageScanResult(
        new[]
        {
            Entry(Path.Combine(root, "top.txt"), 10),
            Entry(Path.Combine(child, "nested.txt"), 25),
            Entry(Path.Combine(child, "empty.txt"), 0),
        },
        Array.Empty<StorageScanIssue>(), 0, 0);

    var summaries = StorageFolderAggregator.Aggregate(scan, new[] { root });
    var rootSummary = Find(summaries, root);
    var childSummary = Find(summaries, child);

    Equal(1L, rootSummary.DirectFileCount, "root direct file count");
    Equal(10L, rootSummary.DirectBytes, "root direct bytes");
    Equal(3L, rootSummary.TotalFileCount, "root recursive file count");
    Equal(35L, rootSummary.TotalBytes, "root recursive bytes");
    Equal(2L, childSummary.DirectFileCount, "child direct file count");
    Equal(25L, childSummary.DirectBytes, "child direct bytes");
    Equal(2L, childSummary.TotalFileCount, "child recursive file count");
    Equal(25L, childSummary.TotalBytes, "child recursive bytes");
    return Task.CompletedTask;
}

static Task TestEmptyRoots()
{
    var scan = new StorageScanResult(Array.Empty<StorageFileEntry>(), Array.Empty<StorageScanIssue>(), 0, 0);
    Equal(0, StorageFolderAggregator.Aggregate(scan, Array.Empty<string>()).Count, "empty roots");
    return Task.CompletedTask;
}

static Task TestFileTypeTotals()
{
    var root = Path.Combine(Path.GetTempPath(), "clearspace-file-types");
    var scan = new StorageScanResult(
        new[]
        {
            Entry(Path.Combine(root, "notes.txt"), 12),
            Entry(Path.Combine(root, "readme.TXT"), 8),
            Entry(Path.Combine(root, "photo.png"), 40),
            Entry(Path.Combine(root, "archive"), 5),
            Entry(Path.Combine(root, ".gitignore"), 3),
            Entry(Path.Combine(root, "empty.log"), 0),
            Entry(Path.Combine(root, "invalid.bin"), -1),
        },
        Array.Empty<StorageScanIssue>(), 0, 0);

    var summaries = StorageFileTypeAggregator.Aggregate(scan);
    Equal(4, summaries.Count, "extension group count");
    Equal(".PNG", summaries[0].Extension, "largest extension group first");
    Equal(1L, summaries[0].FileCount, "PNG file count");
    Equal(40L, summaries[0].TotalBytes, "PNG bytes");
    Equal(".TXT", summaries[1].Extension, "extensions are normalized");
    Equal(2L, summaries[1].FileCount, "TXT file count");
    Equal(20L, summaries[1].TotalBytes, "TXT bytes");
    Equal("[No extension]", summaries.Single(item => item.Extension == "[No extension]").Extension, "extensionless label");
    Equal(2L, summaries.Single(item => item.Extension == "[No extension]").FileCount, "extensionless and dotfile count");
    Equal(8L, summaries.Single(item => item.Extension == "[No extension]").TotalBytes, "extensionless bytes");
    Equal(0L, summaries.Single(item => item.Extension == ".LOG").TotalBytes, "zero-byte files remain represented");
    return Task.CompletedTask;
}

static Task TestRootBoundary()
{
    var root = Path.Combine(Path.GetTempPath(), "clearspace-tests", "data");
    var sibling = root + "-backup";
    var scan = new StorageScanResult(
        new[] { Entry(Path.Combine(sibling, "outside.txt"), 99) },
        Array.Empty<StorageScanIssue>(), 0, 0);

    var summaries = StorageFolderAggregator.Aggregate(scan, new[] { root });
    Equal(1, summaries.Count, "only the selected root should appear");
    Equal(0L, summaries[0].TotalBytes, "sibling data must not be counted");
    return Task.CompletedTask;
}

static async Task TestScanner()
{
    var root = Path.Combine(Path.GetTempPath(), "clearspace-tests", Guid.NewGuid().ToString("N"));
    Directory.CreateDirectory(Path.Combine(root, "nested"));
    try
    {
        await File.WriteAllTextAsync(Path.Combine(root, "one.txt"), "hello");
        await File.WriteAllTextAsync(Path.Combine(root, "nested", "two.txt"), "world!");
        var reports = new List<StorageScanProgress>();
        var progress = new InlineProgress<StorageScanProgress>(reports.Add);

        var result = await new StorageScanner().ScanAsync(new[] { root }, progress);
        Equal(2, result.Files.Count, "discovered file count");
        Equal(11L, result.TotalBytes, "discovered bytes");
        Equal(2L, result.DirectoriesVisited, "visited directory count");
        True(reports.Count > 0, "progress should be reported");
    }
    finally
    {
        Directory.Delete(root, recursive: true);
    }
}

static async Task TestCaseSensitivePaths()
{
    if (!OperatingSystem.IsLinux())
        return;

    var parent = Path.Combine(Path.GetTempPath(), "clearspace-case", Guid.NewGuid().ToString("N"));
    var upper = Path.Combine(parent, "Data");
    var lower = Path.Combine(parent, "data");
    Directory.CreateDirectory(upper);
    Directory.CreateDirectory(lower);
    try
    {
        await File.WriteAllTextAsync(Path.Combine(upper, "upper.txt"), "a");
        await File.WriteAllTextAsync(Path.Combine(lower, "lower.txt"), "b");

        var result = await new StorageScanner().ScanAsync(new[]
        {
            upper,
            upper + Path.DirectorySeparatorChar,
            lower,
        });
        Equal(2, result.Files.Count, "both case-distinct folders should be scanned once");

        var summaries = StorageFolderAggregator.Aggregate(result, new[]
        {
            upper,
            upper + Path.DirectorySeparatorChar,
            lower,
        });
        Equal(2, summaries.Count, "case-distinct roots should remain separate");
        Equal(1L, Find(summaries, upper).TotalFileCount, "upper root file count");
        Equal(1L, Find(summaries, lower).TotalFileCount, "lower root file count");
    }
    finally
    {
        Directory.Delete(parent, recursive: true);
    }
}

static async Task TestCancellation()
{
    using var cancellation = new CancellationTokenSource();
    cancellation.Cancel();
    try
    {
        await new StorageScanner().ScanAsync(new[] { Path.GetTempPath() }, cancellationToken: cancellation.Token);
        throw new InvalidOperationException("Expected cancellation.");
    }
    catch (OperationCanceledException)
    {
        // Expected: a cancelled scan must not return a partial success result.
    }
}

static async Task TestDuplicateDetection()
{
    var root = Path.Combine(Path.GetTempPath(), "clearspace-duplicates", Guid.NewGuid().ToString("N"));
    Directory.CreateDirectory(root);
    try
    {
        var first = Path.Combine(root, "first.txt");
        var copy = Path.Combine(root, "copy.txt");
        var different = Path.Combine(root, "different.txt");
        var unique = Path.Combine(root, "unique.txt");

        await File.WriteAllTextAsync(first, "same");
        await File.WriteAllTextAsync(copy, "same");
        await File.WriteAllTextAsync(different, "else");
        await File.WriteAllTextAsync(unique, "different size");

        var entries = new[] { first, copy, different, unique }
            .Select(path =>
            {
                var info = new FileInfo(path);
                return new StorageFileEntry(
                    info.FullName,
                    info.Name,
                    info.Length,
                    new DateTimeOffset(info.LastWriteTimeUtc, TimeSpan.Zero));
            })
            .ToArray();

        var scan = new StorageScanResult(entries, Array.Empty<StorageScanIssue>(), 0, 0);
        var result = await new DuplicateFileFinder().FindAsync(scan);

        Equal(1, result.Groups.Count, "duplicate group count");
        Equal(2, result.Groups[0].Files.Count, "matching file count");
        Equal(4L, result.Groups[0].ReclaimableBytes, "reclaimable bytes");
        Equal(4L, result.TotalReclaimableBytes, "total reclaimable bytes");
        Equal(3, result.FilesHashed, "same-size candidates hashed");
        True(result.Groups[0].Sha256.Length == 64, "SHA-256 should be represented by 64 hex characters");
        Equal("same", await File.ReadAllTextAsync(first), "original file remains unchanged");
        Equal("same", await File.ReadAllTextAsync(copy), "duplicate file remains unchanged");
    }
    finally
    {
        Directory.Delete(root, recursive: true);
    }
}

static async Task TestDuplicateMissingFile()
{
    var root = Path.Combine(Path.GetTempPath(), "clearspace-missing-duplicate", Guid.NewGuid().ToString("N"));
    Directory.CreateDirectory(root);
    try
    {
        var existing = Path.Combine(root, "existing.txt");
        var removed = Path.Combine(root, "removed.txt");
        await File.WriteAllTextAsync(existing, "same");
        await File.WriteAllTextAsync(removed, "same");

        StorageFileEntry ToEntry(string path)
        {
            var info = new FileInfo(path);
            return new StorageFileEntry(
                info.FullName,
                info.Name,
                info.Length,
                new DateTimeOffset(info.LastWriteTimeUtc, TimeSpan.Zero));
        }

        var scan = new StorageScanResult(
            new[] { ToEntry(existing), ToEntry(removed) },
            Array.Empty<StorageScanIssue>(),
            0,
            0);
        File.Delete(removed);

        var result = await new DuplicateFileFinder().FindAsync(scan);
        Equal(0, result.Groups.Count, "missing file cannot form a duplicate group");
        Equal(1, result.Issues.Count, "missing file is reported");
        Equal(1, result.FilesHashed, "remaining file is still checked");
    }
    finally
    {
        Directory.Delete(root, recursive: true);
    }
}

static async Task TestDuplicateCancellation()
{
    using var cancellation = new CancellationTokenSource();
    cancellation.Cancel();
    var scan = new StorageScanResult(
        Array.Empty<StorageFileEntry>(),
        Array.Empty<StorageScanIssue>(),
        0,
        0);

    try
    {
        await new DuplicateFileFinder().FindAsync(scan, cancellationToken: cancellation.Token);
        throw new InvalidOperationException("Expected cancellation.");
    }
    catch (OperationCanceledException)
    {
        // Expected: a cancelled duplicate check must not return a partial result.
    }
}

static StorageFileEntry Entry(string path, long length) =>
    new(path, Path.GetFileName(path), length, DateTimeOffset.UnixEpoch);

static StorageFolderSummary Find(IReadOnlyList<StorageFolderSummary> summaries, string path) =>
    summaries.Single(item => string.Equals(item.FullPath, Path.TrimEndingDirectorySeparator(Path.GetFullPath(path)), OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal));

static void Equal<T>(T expected, T actual, string description)
{
    if (!EqualityComparer<T>.Default.Equals(expected, actual))
        throw new InvalidOperationException($"{description}: expected {expected}, got {actual}.");
}

static void True(bool value, string description)
{
    if (!value) throw new InvalidOperationException(description);
}

sealed class InlineProgress<T>(Action<T> report) : IProgress<T>
{
    public void Report(T value) => report(value);
}

static Task TestOverview()
{
    var root = Path.Combine(Path.GetTempPath(), "private-folder");
    var scan = new StorageScanResult(
        new[] { Entry(Path.Combine(root, "private.txt"), 80), Entry(Path.Combine(root, "photo.png"), 15), Entry(Path.Combine(root, "sound.wav"), 5) },
        new[] { new StorageScanIssue(root, "Skipped") }, 1, 1);
    var overview = StorageOverview.FromScan(scan, 1);
    Equal(100L, overview.TotalBytes, "overview total");
    Equal(3L, overview.FileCount, "overview count");
    Equal(1L, overview.SkippedPaths, "skipped paths");
    Equal("Other", overview.FileTypes[1].Label, "remaining categories");
    Equal(20L, overview.FileTypes[1].Bytes, "remaining bytes");
    Equal(1d, Math.Round(overview.FileTypes.Sum(slice => slice.Fraction), 8), "share total");
    var empty = StorageOverview.FromScan(new StorageScanResult(Array.Empty<StorageFileEntry>(), Array.Empty<StorageScanIssue>(), 0, 0));
    Equal(0L, empty.TotalBytes, "empty total");
    Equal(0, empty.FileTypes.Count, "empty slices");
    return Task.CompletedTask;
}
