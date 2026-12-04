# Teensy Matrix Studio 0.3.0 (development)
Independent Windows 10/11 x64 matrix controller. Teensy 4.0, firmware 1.5, 56x8 WS2812B on port 1 or 96x16 across ports 1–3, default vertical serpentine, top-left start. No DOF integration; no changes to firmware or other apps.

## Build and run
Install the .NET 10 SDK on Windows. From this directory:
```powershell
dotnet run --project Tests
dotnet run --project App
dotnet publish App -c Release -r win-x64 --self-contained true -o publish
```
Run publish/MatrixStudio.exe; keep the accompanying files and languages directory. No installer required. Offline preview works without hardware. Select the Teensy COM port explicitly; connection clears all ten outputs and sets the common strip length to 448 or 512 according to the selected profile. Do not attach this app to a controller currently used by other software. Start at low brightness. Verify RGB order and the first/second/last pixels. FPS is acknowledged frame throughput, not a physical measurement.

## Development status
0.1.0 implements fixed mapping, protocol handshake, bounded latest-frame mailbox, test patterns, offline preview and basic EN/DE INI localization. 0.2.0 adds static text, four scroll directions, built-in pixel fonts (5x7 and resampled 4x6/3x5), Windows font selection with size/bold/italic, spacing, alignment, RGB hex colors, background, two-color gradients and animated rainbow/gradient. Pixel fonts use uppercase glyphs and fallback question marks; Windows fonts support additional characters according to installed fonts. Vertical scrolling moves a single-line text mask. Other animation effects, playlists, overlay and virtual COM are deferred. Firmware and application updates deferred. External protocol is assumed to match existing firmware until confirmed. The existing firmware version response does not prove the board model; only Teensy 4.0 is supported. A protocol fault stops the session; reconnect manually. Last displayed LEDs may remain lit after disconnect or fault.

## Text usage
Choose a font, enter text and press Start text. Enter colors as #RRGGBB; invalid entries are outlined and retain the last valid color. Pixel fonts have fixed height; Windows fonts support 3–8 pixel height. Stop text selects the black test pattern. The preview and USB output use the same rendered frame.

## 0.2.1 matrix profiles and backgrounds
Select 56 × 8 or 96 × 16 before connecting. The large profile is one logical canvas, split left-to-right into three 32 × 16 panels with 512 LEDs per port. Default wiring is vertical serpentine on each panel; horizontal serpentine and optional 180° rotation of the middle panel are available. Confirm physical mapping with the first-two/last LED pattern, which now marks each panel. Reconnect to change profiles. The 96 × 16 profile supports Windows fonts up to 16 pixels and a doubled 10 × 14 pixel font.

Backgrounds: off, solid, horizontal/vertical gradient and seamless gradient loops; ten patterns (checkerboard, horizontal/vertical/diagonal stripes, dots, grid, diamonds, zigzag, bricks, crosses); seven additional animated effects (breathing, color wave, scanner, ripples, twinkle, plasma, fire). All use independently adjustable background brightness, two RGB colors where applicable, animation speed and pattern size where applicable. Master brightness applies to both text and background. Select Background only to play without text, or Start text to compose over the background. Stop text selects black. Settings remain editable during playback. UTF-8 language files; pixel fonts normalize Unicode and replace unsupported code points with a question mark. This update does not add firmware flashing, virtual COM, playlists or a physical 60 FPS guarantee.

## 0.2.2 Professional Control
Three equal control columns for text, foreground and background, dark navy theme, centered fields and 20 WPF device-independent pixel spacing between field groups. Both master and background brightness remain visible. Each of the four color fields accepts #RRGGBB or opens an HSV picker (click its swatch, Apply or Cancel). English, German and Slovenian UTF-8 INI files are included; add a new INI file with LanguageName=... for additional languages. Slovenian Č/Š/Ž and lowercase equivalents are available in the built-in uppercase bitmap font. No changes to firmware or serial protocol.

## 0.3.0 playlists and configuration
Both 8-pixel bitmap faces (5x8, 6x8) are resampled from the existing font. The font list filters by the active matrix height; Windows font size is bounded by the matrix. Choose Text output or Background only, edit the settings, enter a scene name and duration (1–3600 s), and Add. Preview loads the selected scene and plays it. Update captures current settings; duplicate, delete, clear, move and drag reorder entries. Play playlist supports once, loop and shuffled passes, pause/resume and manual navigation. Playback locks the editor until Stop playlist; Stop and end of a one-shot list turn the output black. Maximum 100 entries. Transitions are direct; no firmware changes.

Export/Import preset (.tms-preset), playlist (.tms-playlist), or project (.tms-project), versioned UTF-8 JSON. Import validates contents before applying, stops output and requires disconnection for projects. A project includes matrix/wiring/color order but not COM port or language. Unsupported fonts are substituted on playback without changing stored entries. Window geometry, maximized state, language and last COM port are saved locally under %LOCALAPPDATA%/TeensyMatrixStudio/window.json. Restore uses the available desktop; no auto-connect. No controller storage or firmware updater in this version.
