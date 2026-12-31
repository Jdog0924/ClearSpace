# ClearSpace

**A safer, clearer way to understand and reclaim disk space on Windows.**

ClearSpace is a Windows-first storage intelligence and cleanup application. It is designed to explain where storage is going, surface actionable opportunities, and keep the user in control of every destructive operation.

> Status: Early development. The first read-only .NET storage inventory core is now in place. There is no desktop interface or cleanup functionality yet.

## Product goals

- Scan selected drives and build a useful, navigable inventory of files and folders.
- Explain storage usage with sortable largest-item views and visual breakdowns.
- Find likely duplicate files using file size as a prefilter and cryptographic hashes for confirmation, not filenames alone.
- Identify clearly classifiable temporary data and application leftovers without treating unfamiliar files as disposable.
- Preview every cleanup action, show exact paths and reclaimed-space estimates, and require explicit confirmation.
- Keep scans cancellable, resilient to permission errors, and respectful of user privacy.

## Safety principles

1. **No automatic deletion.** Scanning and recommendations never remove files.
2. **Explicit scope.** Every cleanup preview lists the exact files and total size before confirmation.
3. **Conservative classification.** Unknown files are never labeled safe to delete.
4. **Protected locations.** Windows, system, application, profile, and recovery-critical locations receive conservative handling.
5. **Reversibility where practical.** Prefer moving eligible items to the Recycle Bin over permanent deletion.
6. **Transparent results.** Report skipped paths, errors, and actual outcomes.

## Planned technology

- C# and modern .NET
- Windows desktop UI
- A modular scanning and analysis core, separated from the UI
- Unit tests for classification, duplicate detection, and cleanup planning

The exact UI framework and supported Windows versions will be finalized as implementation begins.

## Development roadmap

- [x] Establish the initial .NET 8 core project structure
- [x] Implement cancellable, read-only filesystem inventory with permission-safe error handling and reparse-point skipping
- [x] Add a dependency-free core test harness and GitHub Actions build/test workflow (hosted run #2 passed)
- [x] Provide a largest-files query from the inventory result
- [x] Add read-only folder aggregation with direct and descendant totals
- [x] Add hash-confirmed duplicate detection
- [x] Add read-only file-type aggregation with normalized extensions, extensionless files, counts, and byte totals
- [ ] Build a review-first cleanup planner
- [ ] Add safe Recycle Bin integration and operation reporting
- [x] Provide a path-free overview with normalized storage shares for future charts
- [ ] Add interactive storage visualization and polished desktop UX

## Development

The `src/ClearSpace.Core` library scans explicitly selected folders, reports discovered files and inaccessible paths, supports cancellation and progress reporting, skips reparse points rather than following junctions or symbolic links, calculates direct plus descendant folder usage from scan results, and identifies byte-for-byte duplicate files using size grouping followed by streamed SHA-256 hashing. It also groups inventory results by normalized file extension and reports file counts and byte totals without reopening or modifying files. It does not delete, move, or modify files. A dependency-free test harness and GitHub Actions workflow have been added. Hosted workflow run #2 completed successfully on December 10, 2026, including the .NET 8 core build and all five core checks. A local .NET SDK build has not been run in this environment. Folder aggregation is a pure in-memory operation over scan results and does not access or modify the filesystem. Do not use this project to delete files or rely on it for cleanup until the relevant functionality is implemented, tested, and documented.

## License

License to be selected before public distribution.
