# DishGuide

**[Download DishGuide.exe for Windows](https://github.com/Kavi-Gomez/DishGuide/releases/latest/download/DishGuide.exe)** · [Release notes](https://github.com/Kavi-Gomez/DishGuide/releases) · [How it works](docs/how-it-works.md) · [Development history](CHANGELOG.md)

[![Windows build](https://github.com/Kavi-Gomez/DishGuide/actions/workflows/windows.yml/badge.svg)](https://github.com/Kavi-Gomez/DishGuide/actions/workflows/windows.yml)

DishGuide is an independent Windows utility for pointing a Dialog TV dish in Sri Lanka. It calculates the compass bearing, elevation and linear LNB rotation for Azerspace-2 / Intelsat 38 at 45.1° E.

![English dashboard showing the compass, elevation and front view of LNB rotation](docs/preview.png)

*The screenshots use a demonstration point at the centre of the map bounds. Enter the coordinates of your own dish to get your settings.*

## English / සිංහල

Select **සිංහල** in the header to switch to Sinhala or **English** to switch back. Coordinates and the selected LNB view are preserved during the switch. The app saves your language choice in `%LOCALAPPDATA%\DishGuide\language.txt`. Map labels are supplied by OpenStreetMap.

සිංහලෙන් භාවිත කිරීමට ඉහළින් ඇති **සිංහල** බොත්තම ඔබන්න. **සිතියමෙන් තෝරන්න** ඔබා ඩිෂ් එක ඇති තැන ක්ලික් කරන්න. ඉන්පසු **මෙම ස්ථානය තෝරන්න** ඔබන්න. භාෂාව මාරු කළත් ඇතුළත් කළ ඛණ්ඩාංක වෙනස් නොවේ.

<details>
<summary>View the Sinhala interface · සිංහල තිරය බලන්න</summary>

![Sinhala interface](docs/sinhala.png)

</details>

## Start

Open `DishGuide.exe` on Windows 10 or 11 with .NET Framework 4.8 or later. The executable is unsigned and requires no installation. Each session starts without a dish location. Choose one of these options.

- **Choose on map** opens an interactive OpenStreetMap view of Sri Lanka. Drag to pan and use the wheel to zoom around the mouse pointer. Click the dish position, use **+** to zoom toward the selected pin, refine it and press **Use this pin**. The gold line points toward the satellite on the map. Keyboard users can pan using the arrows, zoom with plus and minus and select the centre with Space.
- **Latitude** and **Longitude** accept decimal degrees north and east within the Sri Lanka bounding box. You can paste a latitude, longitude pair from a phone into the Latitude field. Direct entry works offline.

Use **Clear** to reset the coordinates. The app never requests your device location.

## Aim the dish

1. Stand behind the dish looking toward the satellite. Set your compass to magnetic north and aim at the displayed azimuth. Keep the phone away from steel.
2. Use the bracket's elevation scale. An offset reflector can appear to face lower than the signal path.
3. Mark the existing position before adjusting the cylindrical low-noise block (LNB) in its collar. Choose **Front** to look at the reflector from the feed side or **Rear** to look toward the satellite. **Show rotation** illustrates the target from the manufacturer's zero mark. The direction reverses with the viewpoint. This angle is absolute from zero and the software cannot detect the current position.
4. Keep the feed depth unchanged. Make small adjustments and confirm the best signal quality and a Dialog TV channel on the receiver. Use an installer for roof work. Stay clear of power lines and storms.

The calculation uses a WGS 84 sea-level observer, a 42,164 km orbital radius and conventional linear polarization without a satellite-specific offset. Bearing and skew are starting estimates. Check equipment markings, local obstacles and signal quality. WMM2025 supplies magnetic declination using the computer date at launch from 2025 through 2029. Outside those years the magnetic bearing is unavailable.

## Privacy and data

There are no preset sites. The app neither saves nor restores dish coordinates. Legacy settings from older builds are ignored. **Copy settings** places coordinates and angles on the clipboard.

Opening the map requests visible raster tiles from [OpenStreetMap](https://www.openstreetmap.org/copyright). The tile server receives your IP address and tile indices, which can reveal the viewed area. Tiles are cached under `%LOCALAPPDATA%\DishGuide\osm-tiles` for at least seven days. The map follows the [OSM tile policy](https://operations.osmfoundation.org/policies/tiles/). No tiles are bundled or bulk downloaded. For large-scale distribution, arrange appropriate tile hosting. The app has no access to a live decoder signal.

## Build

From Windows PowerShell on 64-bit Windows with .NET Framework 4.8, run the following in the repository root.

```powershell
.\build.ps1 -Test
```

The output is `bin\DishGuide.exe`. The compiler embeds the map view, WPF interface, icon and magnetic model. No package restore is needed. Tests cover map selection, control hit testing, coordinate entry, magnetic bearings and LNB rotation. To refresh the example screenshots after a test build, run the following commands.

```powershell
.\bin\Tests.exe docs\preview.png filled
.\bin\Tests.exe docs\sinhala.png sifilled
```

The [Windows workflow](.github/workflows/windows.yml) runs the offline checks and uploads the executable as a build artifact. Tagged releases are published separately. For a walkthrough of the calculations, the map button fix and the tests, see [How DishGuide works](docs/how-it-works.md).

## Reporting a problem

[Open an issue](https://github.com/Kavi-Gomez/DishGuide/issues/new) with the app version, Windows version, selected language and steps to reproduce the problem. Use a sample location and crop out personal details before sharing screenshots.

## Typography

[Noto Serif Sinhala](https://github.com/google/fonts/tree/main/ofl/notoserifsinhala) is embedded for Sinhala text. Copyright 2022 The Noto Project Authors. Distributed under the [SIL Open Font License 1.1](fonts/OFL-Sinhala.txt).

[Cinzel](https://github.com/google/fonts/tree/main/ofl/cinzel) is embedded in the Windows executable. Copyright 2020 The Cinzel Project Authors. Distributed under the [SIL Open Font License 1.1](fonts/OFL.txt). No font installation is needed.

## References

- [Dialog TV satellite listing](https://www.lyngsat.com/packages/Dialog-TV.html) and [Azercosmos fleet](https://azercosmos.az/en/telecommunication/satellite-fleet).
- [NOAA/BGS World Magnetic Model](https://www.ncei.noaa.gov/products/world-magnetic-model) and [reference tests](https://www.ncei.noaa.gov/sites/default/files/2025-02/WMM2025testvalues.pdf). The WMM2025 coefficients are public-domain government data from the [pygeomag mirror](https://github.com/boxpet/pygeomag/blob/main/pygeomag/wmm/WMM_2025.COF).
- [SatSig LNB polarization convention](https://satsig.net/satellite/satellite-tv.htm) and [DishPointer installation guidance](https://help.dishpointer.com/dishpointer/articles/safety-and-final-verification/).

DishGuide has no affiliation with Dialog Axiata or the satellite operators.
