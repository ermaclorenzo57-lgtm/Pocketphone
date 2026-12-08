# Four-phase roadmap
## 1 — v0.1 Foundation
Parallel: Windows WPF launcher, stock scrcpy/ADB integration, user-authorized pairing and local discovery, security review, hardware testing. Gate: Windows build and unit tests pass; one-hour wireless panel-off session on Infinix Note 40 5G with input, audio, stop and reconnect checks. If panel-off fails, disclose and do not mark supported.
## 2 — v0.5 Full features
Parallel Windows: opt-in reverse tethering through USB Relay (v0.3 preview), direct USB and experimental USB tether network path (v0.2 preview within Phase 2, not another phase), presets, recording, UI polish, device recovery and permission-aware clipboard. Android: Kotlin companion using MediaProjection with consent, hardware H.264, approved Accessibility gestures and playback capture; secure pairing and foreground service. Establish authenticated transport and capability schema before enabling remote input. Gate: both modes independently work, known limits surfaced.
## 3 — v0.9 Integration
Unified UI, measured latency/CPU/RAM/battery, reconnect, secure pairing/revocation tests, OEM and Windows compatibility, soak testing. Gate: no critical bugs and measured supported features.
## 4 — v1.0 Release
Installer, portable build, signed APK where appropriate, licenses, reproducible CI, documentation and compatibility report. Gate: release smoke tests and verified claims.
No fixed dates. Phase 1 prototype is not a completed milestone.
