# ADR-001: stock scrcpy first
WPF (.NET 10, win-x64) -> validated process adapter -> official scrcpy/ADB -> authorized wireless debugging -> Android.
Use stock renderer in a separate resizable window. Pair via native adb TLS pairing; use adb mDNS listing and connected-device listing. Manual private IPv4 fallback. No custom APK in Phase 1. No network relay or privileged setting changes. UI foreground only.
Phase 2 Standard mode: Android Kotlin, consent-based MediaProjection, MediaCodec H.264, optional accessibility and playback audio, authenticated TLS with peer pinning. Panel stays on/dim; no bypass. Keep transport and renderer interface independent until tested.
References: https://developer.android.com/tools/adb ; https://github.com/Genymobile/scrcpy/blob/master/doc/device.md ; https://github.com/Genymobile/scrcpy/blob/master/doc/window.md ; Claude's supplied architecture report (8 Dec 2026), sections 1, 6–12. Upstream docs verified for flags; real compatibility not verified.

## ADR-002: transport selection
Direct USB: use adb physical-device selector and ready list, then explicit serial targeting. Network mode remains modern wireless pairing. Experimental tether mode uses the same authorized network path with a Windows UDP socket local-route estimate (no datagram sent), rather than claiming to force a tether interface. No legacy TCP debugging or route mutation. Sources: https://developer.android.com/tools/adb and https://github.com/Genymobile/scrcpy/blob/master/doc/connection.md.

## ADR-003: reverse tether preview
Separate child daemon USB Relay 0.4.0-alpha.1, exact tagged stdio protocol (settings/connect/shutdown and snapshot/result). Use bundled ADB path, selected physical USB serial, explicit user approval, verified APK and daemon, LAN and autoConnect disabled. Use persistent upstream DPAPI state for pinned phone identity. No startup or background restore. Local USB VPN path is distinct from cloud relay. Keep mirror and relay lifecycles separate. Source: https://github.com/enesoglu/android-usb-reverse-tethering/tree/v0.4.0-alpha.1 . Hardware verification pending.
