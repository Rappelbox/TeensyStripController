# Interactive Virtual Pinball Cabinet Configurator (preview)

Open **Port layout → Cabinet XML Designer** in Strip Studio 0.2.0.

## Ports (fixed physical order)

| Port | Function | Initial LED count |
|---|---|---:|
| 1 | Matrix 56×8 or HD matrix module 1 | 448 (legacy) |
| 2 | HD matrix module 2 | 0 |
| 3 | HD matrix module 3 | 0 |
| 4 | Playfield strip left | 0 |
| 5 | Playfield strip right | 0 |
| 6 | Speaker rings | 0 |
| 7 | Backbox | 0 |
| 8 | Undercab | 0 |
| 9 | Reserved | 0 |
| 10 | Reserved | 0 |

Click a numbered hotspot on the angled cabinet drawing. The selected port's settings appear on the right. Set its LED count, RGB sequence, and physical direction. For matrix ports 1–3, set width and height, including the 56×8 / proposed 32×16 preset on port 1. **32×16 is a provisional HD-module dimension**; edit it if your panel is different. Maximum is **512 physical LEDs per port**, matching this project's current Teensy firmware.

## Export and import

- **Open existing cabinet.xml**: read the file without modifying it.
- **Export / merge cabinet.xml**: write a new DOF cabinet file or merge into the opened one.
- **Save Strip Studio profile**: write the local testing program's separate `Port[]` XML profile, for use with its existing Import profile action.
- **Validate**: check port limits and matrix dimensions.

The DOF XML creates or refreshes one **TeensyStripController** named `GGS Teensy Controller` and up to ten **LedStrip** toys owned by this configurator. A numbered DOF toy uses `FirstLedNumber = portIndex × maximumConfiguredLEDsPerPort + 1` because DOF's Teensy output controller packs each physical port into a channel-sized LED range. It exports `NumberOfLedsStrip1` through `NumberOfLedsStrip10`, `ComPortName`, `ColorOrder`, and `LedStripArrangement`.

A previously opened cabinet.xml retains non-GGS controllers, toys and other settings. A separate controller using the same COM port is treated as a conflict, not overwritten. If a target exists, an additional timestamped `.bak` is written before atomic replacement. Editing an existing file without opening it is blocked.

### Scope and limitations

- The image is a **schematic 45-degree illustration**, not a scale CAD model. Physical hotspot locations may be refined with customer input.
- The import maps the configurator's own `GGS` objects. Arbitrary pre-existing DOF LED layouts are not automatically reverse-mapped into these ten ports.
- DOF settings such as the controller COM port and `FirstLedNumber` may require adjustment for a different Teensy firmware/DOF release.
- This tool does not write to the Teensy controller, change firmware, or automatically deploy XML into a live VPIN/DOF installation.
- RGB order and wiring direction go into DOF `LedStrip` toys. They are also exported to a separate Strip Studio profile, whose mapping for complex matrix arrangements should be verified before use.
- **Do not run DOF and Strip Studio on the same COM port simultaneously.**

## Manual checks before merge

1. Windows compile: remove `StripStudio-0.2.0.exe` and run `Start.cmd`.
2. From Port layout, launch Cabinet XML Designer; click each of ten hotspots, configure each port, and test selection.
3. Validate 56×8=448, and 32×16=512. Confirm greater than 512 is disallowed.
4. Save fresh cabinet.xml, open and parse it with the installed DOF release.
5. Import an existing cabinet with LedWiz or other unrelated devices; export to the same file, confirm timestamped backup and preservation of untouched nodes.
6. Verify that same-COM duplicate Teensy controllers are rejected.
7. Save a separate local profile, import it in Strip Studio, and confirm port orientation and RGB order on the physical controller.

**Status:** source changes committed in feature branch, no independent Windows compile/DOF integration or hardware certification yet.

## Cabinet designer extension: HD modules, speakers, custom layouts

- Port 1 matrix presets: 56×8 (448 LEDs), 32×16 (512), 16×16 (256), plus freely editable dimensions.
- Ports 2 and 3 allow 32×16, 16×16 or any valid width×height within 512.
- Three technical styles: shaded, blueprint wireframe and high-contrast. Load an external PNG/JPG/BMP drawing as the background for further visual A/B testing; clickable overlays remain at the same coordinates.
- Port 6 Speaker Rings: user-selectable **48**, **57**, **60** or custom LED count per ring, always identical physical size. Choose serial (N×2 physical LEDs, two independent logical sections) or parallel (N physical LED addresses, mirrored data). Serial rings have independent forward/reverse mapping; parallel rings **cannot** have independent software direction because the data line is shared.
- Port 6 must explicitly be enabled. For example, serial two×60 uses 120 addresses and parallel two×60 uses 60.
- Ports 7 Backbox and 8 Undercab create **two separate LedStrip toys** with nonoverlapping physical controller offsets, rather than sharing a single DOF physical output.
- Existing custom cabinet.xml files: choose an existing `TeensyStripController` entry. Recognized LED toys are associated with the relevant physical output based on `FirstLedNumber` and the controller stride; their parameters are editable. Imported non-LED or other-controller toys stay unchanged. Review adopted names before export.
- Test selected LEDs: moving low-brightness white pixel on the chosen physical output (exclusive COM port).
- Test RGB order: one moving LED cycles red, green and blue at reduced brightness.
- Stop test always attempts black and releases the COM port. Close DOF and disconnect Studio before testing.

### Important DOF Config Tool boundary

The DOF Config Tool's available labels/effect assignments cannot be changed by cabinet.xml alone. Backbox and Undercab **are separate physical outputs in the exported cabinet.xml**, but table/DOF Config Tool effect assignments may still need separate mapping or a shared event mapped to both LED toys. It is not safe to manufacture a second "Undercab" port in the remote Config Tool through XML. The tool does not silently duplicate DOF Config Tool effects.

### Test cases still required

1. Fresh XML with Backbox (port 7) and Undercab (port 8) and inspect separate `FirstLedNumber` ranges.
2. Speaker serial 48/57/60/custom and parallel 48/57/60/custom; inspect width, count, reverse direction and overlaps.
3. Import a user-provided cabinet.xml, change a custom controller/toy, export and diff unrelated XML nodes.
4. Choose 16×16 and 32×16 modules, validate 512-per-port bound.
5. Switch three vector styles and overlay a custom drawing with hotspots.
6. Hardware tests only with DOF and normal Studio serial output disconnected.

**No physical device or Windows compiler was available in the authoring environment.** All new functionality remains an unverified development build until Windows testing.

## Usability fixes (2026-11-30)

- **Already connected to COM:** The designer receives the main window's active port name. When **Test selected LEDs** or **Test RGB order** is launched, it temporarily releases an existing Strip Studio serial connection before opening the dedicated test connection. Stopping the test or closing the dialog restores the previous main connection. An external DOF connection still requires the other program to release the port.
- **200% UI:** Dialog defaults to full-screen with 18-point fonts (previously 9), enlarged input controls, minimum 60-pixel buttons, wider property panel, and 38-pixel clickable labels in the cabinet illustration.
- **Redesigned 45-degree cabinet:** Full virtual-pinball upright backbox with display, speaker grilles, DMD, sloping illuminated playfield, targets, flippers, coin-door details, cabinet legs, undercab lighting and mapped numbered LED areas. Previous rough polygons have been removed.
- The three technical styles and exchangeable custom drawing remain available.

### Regression test

1. In Strip Studio select the correct COM port, click **Connect**, and open Cabinet XML Designer.
2. Select a port, click **Test selected LEDs**, confirm. It should temporarily hand over the serial connection rather than fail with access denied.
3. Click **Stop LED test** and verify the main window reconnected. Repeat with RGB order test.
4. Open cabinet designer without a main connection, then test the LED port; it should still connect independently.
5. Verify the large fonts, clickable regions, port markers and scroll behavior at common Windows scaling factors (100% and 200%).
6. Confirm the graphic is recognizably a Virtual Pinball cabinet and compare the three styles.

**Status:** source changes only. Windows compilation and physical-device regression checks are still required.

## Cabinet artwork pack — F1 and F3, white and black (2026-11-30)

The Cabinet Configurator now uses `CabinetArtworkView.cs`. Four individually selectable raster themes are supported:
1. **F1 — White studio**, Dark Metal Blue
2. **F1 — Black studio**, Dark Metal Blue
3. **F3 — White studio**, Graphite Amber
4. **F3 — Black studio**, Graphite Amber

The approved images have three matrix modules side by side at the **upper end of the playfield**, not inside the backbox. Port 7 represents **rear-facing Backbox strips**, not visible to the player. Ports 7 and 8 continue to be separate.

**Artwork distribution:** The four PNG images are provided in the separate `Teensy_Cabinet_Artwork_Pack_F1_F3.zip` asset archive delivered alongside this development update. They are not stored as binary files in the GitHub source branch. Extract directly into the `windows/StripStudio` application folder so these files exist:
- `Assets/Cabinets/hohlkehle_weiss_F1_Dark_Metal_Blue.png`
- `Assets/Cabinets/hohlkehle_schwarz_F1_Dark_Metal_Blue.png`
- `Assets/Cabinets/hohlkehle_weiss_F3_Graphite_Amber.png`
- `Assets/Cabinets/hohlkehle_schwarz_F3_Graphite_Amber.png`

The 836×941 artwork is rendered aspect-ratio correct; each image has its own click-region map (`CabinetArtworkView.Zones`). Clicking the numbered port callout 1–10 synchronizes the `Select output` dropdown, loads the corresponding properties and **automatically focuses LED count**, or **speaker-ring count for port 6**. Keyboard users can choose the desired port directly from the dropdown.

The active click region is outlined in gold, while mouse-over highlights use cyan. The built-in three technical styles are superseded by these approved artwork themes; custom PNG import remains available. The raster artwork cannot be edited as independent layers; the click targets are separate WinForms hitboxes.

### Artwork regression checks
1. Place images in the correct folder and delete the previous `StripStudio-0.2.0.exe` before rebuilding.
2. Select all four artwork themes. Confirm no stretching; image and UI are legible at 100% and 200% Windows scaling.
3. Click every numbered image callout 1–10; check selected port, focus, scroll and no re-entrant selection loops.
4. Switch themes with a selected port; selection and port settings must persist.
5. Check XML import and export remain independent of graphics.
6. Verify correct port 7/8 labeling and the 3 side-by-side matrix modules.
7. Launch COM hardware test both from a previously connected main window and from a disconnected state.

**Windows compilation and user hardware verification are still pending.**
