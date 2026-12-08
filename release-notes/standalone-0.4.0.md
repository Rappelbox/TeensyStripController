# Matrix Studio 0.4.0 / Teensy 4.0 Standalone Firmware 2.0.0 (preview)

This preview adds persistent autonomous playback of one playlist and configurable serial input. Both binaries are built from the same tested commit. Windows Core/WPF smoke tests, native firmware tests and Teensy 4.0 compilation passed. Physical device, power-loss, timing and optical output validation are still required.

## Quick start
1. Keep a backup of your original playlist/project files. The original 1.5 firmware source remains at the repository root.
2. Extract MatrixStudio into a clean writable folder. Studio also supports firmware 1.5, without standalone storage.
3. For standalone playback, use Teensy Loader to manually flash the supplied HEX to a **Teensy 4.0 only**. Never flash an incompatible board. Flashing can erase existing LittleFS files.
4. Create a playlist in Studio. In Device, select the correct matrix, wiring, color order and COM port. Disconnect normal Studio output; click Read status and then Upload playlist. Check the returned byte count and CRC32.
5. The stored playlist starts at boot. Valid external LED commands pause it; after 2 seconds of silence playback resumes at its previous scene time. Read-only queries do not pause it. Stop/start stored playlist controls are provided.
6. In External input, choose a **different COM port** and one of the JSON definitions in protocols/. Text lines, delimiter-separated lines, JSON lines, framed RGB data and legacy Teensy LED commands are supported. Reload edited profiles without recompiling. A virtual COM driver is not supplied. Own text/playlist takes priority in Studio.

One playlist: up to 100 scenes and 128 KiB compiled package, subject to mask size. LittleFS uses a 512 KiB region and two CRC-checked slots. Export source playlists for editing and recovery. Windows font glyphs are rasterized by Studio. Firmware retains ten outputs, 512 LEDs per physical port, and implements legacy LED commands; firmware version now reports 2.0, so clients that require 1.5 exactly must be updated. No automatic firmware updater.

## Hardware acceptance required
Test low brightness on both matrix layouts, upload/reboot, interrupted transfer, takeover with continuous traffic and resume after 2 s, and optical FPS. Test serial input against the real external sender. The firmware preview uses USB Serial, not UART pins. The existing stable release is unchanged.
