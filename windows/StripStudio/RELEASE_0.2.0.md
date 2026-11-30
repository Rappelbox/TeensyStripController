# Strip Studio 0.2.0 – DOF-first Effect Manager (preview)

This development release adds a data-driven effect catalog without changing firmware 1.5 or the serial protocol.

## Run on Windows 10/11
1. Download the source of this branch as a ZIP and extract it to a writable directory.
2. Open `windows/StripStudio` and run `Start.cmd`.
3. Windows .NET Framework 4.x and its C# compiler are required. The script compiles `StripStudio.cs` and `EffectEngine.cs` into `StripStudio-0.2.0.exe`.
4. Select a target in **Playback & tests**, then go to **DOF Effects**, select an enabled effect and click **Play selected**.
5. USB connection is optional for preview. Select the COM port and connect only when ready. The port is released on exit.

## Effect manager
- Six built-in, **DOF-inspired** primitives: Color, Matrix Shift, Matrix Flicker, Fade On/Off, Chase, Wave.
- Built-ins cannot be removed. Their parameters and enabled flags are in-memory settings for this preview.
- **Install .effect.xml**: load a declarative effect preset. New IDs must be unique.
- **Export selected**: save an editable XML preset.
- **Remove custom**: delete an installed preset. Definitions live in `Effects/`.
- Uncheck to disable an effect for the current application session.

## Important limits
The primitives in this release are **not** the original DOF algorithms or a complete DOF configuration importer. DOF remains the primary design reference. DOF INI parsing, original event syntax, bitmap/shapes and composition are future features. No WLED port is included. This release does not import arbitrary DLLs or executable code.

No conversion or changes to `profile.xml` are performed. Physical panel mapping and axis-correction behavior are maintained by the existing renderer. Strip targets and matrix targets are supported; GIF and text remain matrix-only. The 60 fps scheduler and firmware's 512 LEDs per physical port remain unchanged.

## Example effect XML
```xml
<?xml version="1.0" encoding="utf-8"?>
<StudioEffect>
  <Id>custom.blue-chase</Id>
  <Name>Blue Chase</Name>
  <Source>Custom</Source>
  <Kind>Chase</Kind>
  <Enabled>true</Enabled>
  <MatrixOnly>false</MatrixOnly>
  <Speed>140</Speed>
  <ColorR>0</ColorR>
  <ColorG>100</ColorG>
  <ColorB>255</ColorB>
</StudioEffect>
```

Supported kinds: `Color`, `Shift`, `Flicker`, `Fade`, `Chase`, `Wave`. Speed 1–500, colors 0–255. Preset files are limited to 64 KiB and validated before installation.

## Smoke-test checklist
1. Build and run offline; confirm version 0.2.0 in title bar.
2. In DOF Effects, choose each effect and play; inspect horizontal/vertical motion on a multi-panel matrix.
3. Export a built-in effect, change Id and Name, reimport and play.
4. Disable an effect and verify it cannot start. Remove a custom effect; restart and confirm removal.
5. Verify original wiring, first LEDs, text, GIF, port layouts, USB connect/disconnect and All off.
6. Test with hardware before merging into the production branch.

**Status**: source implementation, not yet verified by a Windows compiler or physical Teensy.

## DOF implementation increment (November 30, 2026)

- Source reference: `Rappelbox/DirectOutput`, `DirectOutput/FX/MatrixFX/`.
- Added **DOF Matrix Plasma** with the core original DOF plasma position equation (30 ms step timing) and original blue/olive blending colors. It is an adaptation for live preview, not full DOF runtime parity.
- Changed Matrix Shift movement speed semantics to DOF-style percent-of-effect-area per second. Reverse direction supported.
- Added Flicker density and duration controls; note that the current per-pixel deterministic flicker scheduler is **not the original DOF random-object scheduler**.
- In **DOF Effects**, users can adjust Speed (1–10000), Density (0–100%), Plasma Scale (1–1000), Flicker min/max time (1–60000 ms), Reverse and Effect color. These values apply to the selected effect in the running session and may be saved by exporting its XML. Built-in presets are reset when reopening the program.
- Defaults: DOF Shift 200; DOF Plasma speed 100, scale 100, density 100.
- GIF, bitmap, shape, trigger/event playback, source-accurate DOF composition and general INI import remain outside this increment.

### Regression checklist

1. On Windows run `Start.cmd` after deleting the previously compiled `StripStudio-0.2.0.exe` so both C# sources are recompiled.
2. Select **DOF Effects**, choose **DOF Matrix Plasma**, and click **Play selected**. The tab should remain selected; the preview should animate.
3. Try Shift direction/reverse and speed; Flicker density 0 vs 100; Plasma density and scale.
4. Export an effect preset, give it a unique ID, install it, select and remove it.
5. Recheck ordinary playback, matrix physical path, disconnect, All off, GIF and 8/16 pixel text.

Compilation and connected-hardware testing are not yet independently verified for this incremental change.
