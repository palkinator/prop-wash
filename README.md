# Prop Wash

A realistic FPV drone, steered with a 3Dconnexion SpaceMouse. One drone, one meadow, a flight school with 19 lessons and 9 race courses.

- **Acro**: the cap sets how fast the drone turns, like a real FPV transmitter
- **Angle**, for training: slide the cap forward for speed, tilt it to tilt the drone; let go and it levels, brakes and holds its height
- **Free**: a camera without physics that moves and turns with the cap in all six axes

In the flight school a teacher can fly every lesson first and shows how the cap moves. The opponents in the races are recorded flights of the automatic pilot in the same physics.

Hover throttle, top speed, battery life and the wobble in the drone's own wash all follow from a physical model of the motors, propellers, battery and air, see [docs/PHYSICS.md](docs/PHYSICS.md). Trees, grass, sounds and everything else are computed when the game starts; only the sky was painted beforehand (`PropWash.exe -- --paint file.bin`). There are no downloaded assets.

Keys and buttons: [NAVOD.md](NAVOD.md) (Slovak), or Controls in the game.

## Build
Windows, .NET SDK 10 and Godot 4.8 (.NET version). Put the Godot export templates into `tools/templates`, then run `Build.ps1`. The game appears in `dist\Prop Wash`.

Tests: `dotnet run -c Release --project tests/fly`, the same with `tests/school` and `tests/race`. The program tests itself with `PropWash.exe -- --uitest folder part`, parts: fly, crash, menu, school0 to school2, race0 to race2. After a change of the flight controller or a course, record the opponents again: `dotnet run -c Release --project tests/race -- --record game/rivals.bin`. The physics (`sim/`) is plain C# and needs no Godot.
