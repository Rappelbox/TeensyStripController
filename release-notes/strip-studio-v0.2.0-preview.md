# Teensy Strip Studio v0.2.0 – Effect Engine & Cabinet Configurator (preview)

Windows 10/11 development preview for Teensy 4.0 and existing firmware 1.5. Extends Strip Studio with a DOF-oriented effect catalog and an interactive virtual pinball cabinet XML designer.

## Highlights
- DOF-inspired Color, Shift, Flicker, Fade, Chase, Wave and Matrix Plasma effects; editable XML effect presets.
- Interactive ten-port cabinet configuration, matrix/strip mapping, speaker-ring settings and separate Backbox/Undercab outputs.
- Create or merge cabinet.xml and export a separate Strip Studio profile.
- Dedicated wiring and RGB tests; offline preview.

## Quick start
1. Extract the complete ZIP into a writable folder.
2. Run `StripStudio-0.2.0.exe` if included, or `Start.cmd` to compile with the Windows .NET Framework 4.x C# compiler.
3. Use **DOF Effects** to preview effects. Open **Port layout → Cabinet XML Designer** for cabinet configuration.
4. Validate and back up your existing cabinet.xml before exporting; verify the result with your installed DOF release.
5. Close DOF or other serial clients before connected tests.

**Artwork limitation:** the four optional cabinet PNGs are not included in this repository or package. Install the matching artwork separately in `Assets/Cabinets` next to the executable to enable image hotspots; use the port selection controls in the meantime.

Read CABINET_DESIGNER.md and RELEASE_0.2.0.md for detailed limitations. This is not a full DOF runtime or INI importer; effect parity and physical hardware/DOF integration are not certified. Firmware and protocol are unchanged. No firmware binary is included.

License: see LICENSE.
