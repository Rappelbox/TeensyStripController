# Teensy Matrix Studio v0.3.2 – Tabbed Professional Control

Independent portable Windows 10/11 x64 LED matrix controller for Teensy 4.0 with existing firmware 1.5. No DOF or virtual pinball dependency.

## Highlights
- 56 × 8 on port 1 or 96 × 16 across ports 1–3 (three 32 × 16 tiles).
- Static and scrolling text, matrix-aware pixel fonts, Windows fonts, HSV color picker and HEX input.
- Gradients, patterns, animated backgrounds, independent brightness and live preview.
- Playlists with time or cycle-based durations, direct cuts, crossfades and fades through black.
- Preset, playlist and project import/export; organized data folders; window state persistence.
- English, German and Slovenian; extensible UTF-8 language files.

## Quick start
1. Extract the entire ZIP into a writable folder and run `MatrixStudio.exe`. No separate .NET installation is needed for the self-contained build.
2. In **Device**, select the matrix profile, physical wiring, RGB order and COM port. Close other serial clients.
3. Connect at low brightness and verify the first/last LED and color test patterns.
4. Use **Home** for text and speed, **Animations** for effects, **Playlists** for sequences, and **Projects & files** to save or load configurations.

Connecting clears all ten outputs. Preview is available offline. The app targets 60 FPS; measured ACK throughput is not a physical refresh-rate guarantee. Device storage, autonomous playback, firmware flashing and serial bridging are not included. Firmware 1.5 remains unchanged.

User files are stored under data/presets, data/playlists, data/projects and data/settings, with a LocalAppData fallback. Keep the executable, runtime files and languages directory together.

License: see LICENSE.
