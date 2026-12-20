using ClearSpace.Core;

var tests = new (string Name, Func<Task> Run)[]
{
    ("folder totals include direct files and descendants", TestFolderTotals),
    ("empty roots return no folder summaries", TestEmptyRoots),
    ("files outside the selected root are excluded", TestRootBoundary),
    ("overlapping selected roots retain correct parent totals", TestOverlappingRoots),
    ("scanner inventories files and reports progress", TestScanner),
    ("scanner skips symbolic-link directories", TestScannerSkipsReparsePoints),
    ("scanner honors cancellation", TestCancellation),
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

static Task TestOverlappingRoots()
{
    var root = Path.Combine(Path.GetTempPath(), "clearspace-tests", "overlap");
    var child = Path.Combine(root, "child");
    var scan = new StorageScanResult(
        new[]
        {
            Entry(Path.Combine(root, "top.txt"), 10),
            Entry(Path.Combine(child, "nested.txt"), 25),
        },
        Array.Empty<StorageScanIssue>(), 0, 0);

    var summaries = StorageFolderAggregator.Aggregate(scan, new[] { root, child });
    var rootSummary = Find(summaries, root);
    var childSummary = Find(summaries, child);
    Equal(2L, rootSummary.TotalFileCount, "parent total file count");
    Equal(35L, rootSummary.TotalBytes, "parent total bytes");
    Equal(1L, childSummary.TotalFileCount, "child total file count");
    Equal(25L, childSummary.TotalBytes, "child total bytes");
    return Task.CompletedTask;
}

static Task TestEmptyRoots()
{
    var scan = new StorageScanResult(Array.Empty<StorageFileEntry>(), Array.Empty<StorageScanIssue>(), 0, 0);
    Equal(0, StorageFolderAggregator.Aggregate(scan, Array.Empty<string>()).Count, "empty roots");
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

static async Task TestScannerSkipsReparsePoints()
{
    var temp = Path.Combine(Path.GetTempPath(), "clearspace-tests", Guid.NewGuid().ToString("N"));
    var root = Path.Combine(temp, "root");
    var outside = Path.Combine(temp, "outside");
    Directory.CreateDirectory(root);
    Directory.CreateDirectory(outside);
    var link = Path.Combine(root, "linked");
    try
    {
        await File.WriteAllTextAsync(Path.Combine(root, "inside.txt"), "inside");
        await File.WriteAllTextAsync(Path.Combine(outside, "outside.txt"), "outside");
        Directory.CreateSymbolicLink(link, outside);

        var result = await new StorageScanner().ScanAsync(new[] { root });
        Equal(1, result.Files.Count, "only the file inside the selected folder should be discovered");
        True(result.Files.All(file => file.FullPath.StartsWith(root, StringComparison.OrdinalIgnoreCase)), "the scanner must not return files from the link target");
        True(result.PathsSkipped >= 1, "the symbolic link should be counted as skipped");
    }
    finally
    {
        if (Directory.Exists(link)) Directory.Delete(link);
        if (Directory.Exists(root)) Directory.Delete(root, recursive: true);
        if (Directory.Exists(outside)) Directory.Delete(outside, recursive: true);
        if (Directory.Exists(temp)) Directory.Delete(temp, recursive: true);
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

static StorageFileEntry Entry(string path, long length) =>
    new(path, Path.GetFileName(path), length, DateTimeOffset.UnixEpoch);

static StorageFolderSummary Find(IReadOnlyList<StorageFolderSummary> summaries, string path) =>
    summaries.Single(item => string.Equals(item.FullPath, Path.TrimEndingDirectorySeparator(Path.GetFullPath(path)), StringComparison.OrdinalIgnoreCase));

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
