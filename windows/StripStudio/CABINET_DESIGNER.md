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

**Artwork distribution:** The four PNG images are provided in the separate `Teensy_Cabinet_Artwork_Pack_F1_F3.zip` asset archive delivered alongside this development update. As of 0.2.1, the four exact 836×941 original PNGs are committed in the GitHub feature branch and included in the portable GitHub release ZIP. Extract directly into the `windows/StripStudio` application folder so these files exist:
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

## DOF logical HD matrix correction (2026-11-30)

**Binding requirement:** The HD matrix spanning Teensy outputs 1–3 is **one DOF LedStrip toy**, not three independent DOF matrix toys. The DOF output controller splits the **packed source buffer** into physical port data lengths according to `NumberOfLedsStrip1`, `NumberOfLedsStrip2`, and `NumberOfLedsStrip3`.

Example: **96×16 = 1,536 pixels** on three 32×16 physical modules:

| Output | Source LED range | LEDs |
|---|---:|---:|
| Port 1 | 1–512 | 512 |
| Port 2 | 513–1,024 | 512 |
| Port 3 | 1,025–1,536 | 512 |

The DOF XML must have:
- `TeensyStripController/NumberOfLedsStrip1` = 512
- `NumberOfLedsStrip2` = 512
- `NumberOfLedsStrip3` = 512
- **Exactly one** matching DOF `LedStrip` with `Width=96`, `Height=16`, and `FirstLedNumber=1`.
- By default `LedStripArrangement=TopDownAlternateLeftRight` (column-first serpentine), matching the 32 columns of each 32×16 physical panel. Other arrangements are user-selectable for alternate wiring.

**Why column-first matters:** The DOF `LedStrip.cs` mapping for `TopDownAlternateLeftRight` calculates `LedNr = Height*X + (even X ? Y : Height-1-Y)`. For columns X=0–31 this yields 0–511, X=32–63 yields 512–1,023, and X=64–95 yields 1,024–1,535. That exactly matches the contiguous Teensy output segments. With a row-first order (`LeftRightTopDown`), three 512-LED ports generally **would not** correspond to three adjacent 32×16 physical panels.

The designer now offers 56×8 legacy, 32×16 HD modules (1–3), 16×16 HD modules (1–3), or custom segment geometry. Physical ports 1–3 are still clickable individually for port hardware tests, but DOF exports a single combined matrix toy. Color order and matrix scan arrangement are shared across the three segments for this representation. Port-specific reversed wiring may require a different physical arrangement or an additional mapping feature.

**General `FirstLedNumber` fix:** DOF packs source LEDs by configured output length. The next output's first LED is calculated as `1 + sum(NumberOfLedsStrip preceding)`, **not** `1 + portIndex*maxConfiguredPortLength` as used in an earlier preview. This also fixes addresses after unused or shorter output ports.

**Import behavior:** A pre-existing DOF `LedStrip Width=96 Height=16` at `FirstLedNumber=1` is read as one matrix and distributed into the physical port segment editors. Independently named prior per-port toys are adopted when mapping is unambiguous. Other controllers and toys are preserved. Complex and inconsistent mappings are not overwritten automatically.

Example XML: `windows/StripStudio/examples/cabinet-HD96x16.example.xml`.

### Matrix regression checks
1. Select **HD 32×16 modules**, **3 modules**. Verify 96×16 = 1,536.
2. Select each physical port 1–3; the segment range readout must be 1–512, 513–1,024, 1,025–1,536.
3. Export `cabinet.xml`. Confirm one `LedStrip Width=96 Height=16 FirstLedNumber=1`, and NumberOfLedsStrip1–3 all 512.
4. Set port 4 to e.g. 150 LEDs. Its `LedStrip` must start at 1,537 (not a fixed-stride formula).
5. Round-trip a 96×16 existing cabinet.xml, change a parameter and export without creating duplicate matrix toys.
6. Verify three 16×16 modules combine to one 48×16 DOF toy with per-port counts 256 each.
7. Test a rendered matrix effect and moving LED with actual Teensy hardware to confirm physical orientation for the installed panels.

**Test status:** Source-level logic and the 96×16 column-first address arithmetic have been checked. Windows compile, DOF runtime XML loading and physical wiring still require end-to-end testing.

## Portable cabinet setup wizard — 7 tasks (December 2026)

A new **GGS | Cabinet Setup Assistant** opens in its **own window** at application startup by default. The checkbox **Show assistant when Strip Studio starts** is fixed to the **bottom left** of that window. Uncheck it to disable future automatic launches. The user can reopen it from either the main toolbar or **Port layout → Setup assistant** at any time.

The wizard provides seven guided entry points:

1. **Import cabinet.xml** — choose any existing DOF XML cabinet file; load it in the Cabinet Configurator and detect a Teensy output controller, logical HD matrix, numbered ports and rings. If the file contains only non-Teensy devices, it is still loaded and can be extended with a new Teensy output without changing other devices.
2. **Create cabinet.xml** — open a new 10-port configuration in the interactive designer; save the DOF file when complete.
3. **Configure HD matrix** — select the 96×16 (3×32×16) DOF logical matrix preset and focus physical port 1; ports 1–3 are sections of one DOF matrix.
4. **Configure playfield LEDs** — open physical port 4, with port 5 accessible from the numbered cabinet artwork.
5. **Configure speaker rings** — focus physical port 6 with serial/parallel topology, independent directions for serial rings, and 48/57/60/custom LEDs.
6. **Hardware port test** — open port configuration and its manual, low-brightness LED + RGB order test buttons. The test only starts after the user's explicit confirmation; Studio's existing COM connection is temporarily released and restored.
7. **Validate and export** — open the editor with its Validate, DOF XML export and Studio profile export commands.

### DOF XML and Studio profile
Import detects and pre-populates the cabinet editor. For existing Teensy definitions the program additionally asks whether to apply the imported layout as the **Studio profile**, explicitly warning that this replaces the previous local profile. If accepted, a timestamped backup is created before the portable profile is replaced; if declined, the current Studio settings remain unchanged. Unsupported/import-ambiguous layouts remain in the editor for manual review and are not silently accepted as a Studio profile.

### Portable Windows 10 and 11 directory layout
No installer, registry, AppData, administrator permissions or services are required. Extract the application to a writable folder and run `Start.cmd` to compile the Windows EXE, or run the compiled EXE after building. `Start.cmd` includes the new `PortableStorage.cs` and `CabinetSetupWizard.cs`.

```text
StripStudio-0.2.0.exe
Start.cmd
Settings/
    wizard-settings.xml
Configurations/
    Profiles/
        profile.xml
    Cabinets/
        cabinet.xml (when saved here)
Effects/
Assets/
    Cabinets/
        (four F1/F3 artwork PNGs)
```

On first launch the existing `profile.xml` in the old application directory is copied into `Configurations/Profiles/profile.xml` when needed. The legacy file is not deleted. The assistant preference is portable and remains attached to this installation.

### Wizard regression tests
1. Clean extraction: start application; separate wizard window appears, checkbox at bottom left checked.
2. Uncheck startup checkbox; restart EXE; wizard does not appear automatically. Toolbar button must still open it.
3. Import existing DOF XML; verify matrix 96×16 maps to one toy and physical ports 1–3, ring topology, and other controllers are preserved.
4. Confirm main profile import; verify old profile is backed up and new file is under `Configurations/Profiles`. Decline import; ensure current Studio layout remains unchanged.
5. Import a DOF XML without a Teensy controller, then add a Teensy without deleting the other devices.
6. Test each of seven entry points; no hardware test should start automatically.
7. Validate portable operation when the folder is moved to another Windows 10/11 machine.
8. Test absence of the separate F1/F3 artwork pack: app remains functional and explains the missing assets.

**Current validation:** source changes and static code checks; a Windows compiler/runtime test is still required before merging the draft PR.

## 0.2.1 built-in fallback and complete artwork release (2026-12-08)

- The four approved full-resolution F1/F3 images are **tracked in the feature branch** at `windows/StripStudio/Assets/Cabinets/` and **must** be included in the portable prerelease.
- The image selection contains a fifth **Technical (built-in)** view. This is native GDI+ vector artwork, remains usable when every PNG is missing, and has ten precisely defined clickable regions. Clicking a region selects the port and brings its editable properties into focus.
- If a selected PNG cannot be found or loaded, the image view **automatically switches to the technical drawing**; manual switching is always available.
- The Windows release workflow verifies the four source-image SHA256 values and fails before publishing if any image is missing or different.
- `Start.cmd` builds `CabinetTechnicalDrawing.cs` and creates `StripStudio-0.2.1.exe`.
- GitHub Actions compiles and smoke-tests the technical view. The complete portable archive can be unpacked in a writable Windows 10/11 folder without installation.

## 0.2.2 – Firmware 1.4 compatibility and Invoke safety (2026-12-09)

- Firmware 1.4 is defined by original source `DirectOutput/TeensyStripController` commit `73c4f13`: **8 physical ports** and `MaxLedsPerStrip=1100`. The popular assumption of 500 LEDs per strip is incorrect for the upstream 1.4 release. Firmware 1.5 on this branch uses **10 ports** and **512 LEDs per output**.
- Both firmwares provide `V` (two version bytes + A), `M` (16-bit max LED count + A), `L` (set length + A), `R` (RGB data + A), `O` (show + A), and `C` (clear + A). The application auto-detects the actual capabilities over USB and checks the highest enabled output and longest strip before sending data.
- The Cabinet Configurator offers explicit **Firmware 1.4 / 1.5** selection when editing XML without attached hardware. For Firmware 1.4 it exports only port definitions 1–8 and prohibits active physical outputs 9–10. An imported configuration is not silently truncated when the mode changes.
- Firmware 1.4's startup LED test and configured startup length differ from those in 1.5. The Windows application does not replace the firmware's startup animation. Hardware tests use the shared command protocol with the detected number of physical outputs and reported per-port capacity.
- Fixed a Windows Forms `BeginInvoke` race: `CabinetDesigner.SelectPort()` can run from a setup wizard **before** the Form's Win32 handle exists. Focus is now deferred until `Shown` with `IsHandleCreated`, `Visible` and disposal checks, without calling `BeginInvoke` on an uncreated/disposed form. The Studio's startup assistant also opens directly from `Shown`.
- GitHub Actions smoke tests verify 1.4/1.5 capability decoding, invalid firmware rejection, port and LED limits and wizard-triggered pre-show selection.

**Real Teensy 1.4 and 1.5 hardware tests remain necessary**, particularly connection after power-up and the installed LED wiring. Four original F1/F3 graphics and the image-independent clickable technical fallback remain in the portable ZIP.
