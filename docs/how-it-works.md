# How DishGuide works

[User guide](../README.md) · [Change history](../CHANGELOG.md) · [Test suite](../tests/Tests.cs)

A satellite listing gives an orbital longitude. An installer needs three different angles at the dish. DishGuide uses one selected point to answer three questions.

| Question | Display | Reference |
| --- | --- | --- |
| Which way should the reflector point? | Azimuth | Clockwise from magnetic north |
| How high is the signal path? | Elevation | Degrees above the local horizon |
| How far should the LNB turn? | LNB rotation | Degrees from the manufacturer's zero, viewed from the selected side |

## A worked example

For the centre of the supported map bounds, enter `7.9500000, 80.7500000`. The test fixture uses 27 December 2026 and the 45.1° E orbital position.

| Reading | Example output |
| --- | --- |
| Compass | 260.8°, or 9.2° south of west |
| Elevation | 47.8° |
| Front, looking at the reflector | 76.5° counterclockwise |
| Rear, looking toward the satellite | 76.5° clockwise |

The two LNB views describe the same physical setting. Apply one of them once. On a different date the magnetic reading can change slightly.

## How a point becomes three angles

1. **Validate the site.** [App.cs](../src/App.cs) accepts latitude first, longitude second. Both the map and typed coordinates use the same rectangular range of 5.8–10.1° N and 79.4–82.1° E. The range also includes some sea. A valid pair is required before the app enables copying.
2. **Compute the line of sight.** [Pointing.cs](../src/Pointing.cs) models a sea-level observer on the WGS 84 ellipsoid. It subtracts the observer position from a satellite position on an equatorial orbit of radius 42,164 km. Rotating that vector into local east, north and up components gives the geographic bearing and elevation.
3. **Correct the compass.** The gold line uses the geographic bearing because the map is north-up. The compass subtracts the local magnetic declination calculated from the embedded [WMM2025 coefficients](../src/WMM2025.COF). The app uses the UTC date at launch. It hides the magnetic result outside 2025–2029 while keeping the geometric results available.
4. **Draw the feed angle.** [Graphics.cs](../src/Graphics.cs) draws the rotation from zero. Looking at the same feed from the other side reverses the direction of rotation, so the front view negates the signed rear angle.

The equations below use radians for trigonometry. Convert angles to degrees for display. Wrap compass angles into the interval from 0° up to 360°, excluding 360°.

```text
delta           = satellite longitude - site longitude
map bearing     = atan2(east, north)
elevation       = atan2(up, sqrt(east² + north²))
compass bearing = map bearing - declination
rear skew       = atan2(-sin(delta), tan(site latitude))
```

The model assumes linear polarization and no satellite-specific skew offset. A receiver's quality meter and a confirmed channel are the final checks. DishGuide has no connection to the receiver and cannot measure signal strength, nearby obstructions or the existing LNB angle.

## Problems found during development

| Problem | Change | Verification |
| --- | --- | --- |
| A remembered compass direction could be mistaken for a calculated result. | Removed the manual direction preset and heading input. The dish location determines the bearing. | Tests check that the old controls are absent and validate a sample bearing. |
| **Choose on map** looked active but clicks missed it. | A label was overlapping the buttons. The layout now keeps the label outside the button's clickable area. | Tests check nine positions across each target button, including the map button in both languages. |
| The computer could report a location far from the dish. | Removed automatic location lookup. A user can confirm a pin or paste coordinates from a phone. | Tests check blank startup, reversed coordinates, invalid pins, paired paste and clearing. |
| Changing languages could disturb the current setup. | [Ui.cs](../src/Ui.cs) updates the open window in place. It stores only the language choice in the preference file. | Tests check the coordinates, LNB viewpoint, localized summary and embedded Sinhala glyphs. |

## The map and offline mode

[Map.cs](../src/Map.cs) converts coordinates to Web Mercator pixels. At each zoom level the world is `256 × 2^zoom` pixels wide. Inverting that projection at the clicked pixel gives the pin. Wheel zoom keeps the point under the cursor in place. The plus button can centre the view on a selected pin.

Only visible tiles are requested, with up to two requests running at once. A short pause avoids issuing a new set of requests for every movement. A more recent viewport cancels the old one. Cached images can still appear when a refresh fails. For fully offline use, enter coordinates without opening the map.

## Reproducing the checks

Run `.\build.ps1 -Test` from Windows PowerShell in the repository root. The default suite runs without a tile server or a GPS device. It includes reference declinations, fixed numerical results for the example above, projection round trips at zoom levels 5–19, model date boundaries and WPF interaction checks.

For a manual map check, open **Choose on map**, pan and zoom, click a point, and press **Use this pin**. Reopen the map, move the pin and cancel. The previously confirmed coordinates should remain. Switch languages and compare the angles. Finally, clear the fields and check that copying is disabled.
