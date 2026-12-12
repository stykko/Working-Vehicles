# Working Vehicles

A [MelonLoader](https://melonwiki.xyz) mod for **The Long Dark** that turns the abandoned trucks into drivable vehicles, with a working engine, battery, fuel, dashboard and repairable parts.

> Formerly "Camioneta Conducible". Bugs and suggestions: use the Issues tab.

## Features
- Drive trucks and cars with W/A/S/D and Space (handbrake).
- Engine with starter sequence and sound, fuel consumption and refuelling at gas station pumps: stand next to the truck's fuel cap and press G to turn the gas station on (the mod searches for a pump once, so it costs nothing the rest of the time).
- Dashboard with working RPM, fuel and speed gauges, light and A/C buttons.
- **Radio**: click the radio on the dashboard for a small menu (on/off, volume, previous/next song). It plays your own music from the `Mods\WorkingVehicles` folder (`.wav` files only). Works with the engine off too (it drains the battery like the lights). Uses the Unity audio enabled by the AudioCore plugin.
- Heater (A/C) that warms the cabin up to about 10 °C.
- Battery that only drains when starting the engine, or when the lights / A/C are on with the engine off, and recharges while the engine runs.
- Engine parts (alternator, spark plugs, ignition wires, valve cover, cylinder head, head gasket, camshaft, timing belt, timing cover, accessory belt, A/C compressor, starter motor, fan) that wear with distance and can be repaired at the workbench. Without the accessory belt the battery does not charge; without the A/C compressor (or the belt) the A/C does not work.
- **Inspect engine** (engine menu, hood open): the view leaves the player and orbits the engine with the mouse. Two modes, changed with the left / right arrows: take apart (hold the click on a bolt, spark plug, boot, belt tensioner or battery clamp to loosen it, then click the part to take it off) and assemble (put a part on its empty spot and hold the click on its bolts to tighten them). Up / down go through the list of parts: the selected one blinks green if it can come off, yellow if not, and what is in the way blinks red. Parts come off in a real order (fan and belts and covers before the camshaft, the camshaft before the head); unscrewed spark plugs come out by themselves. With the engine running and you outside, the pulleys, fan and camshaft turn. Right drag orbits, wheel zooms, WASD/QE or middle drag moves, F focuses, H exits. Bolts need simple or quality tools (quality ones are faster). A part left loose keeps the engine from starting. The engine menu itself only shows the state of the parts, unless **Easy mode** is on in Mod Options: then parts and the battery come off and go on right from the menu, with no bolts.
- Wear difficulty option, options page translated (follows the game language; edit `localization.json` to add yours), volume options.
- Engine left running is heard from outside; uphill slopes slow the vehicle down (option).
- Snow is cleaned from the engine menu (H, hood open): up to 30 seconds, less with less snow.
- Cars are faster on the road and slower off it; trucks keep their base speed. Animals die if you run them over at speed (option).
- Options to make the vehicles and/or the fuel pumps work only during an aurora.
- Debug mode with extra options for testing.

- **Garage**: store a vehicle from the engine menu (H, with confirmation) and take it out with F3 in any region, keeping its parts, battery, fuel and snow. Trucks keep their original look in every region, also after restarting the game (the region needs at least one truck of any kind; otherwise the vehicle waits in the garage).
- **Motorhome** (trucks only): build the *Motorhome body kit* at the workbench, then install it from the engine menu (H, hood open). Its rear door (H) leads to a real interior scene, like going into a house, empty for you to furnish. It goes wherever the truck goes, garage and other regions included.

### How the motorhome works
1. Workbench → *Motorhome body kit*: 40 reclaimed wood, 37 scrap metal, 12 cloth, simple or quality tools, 24 hours of work (can be split in several sessions). Everything is an option.
2. Walk to a **truck** (not a car), open the hood, H → engine menu → *Install motorhome*.
3. Go to the rear door of the body and press H: the game saves, fades out and loads the motorhome's interior, a real interior scene (no wind or weather, the game's indoor rules). The room is empty, with an over-cab bunk alcove sized for the game's beds (Rustic Bed, quilted bed): bring, place and drop whatever you want, the game saves it like in any house. Each motorhome has its own interior. Look at the door and press H to go back out next to the truck.
4. To remove the body, take everything out of it and use *Remove motorhome* in the engine menu: you get the kit back.

The interior is built inside a small interior scene of the game (option `Camper_InteriorScene`, `DamTrailerB` by default), beside that scene's own building and saved under a name of its own for each motorhome, so it never mixes with the real trailer.

The 3D model and its textures are generated by the tool in `tools/CamperTool` (`dotnet run -c Release -- <preview folder> <mod folder>`), which also renders preview images.

## Requirements
- [AudioCore](https://github.com/DigitalzombieTLD/AudioCore) plugin (Unity audio for sounds and the radio)
- The Long Dark with [MelonLoader](https://github.com/LavaGang/MelonLoader) 0.7.2 (Il2Cpp)
- [ModSettings](https://github.com/ds5678/ModSettings)

## Install
1. Download `WorkingVehicles.dll` (or build it, see below).
2. Copy it to `TheLongDark\Mods`.
3. If you have an old `CamionetaConducible.dll` in that folder, delete it.

## Build
```
dotnet build -c Release
```
If the game is not in the default Steam path:
```
dotnet build -c Release -p:GameDir="D:\YOUR\PATH\TheLongDark"
```
The project references the game's assemblies from `GameDir`. The DLL is copied to `Mods` automatically (add `-p:NoCopy=true` to build without copying).

## What it touches
- It only writes its own files in `UserData` (`WorkingVehicles.cfg`, `WorkingVehicles_*.txt` with vehicle positions, parts and dashboard calibration, and debug reports when Debug mode is on).
- It does not use the network.

## Notes
- `HISTORY.md` is the development history before 1.0 (translated from the original Spanish `LEEME.md`); see `CHANGELOG.md` for the changes since 1.0.
- Code comments, documentation and identifiers are in English. Data files, settings keys and the part marker are in English; data from older versions (including `CamionetaConducible_*` files) is migrated automatically, so saved games, settings and parts are kept when updating.
- The code was developed with the help of AI (Claude by Anthropic) and tested in-game by the author.
- Debug mode is a setting in Mod Options. When off, test options and logs are hidden.

## Localization
The texts of the Mod Options page are translated through `localization.json` (embedded in the mod) and follow the game's language. To override or add translations without rebuilding, put a copy of the file in `UserData/WorkingVehicles/localization.json`.

You can localize any other text in the mod too:
1. Add a line like `"WV.blablabla": "blablabla"` to each language block of `localization.json` (language names are the game's: `English`, `Spanish`, `Russian`, `Brazilian`...). Keys must start with `WV.`; a missing key falls back to English.
2. In the code, replace the hard-coded text with `LocalizationManager.Get("WV.blablabla")`.

The mod's own menus and messages still use `L.T("spanish", "english")` (Spanish if the game is in Spanish, English otherwise); they can be moved to the JSON the same way.

## Author
Made by **stykko**. YouTube: [@loxo3679](https://www.youtube.com/@loxo3679)

## Contributing and credits
This project is open source: you are free to fork it, edit it and build on it. If you reuse or redistribute it, please keep the credit to the original author (the MIT license requires keeping the copyright notice) and mention the original mod, **Working Vehicles by stykko**.

## License
MIT, see [LICENSE](LICENSE).
