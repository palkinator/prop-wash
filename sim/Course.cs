// A course: gates to fly through in a set order, with everything solid that belongs to them. Only one course stands on the meadow at a time (Meadow.Load).
namespace Wash {
  using System; using System.Collections.Generic;

  public enum Look { Frame, Ring, Flag, Open } // Frame: square gate of fabric. Ring: round hoop. Flag: the opening beside a flag pole. Open: nothing stands there, for example a gap in the tower
  public class Gate { // At: middle of the opening, X is the way through, Z up. Round: W is the diameter
    public Pose At; public double W = 2.2, H = 2.0; public bool Round; public Look Look; public string Name = ""; public int Colour;
    // did something fly through during this step? 1 from the front, -1 from behind, 0 no
    public int Pass(V3 a, V3 b) { V3 p = At.Inv*a, q = At.Inv*b; if (p.X < 0 == q.X < 0) return 0; V3 m = V3.Lerp(p, q, p.X/(p.X - q.X)); return (Round ? m.Y*m.Y + m.Z*m.Z < W*W/4 : Math.Abs(m.Y) < W/2 && Math.Abs(m.Z) < H/2) ? p.X < 0 ? 1 : -1 : 0; }
  }
  public struct Beam { public Pose At; public V3 Half; public Stuff On; public V3 Ink; public bool Round; } // Round: along Z, radius Half.X

  public partial class Course {
    public string Id = "", Name = "", Text = ""; public int Laps = 3; public V3 Start; public double Yaw;                       // Start: where the drone stands on the ground, z is ignored
    public readonly List<Gate> Gates = new List<Gate>(); public readonly List<int> Order = new List<int>();                    // Order: gates in the order of one lap; a gate may come more than once
    public readonly List<Beam> Beams = new List<Beam>(); public readonly List<Solid> Solids = new List<Solid>();               // Beams: what the picture shows; Solids: what the drone hits. Put, Pole and the gates fill in both
    public Where Where; public double H(double x, double y) { return Place.Height(Where, x, y); } V3 On(double x, double y, double up = 0) { return new V3(x, y, H(x, y) + up); } // Where: set it before the first gate
    public int Through(V3 a, V3 b) { for (int i = 0; i < Gates.Count; i++) if (Gates[i].Pass(a, b) != 0) return i; return -1; }

    public void Put(V3 c, Quat q, V3 half, Stuff on, V3 ink) { var at = new Pose(c, q); Beams.Add(new Beam { At = at, Half = half, On = on, Ink = ink }); Solids.Add(Solid.Box(at, half, on)); }
    public void Pole(V3 a, V3 b, double r, Stuff on, V3 ink) { Beams.Add(new Beam { At = new Pose((a + b)*0.5, Quat.LookZ(b - a, (b - a).Perp)), Half = new V3(r, r, (b - a).Len/2), On = on, Ink = ink, Round = true }); Solids.Add(Solid.Rod(a, b, r, on)); }

    // a square gate of fabric on two poles; mid: height of the middle of the opening above the ground
    public Gate Frame(double x, double y, double deg, double mid, string name) {
      var g = new Gate { At = new Pose(On(x, y, mid + 0.05), Quat.Axis(V3.UZ, deg*Math.PI/180)), Name = name, Colour = Gates.Count%2 }; Gates.Add(g); double w = g.W/2, h = g.H/2, b = 0.14; V3 c = g.At.P, s = g.At.Y; Quat q = g.At.R; V3 ink = g.Colour == 0 ? new V3(0.86, 0.33, 0.06) : new V3(0.10, 0.34, 0.60), grey = new V3(0.62, 0.64, 0.66);
      Put(c + V3.UZ*(h + b), q, new V3(0.05, w + 2*b, b), Stuff.Fabric, ink); Put(c - V3.UZ*(h + b), q, new V3(0.05, w + 2*b, b), Stuff.Fabric, ink); for (int k = -1; k <= 1; k += 2) { Put(c + s*(k*(w + b)), q, new V3(0.05, b, h), Stuff.Fabric, ink); V3 leg = c + s*(k*(w + b)); double z = H(leg.X, leg.Y); if (c.Z - h - 2*b - z > 0.05) Pole(new V3(leg.X, leg.Y, z - 0.2), new V3(leg.X, leg.Y, c.Z - h - 2*b), 0.025, Stuff.Metal, grey); } return g;
    }
    // what stands on the meadow in free flight: six gates, a round of about 230 m, flown anticlockwise
    public static Course Six() {
      var c = new Course { Id = "meadow", Name = "Meadow round", Text = "Six gates around the meadow.", Laps = 3 }; c.Frame(22, 0, 0, 1.4, "1"); c.Frame(48, 10, 40, 1.4, "2"); c.Frame(56, 42, 105, 2.6, "3"); c.Frame(30, 62, 170, 1.4, "4"); c.Frame(-2, 52, 205, 1.4, "5"); c.Frame(-16, 20, 285, 2.4, "6"); for (int i = 0; i < 6; i++) c.Order.Add(i); return c;
    }
  }
}
