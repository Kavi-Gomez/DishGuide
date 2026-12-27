# DishGuide development history

This record summarizes the local prototypes that led to the first public release. The Git history begins with the working 3.2 codebase. Earlier builds are described here for context.

## 3.2.0 · First public release

- Added English and Sinhala controls, guidance, map actions, warnings and copied results.
- Embedded Noto Serif Sinhala with its font license. Switching languages preserves the selected coordinates and LNB view.
- Added a Windows build workflow, example screenshots and checks for both languages, pointing geometry and magnetic model expiry.

## 3.1 · Compass and typography

- Simplified the compass to show one magnetic bearing. Removed the heading input and the second bearing mode.
- Bundled Cinzel so English headings render without a separate font installation.

## 3.0 · Location chosen by the installer

- Removed automatic computer location after testing revealed inaccurate positions.
- Redesigned the dashboard around a location row, compass, elevation diagram and LNB dial. Added a clear action and aiming guide.

## 2.1 · Coordinate input

- Added pasting of a latitude and longitude pair. Tested accuracy and age checks for device location before removing the feature in 3.0.

## 2.0.1 · Map button fix

- Corrected the overlapping label that intercepted mouse clicks. Added checks at multiple points across the button.

## 2.0 · Interactive map and feed rotation

- Added OpenStreetMap selection, zooming, panning and a line toward the satellite. Removed preset locations and the manual direction override.
- Added an animated LNB scale with front and rear viewpoints. Tested a Windows location option.

## 1.x · Early prototypes

- Built a portable Windows calculator for bearing, elevation and linear polarization skew.
- Compared calculated directions with a manually chosen compass direction during initial alignment tests.

See [How DishGuide works](docs/how-it-works.md) for the equations, a worked example and the checks behind the fixes.
