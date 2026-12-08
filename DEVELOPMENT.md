# Development checkpoint — 2026-12-08
Phase 1 / v0.1 — in progress.
Implemented source: native WPF controller, explicit wireless pairing, mDNS display and device list, manual connect, floating scrcpy session, screen-off opt-in, three presets, audio option, stop/disconnect. Separate core validation and deterministic console tests; Windows CI workflow proposed. Stock upstream engine is user-supplied. Standard mode not started.
Architecture: separate WPF controller and stock scrcpy window; no custom renderer or APK yet. .NET 10 Windows x64 selected; exact OS compatibility to be tested.
Verification: source authored; CI and physical-device checks NOT RUN at authoring. Inspect Actions for actual build outcomes. No latency/battery claims. No upstream binaries committed.
Next: validate build, obtain compatible scrcpy from official releases, test on owner-authorized Infinix with the procedure in TEST_RESULTS.md; record firmware, engine version and outcomes. Fix defects before Phase 2.

## v0.1.1 — 2026-12-08
User screenshot confirms v0.1 launched on Windows. Uploaded Scrcpy 5.0.1 archive hash matches upstream. CI downloads the exact official archive, verifies hash, extracts all engine files, preserves LICENSE.txt, runs scrcpy --version and packages dist/engine/scrcpy. Launcher auto-detects engine; manual fallback retained. New CI and phone checks pending. Distribution licensing review pending before public release. Next: check CI, launch bundled version, pair own phone and complete Phase 1 acceptance tests.
