# PocketPhone v0.3 — Phase 2 development preview

Windows launcher for an explicitly authorized Android phone over a trusted local network or direct USB. Uses stock scrcpy with authorized ADB; no root, paid API or cloud relay needed. Optional PC internet sharing installs the USB Relay companion APK.

## Run
1. Download the PocketPhone v0.3 Windows artifact from Actions after the build succeeds. Extract the entire ZIP; keep the engine folder and runtime files together.
2. Open PocketPhone.exe. It should show Built-in engine: Scrcpy 5.0.1. For source-only development, an official scrcpy folder can be selected manually.
3. Choose Wireless Wi-Fi mode. On your own Android 11+ phone, enable Developer options and Wireless debugging on a trusted Wi-Fi network. Select Pair device with pairing code. Enter the displayed IPv4 address:pairing port and six-digit code; choose Pair. The pairing port differs from the connection port.
4. Refresh devices; if not discovered, enter the IP:port from the main Wireless debugging page and choose Connect. Select your own authorized wireless device.
5. Choose a preset. Start mirror. Screen-off is an explicit opt-in; the phone stays powered on and unlocked. Stop closes the visible mirror. Use the physical phone to unlock it normally if required.
6. When finished, stop, disconnect, and turn off Wireless debugging or revoke the PC on the phone.

## Limits
User confirmed initial wireless mirroring, remote control and panel-off functionality on their phone in v0.1.1; wired modes remain untested. Android firmware, protected content, lock state and Wi-Fi isolation may restrict operation. Audio and screen-off depend on device and engine support. ADB grants broad privileges; only pair trusted computers. Clipboard autosync is disabled. No hidden sessions, automatic pairing, network scanning, lock bypass or internet relay.

The prototype package includes the pinned official Scrcpy Windows archive contents and upstream license. See THIRD_PARTY.md for provenance and the remaining public-distribution licensing review. See [ROADMAP](ROADMAP.md), [DEVELOPMENT](DEVELOPMENT.md), [SECURITY](SECURITY.md) and [test procedure](TEST_RESULTS.md).

## Direct USB (new)
Stop the existing mirror. Connect exactly one personally owned phone using a USB data cable. Enable USB debugging on Android and approve the trust dialog on the phone only for your PC. Choose Direct USB, Refresh connected devices, explicitly select the serial, then Start visible mirror. No wireless pairing or tethering is required. Stop and unplug when finished; disable debugging or revoke trust as appropriate.

## USB tethering (experimental)
The cable creates a local network adapter, but Android's wireless debugging may still require Wi-Fi and may not be reachable through that adapter. Keep the Android-authorized connection; use the modern private IP:port shown in settings, never legacy port 5555. Choose USB tethering, enter the authorized address, Check network route, Connect, select the IP endpoint, and review the adapter estimate at Start. If Windows reports Wi-Fi or the phone refuses connection, tethering has not been established; use Direct USB instead. No routes or phone settings are changed automatically. Tethering can share mobile data; avoid unintended charges.

## PC internet sharing over Direct USB (experimental)
Select Direct USB and one authorized phone, then Start PC internet sharing. Read the warning and approve on both devices. USB Relay may install its signed companion APK; open it on the phone, tap Connect and approve Android's VPN dialog. Turn off phone Wi-Fi/mobile data only for the test, then browse a non-sensitive site. Start/stop the mirror independently. Stop sharing before unplugging; the phone may return to mobile data. Existing VPN may be replaced. IPv4 TCP/UDP only, no general IPv6/ICMP, LAN access off, no automatic reconnect. No separate download for the packaged build. If problems occur, stop the relay and disconnect VPN in Android settings. Unsigned alpha engine; do not disable Windows security. Compatibility, throughput and simultaneous operation NOT TESTED.
