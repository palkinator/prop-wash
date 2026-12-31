// A lesson or a race that is being flown. Main steps it a thousand times a second after the drone; the picture, the display and the menu only read it.
namespace Wash {
  using System; using System.Collections.Generic;

  public enum Stage { Ready, Count, Fly, Done }         // Ready: waits for the pilot, the clock stands. Count: 3 2 1, the drone does not listen yet. Done: finished or failed, the result is shown
  public enum MarkKind { Ring, Box, Spot, Arrow }       // Ring: hoop of light, radius Size, to fly through along X. Box: a region to stay in, half size Size. Spot: landing place on the ground, radius Size. Arrow: points along X, length Size
  public class Mark { public MarkKind Kind; public Pose At; public double Size = 1, Fill; public bool Next = true; }  // only light, the drone does not feel it. Fill 0..1: how much is done (time in the box). Next: to be done now, otherwise later (drawn weakly)

  public abstract class Challenge {
    public Course Course; public Mode Mode; public string Id = "", Title = "", Goal = "", Hint = "";   // Goal: what to do now, one short line. Hint: how to move the cap, or empty
    public Stage Stage; public double Count, Time, Progress;                                         // Count: seconds left before the start; Time: seconds since it; Progress 0..1
    public bool Passed; public int Stars; public string Result = "";                                 // when Done: 0 to 3 stars; one line about how it went
    public int Target = -1, Then = -1;                                                               // gates to fly through next and after that, index in Course.Gates, -1 none
    public readonly List<Mark> Marks = new List<Mark>(); public readonly double[] Cue = new double[6]; // Cue: which motions of the cap are wanted now, -1..1, for the picture of the cap on the display; 0 none
    public readonly Queue<string> News = new Queue<string>();                                        // for the sound and Main: count, go, gate, lap, miss, step, done, fail
    public Where Where { get { return Course.Where; } } public bool Traffic;                         // Traffic: cars and the train of the city are on their way meanwhile
    public bool Air; public V3 Start; public double Yaw, Speed;                                      // where the drone begins: in the air at Start (height above the ground in Z) with this speed forward, or standing on the ground
    public abstract void Step(Drone d, Fc f, V3 before, double dt);                                  // before: where the drone was one step ago
    public virtual void Back(Drone d, out V3 at, out double yaw) { at = Start; yaw = Yaw; }          // where button 3 puts the drone after a crash: in the air, height above the ground in Z
    public virtual void Fallen(Drone d, Fc f) { }                                                    // the drone has just crashed
  }
  public abstract class Coach { public abstract void Act(double dt); }                               // an automatic pilot: moves Fc.Cap like a hand, a thousand times a second
}
