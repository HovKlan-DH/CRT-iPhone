<!--
How to write a version - as the desktop Classic Repair Toolbox's CHANGELOG.md, newest version first.
The app shows this file on its "About" page, and its newest version must be the app's own version
(Directory.Build.props), or a test fails. This comment shows on neither GitHub nor the phone.

# 1.0.0, 2027-January-15
------------------------
- **Application**
  - Fixed what was wrong, as the user met it
  - Added what is new
    - Details go one level further in
  - Changed what works differently now
  - Removed what is gone

> [!CAUTION]
> Something every user must know before updating.
-->

# 1.0.0-alpha.1, 2026-December-11
---------------------------------
- **Application**
  - Initial pre-release of Classic Repair Toolbox for iPhone, showing the same data as the desktop application
    - Choose a hardware and a board, and see the board's schematics with the date of its data
    - Pinch to zoom in a schematic, and double-tap to zoom in or out
    - Tap a component to see its pictures, oscilloscope baselines, local files, links, pins and replacement parts
    - Regions, like `PAL` and `NTSC`, are remembered for each board
    - KiCad traces on schematics with KiCad data - tap a trace to follow it on every schematic of the board
    - `Light` and `Dark` themes, click sound and vibration in "Settings"
    - Send feedback directly from the application
