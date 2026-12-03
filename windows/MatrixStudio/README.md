# Teensy Matrix Studio 0.1.0 (development)
Independent Windows 10/11 x64 matrix controller. Teensy 4.0, firmware 1.5, 56x8 WS2812B on port 1, vertical serpentine, top-left start. No DOF integration; no changes to firmware or other apps.

## Build and run
Install the .NET 10 SDK on Windows. From this directory:
```powershell
dotnet run --project Tests
dotnet run --project App
dotnet publish App -c Release -r win-x64 --self-contained true -o publish
```
Run publish/MatrixStudio.exe; keep the accompanying files and languages directory. No installer required. Offline preview works without hardware. Select the Teensy COM port explicitly; connection clears all ten outputs and sets the common strip length to 448. Do not attach this app to a controller currently used by other software. Start at low brightness. Verify RGB order and the first/second/last pixels. FPS is acknowledged frame throughput, not a physical measurement.

## Development status
0.1.0 implements fixed mapping, protocol handshake, bounded latest-frame mailbox, test patterns, offline preview and basic EN/DE INI localization. This does not yet include text rendering, animations, playlists, overlay or virtual COM. Firmware and application updates deferred. External protocol is assumed to match existing firmware until confirmed. The existing firmware version response does not prove the board model; only Teensy 4.0 is supported. A protocol fault stops the session; reconnect manually. Last displayed LEDs may remain lit after disconnect or fault.
