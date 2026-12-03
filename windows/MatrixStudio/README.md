# Teensy Matrix Studio 0.2.0 (development)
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
0.1.0 implements fixed mapping, protocol handshake, bounded latest-frame mailbox, test patterns, offline preview and basic EN/DE INI localization. 0.2.0 adds static text, four scroll directions, built-in pixel fonts (5x7 and resampled 4x6/3x5), Windows font selection with size/bold/italic, spacing, alignment, RGB hex colors, background, two-color gradients and animated rainbow/gradient. Pixel fonts use uppercase glyphs and fallback question marks; Windows fonts support additional characters according to installed fonts. Vertical scrolling moves a single-line text mask. Other animation effects, playlists, overlay and virtual COM are deferred. Firmware and application updates deferred. External protocol is assumed to match existing firmware until confirmed. The existing firmware version response does not prove the board model; only Teensy 4.0 is supported. A protocol fault stops the session; reconnect manually. Last displayed LEDs may remain lit after disconnect or fault.

## Text usage
Choose a font, enter text and press Start text. Enter colors as #RRGGBB; invalid entries are outlined and retain the last valid color. Pixel fonts have fixed height; Windows fonts support 3–8 pixel height. Stop text selects the black test pattern. The preview and USB output use the same rendered frame.
