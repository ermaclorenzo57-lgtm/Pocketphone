# PocketPhone v0.1.1 — Phase 1 prototype

Windows launcher for an explicitly authorized Android phone on the same trusted local network. Uses stock scrcpy with wireless ADB; no APK, root, paid API or cloud relay needed.

## Run
1. Download the PocketPhone v0.1.1 Windows artifact from Actions after the build succeeds. Extract the entire ZIP; keep the engine folder and runtime files together.
2. Open PocketPhone.exe. It should show Built-in engine: Scrcpy 5.0.1. For source-only development, an official scrcpy folder can be selected manually.
3. On your own Android 11+ phone, enable Developer options and Wireless debugging on a trusted Wi-Fi network. Select Pair device with pairing code. Enter the displayed IPv4 address:pairing port and six-digit code; choose Pair. The pairing port differs from the connection port.
4. Refresh devices; if not discovered, enter the IP:port from the main Wireless debugging page and choose Connect. Select your own authorized wireless device.
5. Choose a preset. Start mirror. Screen-off is an explicit opt-in; the phone stays powered on and unlocked. Stop closes the visible mirror. Use the physical phone to unlock it normally if required.
6. When finished, stop, disconnect, and turn off Wireless debugging or revoke the PC on the phone.

## Limits
This is untested on real phones. Android firmware, protected content, lock state and Wi-Fi isolation may restrict operation. Audio and screen-off depend on device and engine support. ADB grants broad privileges; only pair trusted computers. Clipboard autosync is disabled. No hidden sessions, automatic pairing, network scanning, lock bypass or internet relay.

The prototype package includes the pinned official Scrcpy Windows archive contents and upstream license. See THIRD_PARTY.md for provenance and the remaining public-distribution licensing review. See [ROADMAP](ROADMAP.md), [DEVELOPMENT](DEVELOPMENT.md), [SECURITY](SECURITY.md) and [test procedure](TEST_RESULTS.md).
