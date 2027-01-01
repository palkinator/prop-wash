// What the program tells the picture, the display and the sound. Filled in by Main every frame; the receivers never change it.
namespace Wash {
  using System.Collections.Generic;

  public enum Cam { Fpv, Chase, Ground, Set }           // from the drone, behind the drone, eyes of the pilot standing at Place.Watch; Set: straight ahead from Eye itself, for replays
  public class Other { public Pose At = Pose.Identity; public int Colour, Model; public bool Ghost; public string Name = ""; } // another drone in the race; Ghost: the player's own best run, drawn as a thin shape of light
  public class ViewState {
    public Pose Drone = Pose.Identity;                  // where it is now
    public Pose Eye = Pose.Identity;                    // where it was when the camera took the picture (video delay); the FPV camera uses this one
    public double CamUp = 25, Fov = 120;                // tilt of the FPV camera upwards, degrees; horizontal angle of view, degrees (90 to 150)
    public Cam Camera; public V3 V, Wind;               // speed of the drone and wind at 3 m height, world
    public double[] Rpm = new double[4], Push = new double[4], Prop = { 1, 1, 1, 1 }; // rad/s; thrust in N; 1 whole .. 0 gone. Order: rear right, front right, rear left, front left
    public double Ground, Time; public bool Off;        // height above the ground, seconds, motors switched off
    public int Model, Paint;                            // which drone the player has chosen, see Models
    public bool Free;                                   // free camera: the picture is taken at Eye itself, straight ahead, and the drone is not drawn. Camera is always Fpv then
    public bool Cut, Bare;                              // Cut: this picture does not follow from the last one, so a camera that moves with a delay starts anew; Bare: the drone is not drawn
    public Challenge Task;                              // the lesson or race being flown, or null: Marks, Target and Then of Course.Gates
    public readonly List<Other> Others = new List<Other>();
  }
  public class HudState {
    public Mode Mode; public bool Hold;                 // Hold: throttle stays where the cap has left it
    public double Throttle, Hover;                      // 0..1 now, and what hovering needs
    public double[] Cap = new double[6];                // what the drone gets, -1..1: right, forward, up, tilt forward, lean right, twist right
    public double Volt = 25, CellVolt = 4.2, Charge = 1, Amp, UsedMah; // whole battery, one cell, 0..1
    public double Speed, Height, Climb, Distance, HomeTurn, Time;       // km/h, m, m/s, m from the pad, direction of the pad relative to the nose (rad, positive = to the right), seconds in the air
    public double Pitch, Roll, CamUp;                   // of the drone, degrees: nose up positive, right side down positive; camera tilt, degrees up
    public bool Landed = true, Crashed, Off, LowBattery, Empty, OutOfRange, Recentre, CanFlip, Flipping, Direct, Take; // Direct: the left stick of the controller is the throttle itself; Take: it has to be brought to the bottom or to the present throttle before it counts; Recentre: the drone waits until the cap is let go; CanFlip: after this crash turtle mode can put it back on its feet; Flipping: it is doing so
    public int Broken; public double Signal = 1, Dirty; // broken props; radio 0..1; 0..1 flying in its own wash
    public Cam Camera; public string Note = "";         // short line for the pilot, or empty
    public bool Mouse, Pad, Muted, Sticks = true; public string MouseName = ""; public double Fps;
    public bool Osd; public string Name = ""; public int Kind, Lag; public double Heading; // the display of real goggles in the FPV view (HudGoggles.cs): name of the drone, kind of video as in Settings, its delay in ms, degrees from north to the right
    public Challenge Task; public bool Watching;        // the lesson or race being flown, or null; Watching: the teacher is flying, the player looks on
    public bool Replay;                                 // a filmed flight is being shown: numbers and warnings, but no advice
    public int Gear; public double Reach;                // free camera: which speed (index in FreeCam.Speeds) and how many m/s that is. Sticks above: show the cap indicator
  }
  public class ModeStats { public double Time, Top; public int Crashes, Gates; public double Shake; } // per way of steering, this session: seconds in the air, highest speed km/h, crashes, gates, how restless the cap was (reversals per second)
  public class SoundState {
    public double[] Rpm = new double[4], Prop = { 1, 1, 1, 1 }, Push = new double[4]; // as in ViewState
    public double Air, Dirty, Distance, Ground, Road; public bool Leaves, Off, Outside;     // speed against the air m/s; own wash 0..1; metres from the listener (0 in the FPV view); height; Road: how loud the traffic is, 0..1; in a tree; motors off; heard from outside
  }
}
