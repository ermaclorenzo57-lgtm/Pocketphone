# Test ledger
All hardware checks NOT RUN. CI status must be checked separately; no fabricated results.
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
