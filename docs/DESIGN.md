# Prop Wash: working agreement

Realistic FPV drone, steered with a 3Dconnexion SpaceMouse. One drone, one meadow, a flight school and races. In-game language: English. Godot 4.8 C# (.NET 10) draws, `sim/` is plain C# without Godot. Namespace `Wash`. No downloaded models, textures, fonts or sounds: everything is computed. The sister game `../Orbital Rigger` (read only!) shows the style; code may be copied from it.

Units: metres, seconds, radians, kg. World Z up. Drone: X forward, Y left, Z up. Godot position = (x, z, -y).

## Stage two (now): new ways to steer, flight school, races
The player has flown the test flight with a real 3D mouse. Acro: "more freedom for harder steering, worth it" stays as it is and is the heart of the game. Angle: "the most stable, but I miss control of the speed" got it from the forward slide and is the way for training. Glide was a disappointment and is gone; in its place Free, a plain free camera in all six axes without physics.

## Who owns what
| File | Owner |
|---|---|
| `sim/Core, World, Drone, Fc, Free, Trees, Meadow, Course, Challenge, Progress, State, Pilot`, `tests/fly`, `game/Main*.cs`, `game/Audio.cs`, `game/SpaceMouse.cs`, `game/Video.cs`, project files, NAVOD, README | lead |
| `sim/Race.cs`, `sim/Courses.cs` (new), `sim/Racer.cs` (new), `tests/race/`, `game/rivals.bin` | Races |
| `sim/School*.cs`, `tests/school/` | School |
| `game/View*.cs`, `game/Mesh.cs`, `game/shaders/*` except video | Scenery |
| `game/Menu*.cs`, `game/Hud*.cs`, `game/Ui.cs` | Interface |

Write only your own files. The others are fixed: if something is wrong or missing there, report it, don't change it. Everyone works at the same time, so the files of the others change under you: `sim/Race.cs` and `sim/School.cs` are stand-ins at first and get their contents later, with the same names. Work and try things in your own project `work/<your name>/` (copy the sources in before each run, `work/lead/run.sh` shows how), because two builds of the same Godot project disturb each other. Never build or run in the main folder. When a part of yours is ready and compiles, copy it to its place at once, so that the others can use it; never leave a file there that does not compile.

## Interfaces
All in `sim/`, read them there: `Course.cs` (Gate, Beam, Course), `Challenge.cs` (Challenge, Mark, Coach, Stage), `Race.cs` (Flight, CourseInfo, Courses, Race), `School.cs` (LessonInfo, School, Lesson), `Progress.cs`, `State.cs` (ViewState, HudState, SoundState), `FreeCam.cs`.

Order of things in one millisecond (Main): `fc.Step(drone); drone.Step(fc.Out); task.Step(drone, fc, before, 0.001)`. While `Stage.Count` the cap is zero and the drone stands; it listens from "go" on. Main puts the drone at `Start`/`Yaw` before the task begins, loads `task.Course` onto the meadow (`Meadow.Load`), empties `News` into the sound, and shows the result page about 1.2 s after `Stage.Done`. After a crash button 3 puts the drone where `Back` says, the clock keeps running; button 4 begins the task again. Out of range, empty battery: as a crash. A lesson fixes the way of steering; a race is flown in Acro or Angle, times are kept apart. In lessons and races the battery is new at the start, damage and wind as in the settings (races: calm), and the free camera and other ways of steering are not available.

`Watch`: Main flies the lesson with `Lesson.Teacher` instead of the hand; the cap shown on the display is the teacher's.

```csharp
public partial class View {   // as before; new: draws M.Course (everything in Course.Beams, and the gates by their Look) and rebuilds it when M.Course has changed; Task.Marks, Task.Target and Then; Others; Free
}
public class Settings { ... public double Cruise = 72; /* km/h at the full forward slide in Angle, 30 to 110 */ public bool Brake = true; /* Angle brakes when the cap is let go */ public bool Rivals = true, Ghost = true; /* show the opponents; show the own best run */ }
public partial class Menu : Control {
  public Progress Progress; // set by Main before the first page
  public event Action<Mode> Fly;                    // free flight, Mode.Free is the free camera
  public event Action<string, bool> Learn;          // lesson id; true: watch the teacher
  public event Action<string, Mode> Race;           // course id, Acro or Angle
  public event Action Again;                        // the same lesson or race from the start (pause, result)
  public event Action Resume, ToPad, Home, Quit, SettingsChanged; public event Action<string> Sound;
  public void ShowMain(); public void ShowPause(HudState h, ModeStats[] byMode); // h.Task says whether it is a lesson, a race or free flight
  public void ShowResult(Challenge c, bool better, bool watched); // better: more stars or a new best time than before
  public void HideAll(); public void Nav(int dx, int dy, bool ok, bool back);
}
```
Going on to the next lesson or course from the result page is `Learn` or `Race` with the next id. Main menu pages: Flight school, Races, Free flight, Controls, Settings, Quit.

## The three ways to steer
Acro: the cap sets the turn rate, nothing levels. Angle: the cap sets the tilt, its forward slide the speed along the nose (full push `Cruise`); let go and it levels, brakes and stops, and with the lift in the centre it keeps its height. When the cap is tilted, the tilt counts alone. Sideways slide is not used. Free: the camera moves and turns with the cap in all six axes of its own, no gravity, no drone; it stops at solid things. In Acro lifting the cap adds throttle and pushing it down takes some away; the centre is hover. With "throttle stays" the lift moves the throttle and it stays there.

Changing from Free to Angle or Acro puts the drone into the air where the camera is; so Free is also a way to carry the drone anywhere.

Keys: arrows slide, PageUp/PageDown lift, W/S tilt, A/D lean, Q/E twist. 1/2/3 Acro, Angle, Free; T throttle stays, C camera (Free: speed 4, 12, 35 m/s), R to the pad, or lesson and race from the start; Space back in the air (Free: horizon straight), M mute, F11 full screen, Esc menu. 3D mouse: button 1 way of steering, 2 as C, 3 as Space, 4 as R, Menu menu.

## Look
Plain interface: no rounded corners, no gradients or shadows behind text boxes, no emoji, few colours, left-aligned. The meadow: a late summer afternoon, low sun, believable colours, not candy.

## Lessons from the last game
Report weaknesses first and plainly, even ones you think are small. Never loosen a check to make it pass. Look at your own pictures critically (things floating, sunk in, cut off, mirrored text). Say what you could not check.
