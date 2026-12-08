# ADR-001: stock scrcpy first
WPF (.NET 10, win-x64) -> validated process adapter -> official scrcpy/ADB -> authorized wireless debugging -> Android.
Use stock renderer in a separate resizable window. Pair via native adb TLS pairing; use adb mDNS listing and connected-device listing. Manual private IPv4 fallback. No custom APK in Phase 1. No network relay or privileged setting changes. UI foreground only.
Phase 2 Standard mode: Android Kotlin, consent-based MediaProjection, MediaCodec H.264, optional accessibility and playback audio, authenticated TLS with peer pinning. Panel stays on/dim; no bypass. Keep transport and renderer interface independent until tested.
References: https://developer.android.com/tools/adb ; https://github.com/Genymobile/scrcpy/blob/master/doc/device.md ; https://github.com/Genymobile/scrcpy/blob/master/doc/window.md ; Claude's supplied architecture report (8 Dec 2026), sections 1, 6–12. Upstream docs verified for flags; real compatibility not verified.
