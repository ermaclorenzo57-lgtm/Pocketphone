# PocketPhone v0.1 — Phase 1 prototype

Windows launcher for an explicitly authorized Android phone on the same trusted local network. Uses stock scrcpy with wireless ADB; no APK, root, paid API or cloud relay needed.

## Run
1. Download a recent Windows x64 scrcpy release with keep-active support from https://github.com/Genymobile/scrcpy/releases and extract it into a trusted folder. Keep its bundled adb, DLLs and server together.
2. Download the PocketPhone Windows artifact from Actions when its build succeeds, extract it and open PocketPhone.exe. Or install .NET 10 SDK on Windows and run `dotnet run --project src/PocketPhone`.
3. Select the scrcpy folder. On your own Android 11+ phone, enable Developer options and Wireless debugging on a trusted Wi-Fi network. Select Pair device with pairing code. Enter the displayed IPv4 address:pairing port and six-digit code; choose Pair. The pairing port differs from the connection port.
4. Refresh devices; if not discovered, enter the IP:port from the main Wireless debugging page and choose Connect. Select your own authorized wireless device.
5. Choose a preset. Start mirror. Screen-off is an explicit opt-in; the phone stays powered on and unlocked. Stop closes the visible mirror. Use the physical phone to unlock it normally if required.
6. When finished, stop, disconnect, and turn off Wireless debugging or revoke the PC on the phone.

## Limits
This is untested on real phones. Android firmware, protected content, lock state and Wi-Fi isolation may restrict operation. Audio and screen-off depend on device and engine support. ADB grants broad privileges; only pair trusted computers. Clipboard autosync is disabled. No hidden sessions, automatic pairing, network scanning, lock bypass or internet relay.

Scrcpy is Apache-2.0; upstream binaries are obtained separately by the user, not redistributed here. See [ROADMAP](ROADMAP.md), [DEVELOPMENT](DEVELOPMENT.md), [SECURITY](SECURITY.md) and [test procedure](TEST_RESULTS.md).
