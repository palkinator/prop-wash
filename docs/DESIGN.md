# Prop Wash: working agreement

Realistic FPV drone, steered with a 3Dconnexion SpaceMouse. A meadow and a city, a flight school, races and games. In-game language: English. Godot 4.8 C# (.NET 10) draws, `sim/` is plain C# without Godot. Namespace `Wash`. No downloaded models, textures, fonts or sounds: everything is computed. The sister game `../Orbital Rigger` (read only!) shows the style; code may be copied from it.

Units: metres, seconds, radians, kg. World Z up. Drone: X forward, Y left, Z up. Godot position = (x, z, -y).

## Stage three (now): a city, games, drone models
The player has passed all 19 lessons with three stars and is satisfied with the steering, which stays as it is (do not touch `Fc.cs`, `Drone.cs`). Wanted: a new map in an urban place, with games and training of its own, and several drone models that differ only in looks. Stage two (lessons, races, recorded opponents) is finished and must keep working.

There are now two places, `Place` in `sim/Place.cs`: `Meadow` and `City` (`docs/CITY.md`). A course, a lesson and a game know where they are (`Course.Where`, set it before the first gate; `Info.Where`). Ground height: `Place.Height(where, x, y)` or `course.H(x, y)`, never `Meadow.Hill` for something that can be in the city.

## Who owns what
| Name | Files |
|---|---|
| lead | `sim/Core, World, Place, City, Meadow, Drone, Fc, FreeCam, Trees, Course, Challenge, Games, Progress, State, Pilot`, `tests/fly`, `tests/city`, `game/Main*.cs`, `game/Audio.cs`, `game/SpaceMouse.cs`, `game/Video.cs`, project files, NAVOD, README |
| town | `game/View.cs, ViewLand, ViewTrees, ViewThings, ViewCourse, Mesh`, new `game/ViewCity*.cs`, `game/shaders/*` except video |
| street | `sim/Traffic.cs`, `sim/CityThings.cs`, `game/ViewStreet*.cs`, `game/ViewGuide.cs`, `game/ViewPlay.cs`, own new shaders `street*.gdshader` |
| drones | `sim/Models.cs`, `game/ViewDrone.cs`, `game/ViewRivals.cs`, `game/ModelView.cs`, own new shaders `drone*.gdshader` |
| races | `sim/Race.cs`, `sim/Courses.cs`, `sim/CityCourses.cs`, `sim/Racer.cs`, `tests/race/`, `game/rivals.bin` |
| school | `sim/School*.cs`, `tests/school/` |
| hunt | `sim/GamesHunt.cs`, `tests/hunt/` |
| work | `sim/GamesWork.cs`, `tests/work/` |
| interface | `game/Menu*.cs`, `game/Hud*.cs`, `game/Ui.cs` |

Write only your own files. The others are fixed: if something is wrong or missing there, report it, don't change it (urgent: SendMessage to "main"). Everyone works at the same time, so the files of the others change under you. Some are stand-ins at first and get their contents later, with the same names. Work and try things in your own project `work/<your name>/` (copy the sources in before each run, `work/lead/run.sh` shows how), because two builds of the same Godot project disturb each other. Never build or run in the main folder, never touch `dist/` (the player may be flying), never commit. When a part of yours is ready and compiles, copy it to its place at once, so that the others can use it; publish a first simple version early; never leave a file there that does not compile.

## Interfaces
All in `sim/`, read them there: `Place.cs` (Place, Mover), `City.cs`, `Course.cs`, `Challenge.cs` (Challenge, Mark, Coach, Stage), `Race.cs`, `School.cs`, `Games.cs` (GameInfo, Game, Thing), `Models.cs`, `Progress.cs`, `State.cs`.

Order of things in one millisecond (Main): `place.Move(0.001)` (traffic), `fc.Step(drone); drone.Step(fc.Out); task.Step(drone, fc, before, 0.001)`. A game moves its own `Movers` in its Step: set `At` for the new position and `V`, `Turn` to match. While `Stage.Count` the cap is zero and the drone stands; it listens from "go" on. Main puts the drone at `Start`/`Yaw` before the task begins, loads `task.Course` onto the place (`Place.Load`), puts `Game.Movers` into `place.Movers`, empties `News` into the sound, and shows the result page about 1.2 s after `Stage.Done`. After a crash button 3 puts the drone where `Back` says, the clock keeps running; in a game button 3 in the air calls `Press`. Button 4 begins again. In water, out of range, empty battery: as a crash. Lessons fix the way of steering; races and games are flown in Acro or Angle (`GameInfo.Only`), results are kept apart. In lessons, races and games the battery is new at the start and there is no wind in races and games. Traffic runs in free flight and where `Challenge.Traffic` says so. Sounds for `News`: count, go, gate, lap, miss, step, done, fail, pop, trick, photo, drop, bonus, tick.

```csharp
public partial class View {   // one per place, Main keeps both and has only one in the scene: new View(place); public bool Ready (the slow work on other threads is done, _EnterTree will not wait)
  partial void BuildStreet(); partial void ShowStreet(ViewState s, double dt);   // town calls them in Build and Sync, street fills them in: lamps, vehicles, street furniture (nothing to do in the meadow)
  partial void BuildPlay(); partial void ShowPlay(ViewState s, double dt);       // the same for Game.Things, in both places
}
public class ViewState { ... int Model, Paint; }   public class Other { ... int Model; }
public partial class ModelView : SubViewportContainer { public int Model, Paint; }   // drones: a model on a turning stand, for the menu page
public class Settings { ... public Where Place; public int Model, Paint; public Mode RaceMode /* races and games */; }
public partial class Menu : Control {
  public event Action<Mode> Fly;                    // free flight in Settings.Place, which the menu sets first
  public event Action<string, bool> Learn; public event Action<string, Mode> Race; public event Action<string, Mode> Play; // game id
  public event Action Again, Resume, ToPad, Home, Quit, SettingsChanged; public event Action<string> Sound;
  public void ShowMain(); public void ShowPause(HudState h, ModeStats[] byMode); public void ShowResult(Challenge c, bool better, bool watched); public void HideAll(); public void Nav(int dx, int dy, bool ok, bool back);
}
```
Main menu pages: Flight school, Races, Games, Free flight (place and way of steering), Drone (model and paint), Controls, Settings, Quit.

## The three ways to steer
Acro: the cap sets the turn rate, nothing levels. Angle: the cap sets the tilt, its forward slide the speed along the nose (full push `Cruise`); let go and it levels, brakes and stops, and with the lift in the centre it keeps its height. When the cap is tilted, the tilt counts alone. Sideways slide is not used. Free: the camera moves and turns with the cap in all six axes of its own, no gravity, no drone; it stops at solid things. In Acro lifting the cap adds throttle and pushing it down takes some away; the centre is hover. With "throttle stays" the lift moves the throttle and it stays there.

Changing from Free to Angle or Acro puts the drone into the air where the camera is; so Free is also a way to carry the drone anywhere.

Keys: arrows slide, PageUp/PageDown lift, W/S tilt, A/D lean, Q/E twist. 1/2/3 Acro, Angle, Free; T throttle stays, C camera (Free: speed 4, 12, 35 m/s), R to the pad, or lesson and race from the start; Space back in the air (Free: horizon straight), M mute, F11 full screen, Esc menu. 3D mouse: button 1 way of steering, 2 as C, 3 as Space, 4 as R, Menu menu.

Xbox controller (`game/MainPad.cs`): mode 2, the sticks move the same six axes as the cap. Texts are written once, about the cap; `game/Words.cs` turns them into throttle, yaw, pitch and roll while the controller is in use, so a new text should keep to the words lift, twist, tilt, lean, slide and "button 3".

## Look
Plain interface: no rounded corners, no gradients or shadows behind text boxes, no emoji, few colours, left-aligned. The city: a real European town, plain and believable, worn here and there, no science fiction and no neon. The meadow: a late summer afternoon, low sun, believable colours, not candy.

## Lessons from the last game
Report weaknesses first and plainly, even ones you think are small. Never loosen a check to make it pass. Look at your own pictures critically (things floating, sunk in, cut off, mirrored text). Say what you could not check.

## Headset
- Only with `--xr-mode on` (the game starts itself anew for it, `Main.Wear`), because Vulkan has to be made by the headset's runtime. Otherwise nothing of it is touched.
- `game/Goggles.cs`: the whole game (layers `back` and `front` of Main) is drawn into `Stage`, 1920 x 1080. The window shows a copy, the mouse goes through it. `Sheet` shows the same picture for an `OpenXRCompositionLayerQuad`, because a layer takes its viewport's picture away. The 3D world of the headset is empty and black.
- The stand-in headset, `tests/xr`: an OpenXR runtime in C# 5 for the compiler of Windows, and a door in IL that exports the one function the loader looks for. It writes the picture of every layer, its place, and what one eye would see.
- `game/HudGoggles.cs`: the display of a flight controller, on a grid of 53 x 20 (digital) or 30 x 16 letters (analog).
- `game/Desktop.cs`: windows of the program's own tests go to the first virtual desktop.
