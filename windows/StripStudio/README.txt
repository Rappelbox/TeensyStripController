GGS Teensy Strip Studio 0.1.1 | Windows 10 / 11
=================================================
Extract the entire ZIP to a writable folder and double-click Start.cmd.
On first launch it builds StripStudio-0.1.1.exe using the Windows .NET Framework
4.x C# compiler. Later you can run the EXE directly. No installer, network
connection or administrator access is needed. Keep the executable and
profile.xml together when moving the application. The source is included.

First run
1. The default Backboard is a 96 x 16 canvas: ports 1, 2 and 3 each drive
   a 32 x 16 tile, from left to right. The initial assumptions are top-left
   entry, horizontal serpentine rows, GRB and 12% hardware brightness.
2. Open Port layout. Set each port to Off, Matrix or Strip. Matrix panels
   sharing a Target are part of one canvas. X and Y are top-left offsets,
   independent of the first LED. Start picks the physical entry corner.
   Scan selects rows or columns. Zigzag reverses alternate scan lines.
   If a whole panel is rotated 180 degrees, change its start to the
   opposite corner. For a 56 x 8 matrix, use Count 448, Width 56, Height 8.
   For strips, choose a right-hand start for reverse operation.
3. Apply & save commits the layout and disconnects the controller.
   Export profile writes the last applied layout. Firmware is never flashed.
4. Select the COM port and click Connect. Close any other program using
   that port first. Connection verifies firmware 1.5 and the 512-pixel
   limit, clears the outputs and configures the longest active port.
5. Wiring test walks the physical LED index of each selected panel in
   parallel. The preview shows the expected positions. Use RGB cycle to
   check colors. All LEDs, RGB cycle and Running test address all enabled
   outputs. The preview shows the currently selected target.
6. Select a matrix for PNG, JPEG, BMP or GIF, or for still / scrolling text
   at 8 or 16 pixels high. Crop fills the canvas and trims from the center.
   GIFs loop using embedded frame delays. Strips support Chase and Wave.
   This version plays one selected target at a time; other outputs are
   cleared. Preview shows source colors; brightness affects USB output.
7. All off stops playback. Disconnect and normal application exit clear
   the LEDs and release the COM port. USB loss or force-killing the process
   can leave the last frame displayed. Reconnect to clear it.

Performance
Playback targets 60 frames per second. The USB counter measures completed
R (write) and O (show) acknowledgements per second, not optical refresh.
No frames are queued when output falls behind. A GIF's own timing still
determines when its content changes. Video decoding is outside v0.1.1.

Protocol reference: https://github.com/Rappelbox/TeensyStripController

Matrix direction check
Select your matrix target, Connect, then click LED 1 + 2. White marks the
first physical LED on each panel and blue the next (after RGB calibration).
Look at the panels from the viewing side. If blue is beside white, select
Rows under Physical LED path. If blue is above or below white, select
Columns. Set Start to the corner containing white. Apply & save, reconnect.
Axis test moves one dot on every panel: Horizontal = left to right,
Vertical = top to bottom. Motion also controls Chase and Wave. Wiring
test and Running test deliberately walk the cable in physical LED order.

Version 0.2.2: Firmware 1.4 (8 ports / reported max 1100) and Firmware 1.5 (10 ports / 512) are auto-detected over USB. Cabinet Configurator has a separate firmware selection for offline XML editing. Fixed pre-show BeginInvoke exception in port selection.
