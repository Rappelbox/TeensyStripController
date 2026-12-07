# Teensy Strip Studio v0.1.1

Portable Windows 10/11 application for testing and controlling WS2811/WS2812 LED strips and matrices over USB. Designed for Teensy 4.0 running firmware 1.5 (10 outputs, up to 512 LEDs per physical port).

## Quick start
1. Download and extract the complete ZIP into a writable folder.
2. Run `StripStudio-0.1.1.exe` if included, or `Start.cmd` to build using the Windows .NET Framework 4.x C# compiler.
3. Configure the port layout, LED count, physical wiring and RGB order.
4. Select the COM port, connect and start with low brightness. Use the wiring and RGB tests first.
5. Select a matrix for static/scrolling text, images or animated GIFs; strip targets support Chase and Wave.

Offline preview is available without a Teensy. Do not share the COM port with DOF or other software. Connecting clears the outputs. The application does not flash firmware. See the included English quick-start PDF and README.txt.

Firmware 1.5 source is available in the tagged repository. No newly compiled firmware binary is supplied. The 60 FPS target is not an optical refresh-rate guarantee.

License: see LICENSE.
