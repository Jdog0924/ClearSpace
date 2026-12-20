# Security Policy

## Status and scope

ClearSpace is early-development Windows storage software. The current core performs a read-only inventory of explicitly selected folders. It does not delete, move, or modify files. The supported development line is `main`.

## Report a vulnerability

Do not publish exploit details in a public issue. Use GitHub's private vulnerability reporting feature from the repository's **Security** tab when enabled. Otherwise contact the repository owner privately through GitHub before disclosure.

## Initial review findings

- The inspected scanner skips reparse points, catches expected filesystem access errors, supports cancellation, and does not perform destructive operations. Preserve these safeguards.
- Scans can encounter very large directory trees, changing files, inaccessible paths, and unusual filesystem entries. Keep cancellation responsive and avoid unbounded memory growth as the product expands.
- Folder aggregation operates on scan results and must continue to enforce selected-root boundaries. Never trust a path or cleanup target merely because it came from a UI selection.
- No cleanup or deletion feature is currently implemented. Do not add permanent deletion until a separate review-first planner, protected-path rules, confirmation, and recovery strategy are implemented.

## Required controls before cleanup features ship

- Use canonical path containment checks and re-check file identity, attributes, and scope immediately before an operation.
- Protect Windows, recovery, application, and user-critical locations by default.
- Prefer Recycle Bin or another recoverable operation; show exact paths and estimated bytes before confirmation.
- Never follow junctions or symbolic links outside the selected scope.
- Test cancellation, permission errors, long paths, reparse points, race conditions, and failure recovery.
- Collect no filesystem inventory remotely unless a clear purpose, consent, minimization, and retention policy are designed.

Only test systems and accounts you own or are explicitly authorized to assess.
