# ClearSpace

**A safer, clearer way to understand and reclaim disk space on Windows.**

ClearSpace is a Windows-first storage intelligence and cleanup application. It is designed to explain where storage is going, surface actionable opportunities, and keep the user in control of every destructive operation.

> Status: Early development. The repository currently contains the project plan and architecture direction. Cleanup functionality is not yet implemented.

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

- [ ] Establish the solution structure and automated build/test workflow
- [ ] Implement cancellable filesystem inventory with permission-safe error handling
- [ ] Add folder aggregation and largest-file analysis
- [ ] Add hash-confirmed duplicate detection
- [ ] Build a review-first cleanup planner
- [ ] Add safe Recycle Bin integration and operation reporting
- [ ] Add interactive storage visualization and polished desktop UX

## Development

The application is under active development. Do not use this project to delete files or rely on it for cleanup until the relevant functionality is implemented, tested, and documented.

## License

License to be selected before public distribution.
