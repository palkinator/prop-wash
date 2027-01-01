# Prop Wash

A realistic FPV drone, steered with a 3Dconnexion SpaceMouse, an Xbox controller or an RC transmitter. A meadow and a city full of places for freestyle, a flight school with 27 lessons, 18 race courses, 13 games, an abandoned foundry for flying indoors, replays from seven cameras and six drones to choose from.

- **Acro**: the cap sets how fast the drone turns, like a real FPV transmitter
- **Angle**, for training: slide the cap forward for speed, tilt it to tilt the drone; let go and it levels, brakes and holds its height
- **Free**: a camera without physics that moves and turns with the cap in all six axes

The Xbox controller has the layout of an FPV transmitter in mode 2: throttle and yaw on the left stick, pitch and roll on the right one. The throttle stick springs back to the centre, so the centre is hover. Lessons, hints and the picture at the bottom of the display follow the device that was used last.

RC transmitters work over USB as a joystick. Those with EdgeTX or OpenTX (RadioMaster, Jumper, TBS, FrSky) fly at once with the usual channel order AETR; every other one is calibrated once under Controls, RC transmitter, which also puts its switches to use.

The picture can go straight into a VR headset with OpenXR, a Meta Quest over Link for example, where it looks like a pair of FPV goggles: a screen in the dark that goes with the head, with the display of a flight controller written into it (Settings, Goggles).

In the flight school a teacher can fly every lesson first and shows how the cap moves. The opponents in the races are recorded flights of the automatic pilot in the same physics. The games are about bursting balloons, finding gaps all over the city, tricks, filming a car, parcels, inspecting buildings, landing on a moving truck, and in the foundry putting out sparks, following another drone and finding its gaps. The six drones differ in their looks only, so times and medals count for all of them. Every flight is recorded and can be watched from the goggles, from behind, from beside the way or with a free camera, kept, and saved as a video (MP4, 1080p60 with sound). After a crash upside down the drone can turn itself over again, like the turtle mode of real flight controllers. Power, weight, turn rates and the sensitivity of every motion can be set; lessons, races and games fly with at most the standard drone.

Hover throttle, top speed, battery life and the wobble in the drone's own wash all follow from a physical model of the motors, propellers, battery and air, see [docs/PHYSICS.md](docs/PHYSICS.md). Houses, vehicles, trees, grass, sounds and everything else are computed when the game starts; only the sky (`PropWash.exe -- --paint file.bin`) and the graffiti in the foundry (`tools/graffiti.py`) were painted beforehand. Nothing else was downloaded but the fonts, see [docs/FONTS.txt](docs/FONTS.txt).

Keys and buttons: [NAVOD.md](NAVOD.md) (Slovak), or Controls in the game.

## Install
Návod po slovensky: [NAVOD.md, Inštalácia](NAVOD.md#inštalácia).

Windows 10 or 11 (64-bit), a graphics card with up-to-date drivers and about 300 MB of space. Nothing else has to be installed.

1. Open the [latest release](https://github.com/palkinator/prop-wash/releases/latest). No account is needed.
2. Under **Assets** click `PropWash-…-windows.zip`.
3. Right-click the file, **Extract All**, and choose a folder, for example `Documents\Prop Wash`. Not `Program Files`, the game could not be updated there.
4. Run `PropWash.exe`. If Windows says that it protected your PC, choose **More info**, **Run anyway**: the program is not signed.

Or without unpacking: save [Update.cmd](https://github.com/palkinator/prop-wash/releases/latest/download/Update.cmd) in a new, empty folder and run it. It downloads the whole game into that folder.

A 3D mouse, an Xbox controller or a transmitter only has to be plugged in; 3DxWare is not needed. To remove the game, delete its folder. Flights, times and settings lie in `%APPDATA%\Godot\app_userdata\Prop Wash`.

## Update
Close the game and double-click `Update.cmd` next to it. It compares the game with the latest release, downloads that and replaces the files. If GitHub does not answer it, it opens the page in the browser and waits for the file you download there.

## Build
Windows, .NET SDK 10 and Godot 4.8 (.NET version). Put the Godot export templates into `tools/templates`, then run `Build.ps1`. The game appears in `dist\Prop Wash`; `Build.ps1 -Zip` also packs it for a release. The number of the version is `config/version` in `project.godot`.

Tests: `dotnet run -c Release --project tests/fly`, the same with `tests/city`, `tests/school`, `tests/race`, `tests/hunt`, `tests/work`, `tests/forge` (games in the foundry) and `tests/film` (replays); `tests/fpv` flies drawn lines through the city and the foundry; most take the name of a part, so the parts can run side by side. The program tests itself with `PropWash.exe -- --uitest folder part`, parts: fly, crash, menu, pad, radio, osd, settings, city, school0 to school4, race0 to race4, game0 to game12, forge, replay0 to replay2. `PropWash.exe -- --pad 60` shows which sticks and buttons of a controller arrive. After a change of the flight controller, a course or something solid near one, check and if necessary record the opponents again: `dotnet run -c Release --project tests/race -- rivals`, then `-- --record game/rivals.bin [courses]`. The physics (`sim/`) is plain C# and needs no Godot. `tests/xr/run.sh folder -- --uitest folder goggles` runs the game with a stand-in headset that keeps the pictures it gets.

## Made with
[Godot Engine](https://godotengine.org/license), MIT licence, and fonts under the SIL Open Font License, see [docs/FONTS.txt](docs/FONTS.txt).
