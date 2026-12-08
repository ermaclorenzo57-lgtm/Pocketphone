# Test ledger
Initial owner-reported v0.1.1 tests recorded below; remaining hardware checks NOT RUN. CI status must be checked separately; no fabricated results.
## Automated
`dotnet run --project tests/PocketPhone.Tests -c Release` (validation, device parser and command args)
`dotnet publish src/PocketPhone/PocketPhone.csproj -c Release -r win-x64 --self-contained true` (Windows runner).
## Owner device acceptance
Record model, OS/XOS, scrcpy version, PC OS and network; do not record pairing codes or private screenshots.
- Pair with correct code; wrong/expired code rejected; no automatic mirror.
- Select authorized wireless device; refresh and manual connect; verify no other phone selected.
- Mirror and resize; test typing and tapping in a harmless app.
- With explicit opt-in, darken physical panel; verify mirror responds for 60 minutes on battery. Lock manually, confirm normal lock protection. Stop and restore physical display normally.
- Audio on/off, three presets, no clipboard autosync. Protected content may be unavailable.
- Wi-Fi interruption and manual reconnect; no silent restart. Stop, close controller, verify mirror exits; disconnect and revoke PC on phone.
- Record CPU/RAM, latency and battery consumption only if measured.
Phase 1 gate remains open until successful evidence.

## Owner reports (v0.1.1, 2026-12-08)
Launch and bundled engine detection: screenshot confirmed. Pairing, wireless mirror, remote control and display-off (not locking) reported working by owner. Power-button lock showed black mirror. No measured latency, audio confirmation or one-hour soak evidence.
## Wired comparison (v0.2) — NOT RUN
- Direct USB: select one owner-authorized phone; refresh; verify mirror, audio and panel-off; unplug and confirm visible session exits. Test denied approval, unauthorized/offline/multiple phones, and ensure Wi-Fi device is not silently chosen.
- Tether: enable tethering manually; confirm route estimate indicates USB/RNDIS adapter rather than Wi-Fi; verify reachable authorized private endpoint. If not reachable, report unsupported on tested firmware and use direct USB.
- Compare all supported transports with Balanced preset and same app, screen state and PC load. Record actual end-to-end input/display latency if measured, dropped frames, PC CPU and RAM, and interruptions. No numerical claims before measurement.

## Reverse tethering v0.3 — NOT RUN on hardware
Verify pinned archive/inner files at CI and runtime; reject modified files. Direct USB approval and Android VPN consent (deny each). Turn off Wi-Fi/mobile data and load a benign site; test UDP and IPv4. Confirm LAN/localhost isolation, one selected phone, stop mirroring independently from internet sharing, 60-minute simultaneous screen-off run, unplug/replug (manual retry), close app and check VPN cleanup, crash/denial, measure actual CPU/RAM and latency. No automatic recovery or IPv6 claims. Do not send device keys or private traffic in test records.
