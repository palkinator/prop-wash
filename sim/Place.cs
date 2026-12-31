// A place to fly in: the meadow or the city. Everything solid has its position here; the picture is drawn from the same lists.
namespace Wash {
  using System; using System.Collections.Generic;

  public enum Where { Meadow, City }
  public abstract class Place : World {
    public Where Where; public string Name = "";
    public readonly List<Plant> Plants = new List<Plant>(), Outer = new List<Plant>(); public double WoodEnd;                    // trees; Outer: far away, only in the meadow
    public readonly List<Beam> Beams = new List<Beam>();                                                                       // solid pieces that the picture draws as they are; the course has its own
    public V3 Home, Watch; public double HomeYaw;                                                                              // Home: landing pad, on the ground. Watch: eyes of the pilot standing behind it
    public double Near = 230, Far = 420, Edge = 370, Muffle = 0.018;                                                            // radio: full up to Near metres from home, gone at Far; Edge: the free camera ends there; Muffle: loss per metre of wood in the way
    public Course Open; public Course Course { get; private set; } public List<Gate> Gates { get { return Course.Gates; } }     // Open: what is set up in free flight. Course: what stands there right now
    public static double Height(Where w, double x, double y) { return w == Where.City ? City.Height(x, y) : Meadow.Hill(x, y); }
    public static Place Make(Where w) { return w == Where.City ? (Place)new City() : new Meadow(); }
    public override double Ground(double x, double y) { return Height(Where, x, y); }
    protected V3 On(double x, double y, double up = 0) { return new V3(x, y, Ground(x, y) + up); }
    // takes the gates of the last course away and sets up another one; the picture notices it by itself (View.Sync)
    public void Load(Course c) { if (c == Course) return; if (Course != null) Take(Course.Solids); Course = c; Put(c.Solids); }
    public int Through(V3 a, V3 b) { return Course.Through(a, b); }
    public virtual bool Wet(V3 p) { return false; }                                                                            // is this point in water; the drone is lost there

    protected void Tree(int kind, double x, double y, double yaw, double size, bool outer = false) {
      V3 p = On(x, y, -0.05); (outer ? Outer : Plants).Add(new Plant { Kind = kind, P = p, Yaw = yaw, Size = size }); var at = new Pose(p, Quat.Axis(V3.UZ, yaw)); var t = Trees.All[kind];
      foreach (var l in t.Wood) if (l.Rb*size > 0.018) Solids.Add(Solid.Rod(at*(l.A*size), at*(l.B*size), (l.Ra + l.Rb)/2*size, Stuff.Wood)); foreach (var g in t.Clumps) Green.Add(new Leaves { P = at*(g.P*size), R = g.R*size*0.92, Thick = g.Thick });
    }
    protected void Put(V3 c, Quat q, V3 half, Stuff on, V3 ink) { var at = new Pose(c, q); Beams.Add(new Beam { At = at, Half = half, On = on, Ink = ink }); Solids.Add(Solid.Box(at, half, on)); }
    protected void Pole(V3 a, V3 b, double r, Stuff on, V3 ink) { Beams.Add(new Beam { At = new Pose((a + b)*0.5, Quat.LookZ(b - a, (b - a).Perp)), Half = new V3(r, r, (b - a).Len/2), On = on, Ink = ink, Round = true }); Solids.Add(Solid.Rod(a, b, r, on)); }

    // ---------- what drives around ----------
    bool traffic; public double Clock; public bool Traffic { get { return traffic; } set { if (value == traffic) return; traffic = value; if (!value) Park(); } }                                                                           // seconds; Traffic: cars and the train are on their way, otherwise there are none
    protected virtual void Drive(double dt) { }                                                                                // moves the own Movers
    protected virtual void Park() { }                                                                                          // takes the own Movers away, Traffic has just become false
    public void Move(double dt) { Clock += dt; if (Traffic) Drive(dt); }                                                        // Main calls it once per millisecond, before the drone
  }

  // Something that drives and can be hit or landed on. Its parts are solid in its own frame: x forward, y left, z = 0 on the ground.
  public class Mover {
    public string Kind = "car"; public int Look; public Pose At = Pose.Identity; public V3 V; public double Turn;               // Kind: car, van, truck, bus, train ... for the picture; Look: colour or variant; V: m/s; Turn: rad/s about Z
    public readonly List<Solid> Parts = new List<Solid>(); public double Reach = 4; public double Steer, Roll;                   // Reach: everything lies within this distance of At.P. Steer: angle of the front wheels; Roll: metres driven, for the wheels
    public Mover Box(double x, double y, double z, double hx, double hy, double hz, Stuff on = Stuff.Metal) { Parts.Add(Solid.Box(new Pose(x, y, z), new V3(hx, hy, hz), on)); Reach = Math.Max(Reach, new V3(Math.Abs(x) + hx, Math.Abs(y) + hy, Math.Abs(z) + hz).Len); return this; }
    public V3 Speed(V3 p) { V3 r = p - At.P; return V + new V3(-r.Y, r.X, 0)*Turn; }                                              // of the point p if it is fixed to it
  }
}
