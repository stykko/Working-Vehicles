# Working Vehicles

A [MelonLoader](https://melonwiki.xyz) mod for **The Long Dark** that turns the abandoned vehicles into vehicles you can drive, with an engine you can take apart bolt by bolt, gears, battery, fuel, a working dashboard, a garage and motorhomes. It also adds vehicles of its own.

> Formerly "Camioneta Conducible". Bugs and suggestions: use the Issues tab.

## Vehicles

| Vehicle | Where | Engine |
|---|---|---|
| Pickups and cars of the game | wherever the game has them (not the wrecks) | petrol four |
| Prison bus | the prison yard of Blackrock | diesel six with a turbo |
| Cadwell Golden 1970, black coupe | Pleasant Valley, at Thomson's Crossing, beside a ruined wooden house | V8 |
| Oldfield Dynamo 1961, grey sedan | Milton, by the wooden house at the foot of the water tower | V8 |
| Foster Nebula 1964, wine-red hardtop | Pleasant Valley, by a red barn | V8 |
| Menzer Denz 420top, long grey-brown sedan of 1987 | Milton, among the other cars behind the stone building | injected V8 |
| Dorge Arrow 1970, compact black coupe | Zone of Contamination, by the log cabins with the flag * | V8 |
| Caprolet Suburbia 4x4 1994, long white family truck | Pleasant Valley, at Thomson's Crossing, in front of the community hall | injected V8 |
| Foster Stallion LX 1987, dark blue hatchback | Forsaken Airfield, in front of the hangar * | injected V8 |
| Foster Stormbird Super 1989, red coupe | Forsaken Airfield, by the Field 31 sign at the entrance * | injected V8 |
| Menzer Denz 300 Wagon 1982, ivory wagon | Coastal Highway, in front of a red wooden house by the shore | inline six |
| Caprolet Brazer K7 4x4, orange and white 4x4 of 1970 | Blackrock, in the open, near a fenced mast | V8 |
| Foster G1 1948, green pickup | Milton, in the open shed of the farm | inline six |
| Caprolet Gustav Deluxe 1955, silver-grey pickup | Blackrock, beside a broken wooden barn | inline six |
| Sykoo Sunday Snowmobile 1990 | Coastal Highway, at the foot of the red lookout tower | two-stroke single |
| Last Resort Cargo Trailer | Pleasant Valley, by the roadside, between an abandoned car and a pickup | towed |

\* These three wait in regions of the DLC *Tales from the Far Territory*. Players without it find them in Milton.

Everything from the Cadwell down is the mod's own. They come **turned on**; each one can be switched off in its panel of Mod Options. Every saved game, new or old, gets one of each, waiting under the snow with a little fuel and no battery. The state of its engine is a matter of luck: from nearly fine to several parts that need a repair at a workbench.

## Features

**Driving**
- W/A/S/D, Space (handbrake). Gears with the arrow keys (up / down), or an automatic gearbox (option). Each gear has its own top speed and pull; low gears climb what high ones can't.
- Suspension (option): pickups are soft, cars stiff. They dive, squat, lean and can leave the ground over crests.
- The game's cars are faster on the road and slower off it; the mod's own vehicles reach the top speed of their panel on any ground. Animals die if you run them over at speed (option).
- Thin ice is closed to vehicles: they stop before it. So are the exits of a region.

**Dashboard and cabin**
- Working gauges, gear window, lights, heater, dome light (L) and ignition key: look at the key and hold the click.
- Radio: click it for a small menu. It plays your own music (`.wav` files) from the `Mods\WorkingVehicles` folder.
- Battery that drains when starting the engine or with the lights, heater or dome light on and the engine off, and recharges while the engine runs.

**Fuel**
- Gas station pumps: stand next to the fuel cap and press G. Jerry cans work too.
- Options: limited liters per station, pumps only during an aurora.

**Engine**
- 13 kinds of parts for each engine, that wear with distance. Repair them, find them, or take them from another vehicle.
- **Inspect engine** (hood open, H): the view orbits the engine with the mouse. Take apart: hold the click on a bolt to loosen it, then click the part. Assemble: put the part on its empty spot and tighten its bolts. Left / right arrows change between the two; up / down go through the parts. Bolts need simple or quality tools.
- **Easy mode** (option): parts go on and off from the engine menu, with no bolts.

**Garage**
- Store a vehicle from the engine menu (H) and bring it out with F3 in any region, with its parts, battery, fuel, snow and everything left inside.
- Vehicles stay where you leave them, in every region.
- **Shift + F3** brings the closest vehicle you have moved in front of you, for one left out of reach.

**Motorhomes** (the game's pickups and the prison bus)
- Build the kit at a workbench, install it from the engine menu (H, hood open) and go in by its door (H). Inside there is a real interior scene, empty for you to furnish. It goes wherever the vehicle goes.

**Trailer**
- Open its doors with a click: there are some tins of sardines left, and room for your things.
- Look at its coupler and press H to hitch it to the vehicle in front of it, clean it or store it. Any vehicle can tow it but the snowmobile and those with a motorhome.

**Options**
- Every vehicle has a panel of its own (camera, engine size, gauges, volume, fuel use; the mod's own vehicles also top speed and trunk capacity). The rest is grouped by subject; the speedometers can show km/h or mph. Translated to the game's language.

### How the motorhome works
1. Workbench → *Motorhome body kit*: reclaimed wood, scrap metal, cloth, simple or quality tools and hours of work (good tools shorten it), all at once or in several sessions. The bus has a kit of its own, with a quarter more materials. Amounts are options.
2. Walk to a **pickup** (or the bus), open the hood, H → engine menu → *Install motorhome*.
3. Go to its door and press H: the game saves and loads the interior, a real interior scene (no wind or weather, the game's indoor rules). Bring, place and drop whatever you want: the game saves it like in any house. Each motorhome has its own interior. Look at the door and press H to go back out.
4. To remove it, take everything out and use *Remove motorhome* in the engine menu: you get the kit back.

The interior is built inside a small interior scene of the game (option `Camper_InteriorScene`, `DamTrailerB` by default), beside that scene's own building and saved under a name of its own for each motorhome, so it never mixes with the real trailer.

## Requirements
- [AudioCore](https://github.com/DigitalzombieTLD/AudioCore) plugin (Unity audio for sounds and the radio)
- The Long Dark with [MelonLoader](https://github.com/LavaGang/MelonLoader) 0.7.2 (Il2Cpp)
- [ModSettings](https://github.com/ds5678/ModSettings)
- [Modders' Gear Toolbox](https://github.com/Jods-Its/Modders-Gear-Toolbox)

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

### What the models and sounds are made with
- `tools/NewVehicle`: the mod's own vehicles (model, paint and preview pictures).
- `tools/CamperTool`: the motorhome's body and its textures.
- `tools/SoundLab`: every sound of the mod (`sounds.bin`).
- `trucks.txt` and `models.txt` only list names, places and numbers. With them the mod builds the game's pickups and sedans in a region that has none, out of what the game itself loads. **No file of the game is included in the mod.**

## What it touches
- It only writes its own files in `UserData`: `WorkingVehicles.cfg`, `WorkingVehicles_*.txt` (vehicles, parts, garage; written when the game saves, so both always match), `WorkingVehicles_bus_model` (a copy of the prison bus made from your own game, to bring it out in other regions) and debug reports when Debug mode is on.
- It does not use the network.

## Notes
- `HISTORY.md` is the development history before 1.0 (translated from the original Spanish `LEEME.md`); see `CHANGELOG.md` for the changes since 1.0.
- Code comments, documentation and identifiers are in English. Data files, settings keys and the part marker are in English; data from older versions (including `CamionetaConducible_*` files) is migrated automatically, so saved games, settings and parts are kept when updating.
- The code, the models and the sounds were made with the help of AI (Claude by Anthropic) and tested in-game by the author.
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
