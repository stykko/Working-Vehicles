# Changelog

## 1.8.5
- Fixed engine parts that could no longer be repaired. The accessory belt, the fan and the A/C compressor do not stop the engine when they break, so they kept wearing down to 0 %, and the game hides the Repair button of an item at 0 %. Parts now stop at 1 %, and the ones already at 0 % can be repaired again.
## 1.8.4
- Fixed the game's own engine covering the mod's engine in trucks whose original look was built in another region (1.8.2): what was left of the truck used as a base had a second, empty `engine` object, and that one was hidden instead of the real one.
## 1.8.3
- **Driver camera fixed for new installs**: the truck and the car now come with the author's tuned camera position (truck about 9 cm higher, car about 12 cm to the right). Before, the mod shipped with an old position and players had to adjust it by hand in debug mode. Settings files that still have the old default are updated; a camera you adjusted yourself is kept.
## 1.8.2
- **Trucks keep their original look** in regions that do not have them, also after restarting the game (work truck, cannery truck, Blackrock pickups, the red and the other pickups). 1.8.1 brought the vehicle back with the look of another truck of the region; now the mod builds the original one from the game's own meshes and paints, over a truck of the region that lends the working parts (doors, hood, glovebox, lights).
## 1.8.1
- **Fixed vehicles vanishing after restarting the game** when they had been taken to another region with the garage (motorhomes included). The game only has each vehicle model inside the regions where that vehicle exists, and the copy the mod keeps is lost when the game closes, so the mod could not build it again and skipped it without a word. **Vehicles lost this way are still in the mod's data and come back with this version.**
- If a vehicle's own model is not loaded, it is now built with the most similar one in the region (truck for truck, car for car), with its motorhome, glovebox, parts, battery and fuel. It gets its own look back when its model is available (visit its region and come back without closing the game). If there is no similar model either, the vehicle goes to the garage (F3) and a message says so.
## 1.8.0
- **Gas stations are turned on by the player**: the mod no longer searches the world for fuel pumps twice a second near a truck (it cost frames). Next to a truck's fuel cap a hint says to press **G** (Mod Options: *Gas station key*); that searches once for a pump within 15 m and it stays on until you go about 45 m away. Also works with a jerry can in the inventory.
- **Removed driving to other regions** (the "[Enter] Drive to ..." hint near the edge of a region). Enter could travel instead of starting the engine, and the vehicle could be lost on the way. Use the garage (F3) to take a vehicle to another region.
- **Fixed items duplicating in the glovebox / trunk** of a vehicle taken out of the garage: the copy no longer brings the items (or the loot list / loot table) the game had given the original vehicle; only what the vehicle really held comes back.
- **The player no longer walks** while the engine menu or Inspect engine is open (W, A, S, D do nothing; the mouse still looks around).
## 1.7.0
- **Easy mode** (Mod Options, off by default): engine parts and the battery come off and go on straight from the engine menu (pick the part with the arrows, Enter), as before 1.4.0, with no bolts to turn. The order still counts (what is in the way comes off first). Inspect engine still works.
- **Performance**: the engine (about two thousand small shapes) is merged into a few meshes per part once it is built; bolts, spark plugs, boots and what turns stay separate. Far fewer draw calls with the hood open. Pointing at parts in Inspect engine no longer calls the game for every piece every frame. The engine group is only moved when it changes.
- **Low-resource mode** now also lightens the engine: rounder shapes with fewer sides, no shadows, no oil and rust marks, no animation, and it is only drawn within 15 m (30 m normally).
- Removed the two bolts at the ends of the valve cover, the two timing cover bosses that hung in the air once the cover was off, the lifting eyes (the loose discs on the cylinder head), the data plate in front of the timing belt and the four discs by the upper radiator hose. The dipstick has a ring handle instead of a disc.
- What is connected to a part goes away with it instead of hanging in the air: hoses, vacuum and fuel lines, throttle cable, catalytic converter and oxygen sensor with the cylinder head; the A/C lines with the compressor; the starter cable with the starter.
- Pulling a spark plug boot off plays the old rubber pop again (pushing it back on keeps the new click).
- The log shows the right version when the mod loads.
## 1.6.0
- **Inspect engine has two modes**, changed with the left / right arrows: **Take apart** (loosen bolts, pull boots, take parts off) and **Assemble** (put parts back and tighten). The "+ part" labels of empty places only show when assembling, so they no longer cover the parts you want to click (e.g. the camshaft under the valve cover's label).
- **Part list with the up / down arrows**: the selected part blinks for a few seconds, green if it can come off now, yellow if not, and the parts in its way blink red. Assembling: green if it is in place and tight (or can be installed), yellow if not.
- **Hold the click to turn a bolt** (about 1 s with simple tools, 0.7 s with quality tools; spark plugs a little longer, boots and clips 0.35 s), with a progress bar under it. Let go and it goes back.
- **Fewer, quieter bolt markers**: they appear as the cursor gets close (all of the selected part's while it blinks). The valve cover has 10 bolts instead of 18.
- **The fan is a part**: new model (seven curved, twisted blades on a hub with 4 bolts to the fan clutch) and a proper shroud (a ring with four arms to the radiator). It has to come off before the accessory belt. Optional: the engine runs without it.
- **The engine moves when it runs**: pulleys, fan, camshaft and sprockets turn and the engine shakes a little on its mounts, only with the engine running and the player outside the vehicle (nothing moves while driving, to save frames).
- Thermostat housing rebuilt: a cast box on the side of the head with a gooseneck into the upper radiator hose (the two loose discs are gone); hose clamps are bands around the hose instead of discs.
- New sound for the spark plug boots (rubber creak and a muffled release; a click when it goes back on).
- The key prompts of the inspection are centered at the bottom of the screen (they went off the left edge).
- Saves of 1.5.x load: the fan starts installed; the loose-bolt state of the battery moves to its new slot.
## 1.5.1
- Fix: the engine menu (H, hood open) had its title and status line drawn twice as big, on top of the first rows, and the buttons (Inspect engine, garage, snow, motorhome, exit) were gone. The menu rows were still sized for six parts.
- The pictures of the new parts in the engine screens are drawn light grey, like the other part icons (the belts and dark castings could not be seen on the dark panel).

## 1.5.0
- **New removable engine parts**, each with its own 3D model, bolts, wear, workbench repair and inventory item:
  - **Camshaft** on top of the cylinder head: shaft with eight lobes, five bearing caps held by 10 bolts and a toothed sprocket in front. To reach it: accessory belt, timing cover, timing belt and valve cover off first.
  - **Timing belt** (toothed) between the crank sprocket and the camshaft sprocket, with its own tensioner; it comes off by slackening the tensioner bolt.
  - **Timing cover** over the front of the engine, 6 bolts.
  - **Accessory belt** (serpentine) around crankshaft, A/C compressor, water pump, tensioner and alternator, now computed with real tangents so it no longer goes through the alternator. Slacken the tensioner bolt to take it off.
  - **A/C compressor** on the right of the block, 2 bolts. Without it, broken or without the accessory belt, the A/C does not work.
  - **Starter motor** under the left side of the block, 2 bolts.
- Removal order like a real engine: accessory belt → timing cover → timing belt → valve cover → camshaft → cylinder head → head gasket; the alternator and the A/C compressor need the accessory belt off.
- Without the accessory belt the alternator does not turn: the battery does not charge while driving. Missing or broken timing cover, accessory belt or A/C compressor do not stop the engine; everything else does.
- **Spark plugs come out once unscrewed**: they leave their hole and, when the last one is out, the set goes to the inventory by itself (before, clicking a loose plug screwed it back in).
- **Better bolts**: a real hex head with a thin washer and a threaded shank going into the hole, instead of a round nut sitting through the metal. Battery terminals have a split clamp with its pinch bolt.
- Engine bay tidied for the new parts: thermostat moved to the side of the head, steering pump removed, heater and radiator hoses and A/C lines re-routed, starter cable along the fender.
- **Sounds** in Inspect engine: the author's own recorded sound when a part comes off or goes on (six cleaned-up takes, slightly lower when installing), a ratchet while a bolt turns and a rubber pop for boots and clips.
- The engine menu shows the parts in two columns, with a picture of each new part.
- Saves of 1.4.0 load: the new parts start installed, in a condition close to the original ones; the loose-bolt state of the battery moves to its new slot.
## 1.4.0
- **Inspect engine**: new option in the engine menu. A workshop-style camera orbits the open engine (right drag, wheel to zoom, WASD/QE or middle drag to move, F to focus, H/Backspace/Esc to exit) while the player stands still.
- **Bolts**: every part is held by its own fasteners: 18 valve cover bolts, 10 cylinder head bolts (under the cover), 4 spark plugs that unscrew, 4 plug boots and 2 distributor cap clips, 2 alternator bolts and 2 battery terminal clamps. Click to loosen or tighten; bolts, plugs and clamps need simple or quality tools (quality tools are faster).
- A part comes off with a click once all its fasteners are loose and nothing is mounted on it; a missing part is put back by clicking its empty spot, and it starts loose. A loose part keeps the engine from starting (... is not tightened). The state of every bolt is saved with the game.
- The engine menu now only shows the state of the parts; installing and removing is done in the inspection.

## 1.3.4
- **No more boxes of nails**: the game has no nails of its own, so the mod no longer adds an item just for the recipe. The *Motorhome body kit* now takes 40 reclaimed wood, **37 scrap metal** (the 25 of before plus what the nails took), 12 cloth and tools, 24 hours. New option key `CamperKit_ScrapMetalTotal`; `CamperKit_NailBoxes`, `NailBox_ScrapMetal` and `NailBox_Minutes` are gone. Boxes of nails already in a save still load (they are just no longer craftable or needed).

## 1.3.3
- Interior wood back to the 1.3.0 look (floor, walls, trims, door), except the grey-washed ceiling planks of 1.3.2, which stay.
- **New windows, like the game's houses**, inside and outside: a thick weathered grey-brown wooden frame (stepped, so it reads bevelled) with a deeper sill, a dark red-brown painted sash and muntins splitting the glass into panes (4 x 2 on the side walls, smaller ones in the bunk, the door and the skylight), and frosted glass painted the way the game paints it: every pane with frost around its edge, an angular clearer middle (dark blue from outside, grey-blue from inside), snow at the bottom, a few specks and light chips. The door's painted window outside matches.

## 1.3.2
- The 1.3.1 watercolour pass is gone (the 1.3.0 look was better).
- **Interior wood repainted like the game's own wood** (studied from its wall, floor, trailer and furniture textures): narrow planks of a few muted colours side by side (browns, olive and reddish on the floor, now and then a cool slate plank on the walls, grey-washed boards on the ceiling), soft dark plank edges, dark ragged gaps, staggered butt joints on the floor, the grain made of long brush strokes along the plank with the TLD brush (lighter, darker and cool blue-grey), and fine grit. Door, trims and beams use the same wood.

## 1.3.1
- Motorhome textures (outside and inside) get a watercolour pass, as suggested by players: softer, blurred brushwork, large colour blooms with faint darker wet edges, a slight warm/cool drift and a fine paper grain. Glass and lights stay crisp.

## 1.3.0
- **Over-cab bunk alcove** inside the motorhome, where the nose of the body goes over the cab: a raised floor the whole width of the room (about 1 m up), with a short ladder, two little windows at its end and a ceiling raised over it. It is sized to just take the game's beds (Rustic Bed variants, the safehouse / quilted bed): the mod measures them from the game's own prefabs the first time you are in a region (log `[Camper] over-cab bunk for a bed of ...`) and remembers the size in `UserData\WorkingVehicles_bunk.txt`. Until then, a size for a double bed.
- **New look, closer to the game's own art**: the body is repainted in the truck's slate navy with a dull steel band and an old brass ornament, worn and dirtier at the bottom; the inside woods are muted and greyer. Both are hand-painted with the author's TLD brush (dabs at random sizes and angles) and colour-graded like the game (less saturation and contrast, a touch of cold air).

## 1.2.1
- Fix: inside the motorhome things could not be moved or placed (right click / place mode) and furniture could not be placed. The room's floor and walls took the layer of the largest flat object of the interior scene, which was a decoration (a rug), so they were on the **Decoration** layer: the game's placement ray skips that layer. The floor is now on the game's **Ground** layer and the walls on **Buildings** (checked against the game's placement and physics masks; never Decoration).
- The motorhome's room is never `out of bounds` for placing things (it lies beside the interior scene's own building).
- Diagnostics: the log says which layers the room uses (`[Camper] room layers: ...`) and, the first times per visit, what the game answers when you place something in it (`[Camper] placing ...`).

## 1.2.0
- **The motorhome is now a real interior scene.** Going through the rear door saves, fades out and loads an interior scene of the game (like any house door), instead of moving the player to a room 600 m above the truck (the game took that for flying). Each motorhome has its own save inside that scene (`<scene>_WVCamper<id>`), so what you leave inside is saved by the game itself and every motorhome keeps its own things. Coming out loads the region again and puts you behind the truck. Loading a game saved inside works. Base scene option: `Camper_InteriorScene` (default `DamTrailerB`).
- **Empty interior**: no bunk, wardrobe, pantry, stove or lantern any more, so you can furnish it as you like. The room keeps its walls, floor, ceiling, door and windows (daylight follows the time of day). The garage (F3) cannot be used inside.
- **Dearer, more realistic recipe**:
  - New item **Box of nails**, forged at a forge: 3 scrap metal, 1 hour (at the workbench with a hacksaw only if the game has no forge recipe to copy).
  - **Motorhome body kit**: 40 reclaimed wood, 25 scrap metal, 4 boxes of nails, 12 cloth, simple or quality tools, 24 hours of work (can be split), 25 kg.
  - New option keys (`CamperKit_*`, `NailBox_*`), so the new amounts replace the ones of 1.1.0.
- From 1.1.0: what was in the wardrobe and the pantry appears on the floor of the new interior the first time you go in; a game saved inside the old room puts you back next to the truck; removing the motorhome requires it to be empty.
- Fix: items could not be recreated from saved data with game 2.61 (the last parameter of `InstantiateAndDeserializeGearItem` changed); the hooks now find every version of it.
- Preview tool: near-plane clipping (large walls no longer vanish in interior previews); box of nails texture, model and icon.

## 1.1.0
- **Motorhome (casa rodante)** for trucks:
  - New item **Motorhome body kit**, crafted at the workbench (default: 15 scrap metal, 12 reclaimed wood, 8 cloth, simple or quality tools, 8 hours of work; the hours can be split in several sessions). Recipe, weight and hours are options.
  - Installed from the engine menu (H with the hood open): new row **Install motorhome** / **Remove motorhome**. Trucks only: the row does not appear on cars. Removing it gives the kit back (the wardrobe and the pantry must be empty).
  - Its own 3D model (navy plank body with a gold scroll ornament, over-cab nose, rear door, ladder, lights, roof vent and stovepipe) measured and fitted to each truck, with collisions and a snow cover when the truck has snow. Fine adjustment options (width, height, forward).
  - **The motorhome is an interior**: the rear door (H) leads to a room of its own, with an `IndoorSpaceTrigger` so the game treats it like the inside of a house (no wind or weather, warmer than outside). Inside: bunk to sleep / pass time, wardrobe (60 kg) and pantry (30 kg) that keep their contents, a wood stove (firewood, logs, sticks or coal; +15 °C while it burns, up to 12 h), a lantern, windows that follow the daylight. Things left on the floor are put in the wardrobe when you leave. Saving and loading inside the motorhome works.
  - It travels with the truck: in the garage (F3) and to other regions.
- **Drive to other regions**: near a transition to another outdoor region, while driving, a hint shows `[Enter] Drive to ...`. The vehicle (with its motorhome, parts, fuel and everything it carries) is taken along and placed in front of you in the new region. Options: on/off, key, radius.
- The engine menu skips every hidden row (before, two hidden rows in a row could leave the selection on a hidden one).
- The build no longer copies the DLL to the game when `-p:NoCopy=true` is passed.

## 1.0.19
- Fix: with 1.0.17 and 1.0.18 the game hung at the main menu (endless `Localization.Get` errors). The mod touched one of its own static members during start-up, which made its static initializers run before the game's language was ready. That reference now lives in a separate class, and the engine-menu option list no longer asks for texts in a static initializer.

## 1.0.18
- Fix: the game could hang at the main menu with 1.0.17 (no text, endless `Localization.Get` errors in the log). The new hooks on `SaveGameSystem.SaveSceneData` and the prefix on `SaveGlobalData` were removed; the garage contents are now copied (also) right when the game saves, using the hook that already existed. Copy interval stays 1.5 s.

## 1.0.17
- Fix: items left in the trunk / glovebox of a vehicle taken out of the garage could be lost. What the vehicles hold was only copied every 5 seconds and not when the game saved or when you left the region, so the latest changes were missing. It is now copied every 1.5 seconds, right when the game saves, and a vehicle that was just rebuilt is not copied for 3 seconds (so a half-loaded container cannot overwrite the saved contents). The log shows `[Garage] contents of ... changed: A -> B chars`.

## 1.0.16
- Fix: a vehicle taken out of the garage could disappear from its region after you went into a building or to another region and came back. It was being saved under the *active* scene instead of the scene it really is in, so it ended up registered in the wrong place. It is now saved under its own scene, and it is put back whenever its scene is loaded. New `[Garage] ... is now in scene` / `put back in scene` log lines.

## 1.0.15
- **Cleaning the snow moved to the engine menu (H, with the hood open)**: new button "Clean the snow (xx %)", shown only when the vehicle has snow. It no longer makes in-game time pass ("15 minutes" removed) and F2 no longer cleans. It takes up to 30 real seconds at 100 % snow, less with less snow. Backspace or walking away cancels it.
- **Cars vs trucks**: cars are now faster on the road (new option **Car speed on the road**, x1.3 by default) and slower on snow and any ground that is not a road (**Car speed off the road**, x0.6). Trucks keep their base speed everywhere, so on the road a truck is a bit slower than a car. Road detection is a heuristic; the log prints `[Surface] ...` lines with what the vehicle is standing on.
- **Run over animals**: a vehicle hitting an animal at more than about 16 km/h kills it instantly (option **Run over animals**). Log lines `[RunOver] ...`.

## 1.0.14
- New option **Fuel pumps only during an aurora**: without an aurora the pumps have no power (they show a message and neither the truck nor jerry cans can be filled).
- The engine left running is now **heard from outside** after you get out (3D sound from the vehicle). It burns a little fuel at idle and shuts off when it runs out of fuel or loses power (aurora over, with the aurora-only option). Vehicles saved while running sound again when you load the game.
- **Uphill slopes slow the vehicle down**: the steeper the slope, the lower the top speed and the faster it loses speed; flat ground and downhill are unchanged. New option **Uphill slowdown** (0 = off, 1 = normal, 2 = a lot).
- **Cleaning the snow is now done from outside**: look at the vehicle, press the vehicle menu key (F2 by default), choose "Clean the snow". It is a timed action (about 4 real seconds) that makes 15 in-game minutes pass. From the seat the snow can no longer be removed.

## 1.0.13
- Vehicle detection no longer depends only on `FindObjectsOfType`: if another mod filters that search (e.g. SeamlessInteriors), a second search is used. This should fix vehicles not being detected (hood not opening, no vehicle to spawn from the garage).
- The log now says how many vehicle doors each scan found (`[Vehicles] scan in scene ...`).

## 1.0.12
- Fixed the alternator's repair panel (game 2.58/2.59) showing half drawn with extra options: the game's materials table fails with 3 materials, so parts now ask for 2 at most (the alternator needs fuses and wires; scrap metal is no longer requested).

## 1.0.11
- Fixed (game 2.58/2.59): repairing engine parts at the workbench always said "not enough materials". The repair materials are now registered with the game's real item name.
- The repair materials found are always written to the log.

## 1.0.10
- Fixed for The Long Dark 2.58/2.59: engine parts were duplicated endlessly in the inventory and could not be installed (the game removed `ObjectGuid.Get()` and `GearItem.LoadGearItemPrefab`). Identifiers and prefabs are now looked up in a version-tolerant way.
- If a part cannot be registered, the created copy is removed instead of being left in the inventory.

## 1.0.9
- Performance: the engine model of an open hood is only shown within 30 m of the camera (many open hoods around the map made the game lag).
- Working radio: click the radio on the dashboard to open a small menu (turn on / off, volume, previous / next song). It plays your own songs from the folder `Mods\WorkingVehicles` (`.wav` files only). It works with the engine off too, draining the battery like the lights do. The menu also has a pause / resume option. If you leave the radio on and get out, it keeps playing from the vehicle (quieter and muffled, like through closed doors) and keeps draining the battery, until it dies or you walk far away.
- Performance: the scan of every game item that gives names and models to the engine parts now runs every 3 s instead of 1.5 s, and a per-frame allocation was removed. New option "Low-resource mode" (Mod Options): the background scans (parts, vehicles, garage, pumps) run about 5 times less often, for weak computers.
- A third physical button on the dashboard, right below the lights button: in cars it unlocks the trunk so it can be searched without a prybar; in the pickup truck it opens and closes the tailgate (EXPERIMENTAL: the tailgate is part of the body model, so the mod cuts its triangles out into their own piece; the log shows `[Trunk]` lines with what it found). The lever turns blue when open / unlocked. The option "Trunk button in cars" (Mod Options) removes the button from cars if the free unlock is considered too easy. The tailgate has its own collision that moves with it, and the body's collision loses the closed tailgate.
- Jerry cans as fuel cans: with a jerry can in the inventory, look at a pump and hold click to fill it; look at the truck's open fuel cap and hold click to pour the can into the tank. The can always keeps 1 % so the game does not destroy it when it empties. Any jerry can with kerosene works (also the ones found in the world). The fuel from the pumps goes into the can as kerosene, so it also fuels lamps; the option "Fill jerry cans at the pumps" (Mod Options) turns pump filling off.
- Translations of the Mod Options page (contributed by a community member): English, Spanish, Russian and the rest of the game languages (the other languages still show English for now). They follow the game's language and are stored in `localization.json` (embedded; a copy in `UserData/WorkingVehicles/localization.json` overrides it). The "Language" option was removed: the mod's own menus and messages are in Spanish when the game is in Spanish and in English otherwise.
- More detail in the engine bay: A/C compressor with pulley, clutch and lines to a receiver-drier and the firewall, catalytic converter and oxygen sensor on the exhaust pipe, brake lines from the master cylinder, and strut towers with plates and nuts.
- The engine parts now LOOK their condition, both mounted on the engine and as items in the inventory / on the ground / in the hand: new ones are clean, used ones get a few oil stains, worn ones add rust patches and oil drips, ruined ones are covered. Metal darkens and rusts, rubber and plastic dry out and turn dusty grey. The marks are glued to the part's own surfaces. The look follows the item's condition (4 levels: 85 %, 60 %, 35 %).
- The valve cover was redone: no more bolts on top; the fixing bolts are around the flange and the oil filler cap is one solid piece resting on the cover (it was floating).
- Menus no longer allocate a string per letter per frame (less garbage collection while a menu is open).
- The engine screen (H with the hood open) now replicates the game's own look: painted panel frame with a rough light rim, engine icon in the header, one row per part with its icon, name, painted condition bar and value ("86%", amber "36% WORN", red "MISSING / USELESS"), a hairline, centered painted buttons (store the vehicle / EXIT), the engine-parts count underneath and the key hints below the panel. Icons, frame and bar texture are bundled inside the mod (no extra files).
- The other menus (vehicle, garage) use the same frame, header, separators and painted bars.

## 1.0.8
- New: **Garage**. Look at the engine with the hood open, press H and choose "Store the vehicle in the garage" (it asks for confirmation). The vehicle disappears from the world. Press F3 (changeable in Mod Options) anywhere, in any region, to open the garage and take a vehicle out in front of you. It comes back with everything it had: engine parts and their wear, battery and its charge, fuel, snow and steering wheel. A vehicle taken out and left in a region stays there (also after saving and reloading).
- The garage is saved with the game (`WorkingVehicles_garage.txt`, only when the game saves). To build a vehicle in a region where it does not exist, the mod keeps a copy of each model it has seen during the session; after restarting the game, get near a vehicle of the same type once before taking it out.
- The garage remembers the exact vehicle (color included), not just its model.
- The glovebox and trunk contents travel with the vehicle (and stay inspected). If something is not restored, the log shows `[Garage] container ...` lines and the container API of the game.
- F3 no longer turns the mod off (the "toggle mod" key was removed).

## 1.0.7
- New look for every menu and message, using colors sampled from The Long Dark's own screens (inventory, item details, pause menu): flat near-black panels and tiles with no borders or rounded corners, the petrol-blue gradient of the selected tile, white / grey tracked upper-case text, amber for worn and red for critical, dark flat buttons like SOLTAR / ATRÁS, and on-screen hints over a soft dark band. The system font is chosen to resemble the game's (Bahnschrift / Segoe UI), with the default font as a fallback.
- New option "Vehicles only during an aurora" (Mod Options): trucks and cars only start and run while an aurora is active; when it ends the engine shuts off.
- Cars have their OWN settings, so tuning a car no longer changes the truck: driver camera (left/right, up/down, forward/back), engine height and size, dashboard size, steering wheel speed and center adjustment, km per liter (Mod Options, debug mode), top speed / acceleration / braking / handbrake / drag / turn rate / collision box (`WorkingVehicles.cfg`, `Car_...` entries), and the dashboard adjustment (saved in `WorkingVehicles_dashboard_car.txt`).
- The mod ships with the tuned car engine (height/size) and car dashboard positions as built-in defaults. Every time you sit in a vehicle the log prints the settings in use (`[Options] CAR/TRUCK settings in use ...`).
- Cars can now be driven with the same system as the truck: engine, starter, battery, fuel and refuelling, dashboard, hood with removable parts and wear. Vehicles are detected as cars by name (sedan, coupe, wagon, SUV, "Car...") or by having a hood hinge and a door; tractors, trailers and snowmobiles are excluded.
- The log lists which vehicles were detected as truck/car. If a car is still not detected, report the name printed in the log.

## 1.0.6
- Fixed: the front wheels of the Breyerhouse truck did not turn. A flat piece at the front of the body (0.54 x 0.33 x 0.10 m) was mistaken for the front wheels. Wheel detection now requires a round shape (disc).

## 1.0.5
- Fixed: the truck at Breyerhouse (Mystery Lake) was not detected. A vehicle is now treated as a truck if its name contains "Truck" or "Pickup", or if it has a hood hinge and a fuel-cap hinge (whatever its name). The root of the vehicle is also found when it is not under an "ENCAMPMENT_..." object.
- The log now says which vehicles were detected as trucks and which were not.

## 1.0.4
- Report files and debug messages in the `.cfg` are off by default.
- Fixed: the battery now only drains when starting the engine and when the lights or A/C are on with the engine off. With the engine running it recharges (before, the drain cancelled the recharge).

## 1.0.3
- Option names, `.cfg` keys and the part marker stored in saved games renamed to English. Old settings, `.cfg` and saved parts are migrated automatically (old marker is still read).
- Data files renamed to English (WorkingVehicles_positions.txt etc.). Saved progress from the old file names is copied and merged automatically (old files are never touched), and an empty part registry can no longer wipe saved data.
- Headlights moved down and back, taillights up and forward.
- Dashboard calibration text and diagnostic logs now bilingual/English; internal object names renamed.
- Embedded images and the optional custom texture folder renamed to English (the old texture folder is still read).
- Spanish history translated to English (HISTORY.md).
- Debug mode is now off by default.
- Source code: classes, methods, fields, variables and source files renamed from Spanish to English. No gameplay changes; saved games and settings are preserved.

## 1.0.2
- Log messages, debug option labels and the `.cfg` descriptions are now in English. No gameplay changes.

## 1.0.1
- Only the trucks can be driven now. Other vehicles (sedan, tractors) have no engine, battery or fuel and handled badly; there is an experimental option in Mod Options to enable them again.
- Gravity: driving off a cliff or ledge now makes the truck fall and land instead of floating.
- If the truck falls through the map (no ground below for a few seconds), it is put back at the last place where it stood on the ground.

## 1.0.0 — Working Vehicles
First public release (formerly "Camioneta Conducible").

- Drivable trucks: acceleration, braking, reverse, handbrake, steering, collisions and terrain following.
- Engine with starter sequence and generated sounds; fuel consumption (about 11 km/L) and refuelling at gas station pumps.
- Working dashboard: RPM, fuel and speed gauges, lights button and A/C button.
- Cabin heater (A/C) that raises the interior temperature gradually, up to about 10 °C.
- Battery that drains with the engine, lights and A/C and recharges while driving.
- Hood with a detailed engine. Removable parts: battery, alternator, spark plugs, ignition wires, valve cover, cylinder head, head gasket. Parts are real inventory items.
- Parts wear with distance (option: Brutal 4 % / Hard 2 % / Normal 1 % / Easy 0.5 % / Very easy 0.25 % / No wear, per 10 km).
- Workbench repair of every part, using game materials (scrap metal, wire, fuses, nuts and bolts) and basic or high-quality tools.
- Snow on the vehicle that can be removed and slowly builds up again.
- Vehicle state (position, fuel, battery, parts) is stored per saved game and only written when the game saves.
- English / Spanish language option; volume options; optional removal of motion blur.
- Debug mode (Mod Options) shows the test and tuning options; it is on by default in pre-release builds.
