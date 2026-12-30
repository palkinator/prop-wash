// The meadow: ground, trees, gates, shed, tower, bales. Everything has its place here; the picture is drawn from the same lists.
namespace Wash {
  using System; using System.Collections.Generic;

  public struct Plant { public int Kind; public V3 P; public double Yaw, Size; }

  public class Meadow : World {
    public const double Size = 420, Link = 380;         // radius where the ground is modelled finely; where the radio starts to fail
    public readonly List<Plant> Plants = new List<Plant>(), Outer = new List<Plant>(); public readonly double WoodEnd; // Outer: the wood further out, up to WoodEnd; beyond that nobody gets, there it is only a picture
    public readonly V3 Table, Chair, Bag; public const double TableYaw = 0.18, ChairYaw = -0.12, BagYaw = 0.9;
    public Course Course { get; private set; } public List<Gate> Gates { get { return Course.Gates; } } // what is set up on the meadow right now, see Load
    public readonly List<Beam> Beams = new List<Beam>(); // shed and tower; the course has its own
    public readonly List<Pose> Bales = new List<Pose>(), Flags = new List<Pose>();
    public static readonly V3 Pad = V3.Zero, Shed = new V3(-34, 46, 0), Tower = new V3(78, -58, 0); public V3 Watch; // Watch: eyes of the pilot standing behind the pad
    public const double BaleR = 0.75, BaleW = 0.6;
    static readonly double[] wave = { 0.021, 0.013, 1.5, 0.4, -0.017, 0.026, 1.0, 2.1, 0.043, -0.031, 0.42, 4.0, 0.071, 0.058, 0.16, 1.1, -0.13, 0.11, 0.05, 5.2 }; // slope x, slope y, height, phase

    public static double Hill(double x, double y) {
      double h = 0, r = Math.Sqrt(x*x + y*y); for (int i = 0; i < wave.Length; i += 4) h += wave[i+2]*(Math.Sin(wave[i]*x + wave[i+1]*y + wave[i+3]) - Math.Sin(wave[i+3])*Math.Exp(-r*r/900));
      double flat = Drone.Smooth(6, 40, r); h = h*flat; double far = Math.Max(0, r - 230); return h + far*far*0.00042/(1 + far*0.0016)*(1 + 0.35*Math.Sin(Math.Atan2(y, x)*3 + 1) + 0.2*Math.Sin(Math.Atan2(y, x)*7)); // hills around the meadow
    }
    public override double Ground(double x, double y) { return Hill(x, y); }
    V3 On(double x, double y, double up = 0) { return new V3(x, y, Hill(x, y) + up); }

    public Meadow() {
      Watch = On(-5, 1.5, 1.7);
      foreach (var f in new[] { new V3(66, 24, 0), new V3(8, 72, 0), new V3(-24, -6, 0) }) { V3 p = On(f.X, f.Y); Flags.Add(new Pose(p, Quat.Axis(V3.UZ, 0.4))); Solids.Add(Solid.Rod(p, p + V3.UZ*3.6, 0.022, Stuff.Metal)); }
      BuildShed(); BuildTower();
      var r = new Random(12); double[,] b = { { 12, -22 }, { 17, -34 }, { 31, -28 }, { 40, -44 }, { -12, -36 }, { 58, -22 }, { -30, -24 }, { 88, 6 }, { 84, 34 } };
      for (int i = 0; i < b.GetLength(0); i++) Bale(On(b[i, 0], b[i, 1], BaleR - 0.04), r.NextDouble()*3.1); Bale(On(24.0, -30, BaleR - 0.04), 0.3); Bale(On(25.6, -30.4, BaleR - 0.04), 0.3); Bale(On(24.8, -30.2, BaleR*2.72), 0.3);
      // single trees out in the open, then the wood around
      double[,] lone = { { 40, 24, 2, 1.0 }, { 4, 34, 0, 0.9 }, { -58, -14, 2, 1.1 }, { 24, -70, 0, 1.05 }, { 104, -14, 1, 1.1 }, { 70, 84, 0, 1.0 }, { -48, 84, 1, 1.0 }, { 98, -46, 4, 0.9 }, { -14, -76, 3, 1.1 } };
      for (int i = 0; i < lone.GetLength(0); i++) Tree((int)lone[i, 2], lone[i, 0], lone[i, 1], r.NextDouble()*6, lone[i, 3]);
      int tries = 0; var put = new List<V3>(); while (put.Count < 620 && tries++ < 20000) {
        double a = r.NextDouble()*2*Math.PI, rim = 118 + 20*Math.Sin(a*2 + 0.7) + 12*Math.Sin(a*5 + 2), d = rim + Math.Pow(r.NextDouble(), 1.5)*150, x = d*Math.Cos(a), y = d*Math.Sin(a); bool free = (new V3(x - Tower.X, y - Tower.Y, 0)).Len > 13 && (new V3(x - Shed.X, y - Shed.Y, 0)).Len > 14; double gap = d < rim + 25 ? 5.2 : 6.4; foreach (V3 q in put) if ((q.X - x)*(q.X - x) + (q.Y - y)*(q.Y - y) < gap*gap) { free = false; break; }
        if (!free) continue; put.Add(new V3(x, y, 0)); bool edge = d < rim + 9, spruce = Math.Sin(x*0.021 + 1)*Math.Sin(y*0.027) > 0.15; int kind = edge && r.NextDouble() < 0.42 ? 6 + r.Next(2) : spruce && r.NextDouble() < 0.8 ? 4 + r.Next(2) : r.Next(4); Tree(kind, x, y, r.NextDouble()*6.28, 0.75 + 0.45*r.NextDouble()); }
      double ring = 262; for (; ring < 430; ring += 7.57) { int n = (int)(2*Math.PI*ring/8.6); for (int i = 0; i < n; i++) { double a = (i + 0.9*(r.NextDouble() - 0.5))*2*Math.PI/n, d = ring + 7.3*(r.NextDouble() - 0.5), rim = 269 + 20*Math.Sin(a*2 + 0.7) + 12*Math.Sin(a*5 + 2), x = d*Math.Cos(a), y = d*Math.Sin(a); if (d < rim) continue;
          bool spruce = Math.Sin(x*0.021 + 1)*Math.Sin(y*0.027) > 0.15; Tree(spruce && r.NextDouble() < 0.8 ? 4 + r.Next(2) : r.Next(4), x, y, r.NextDouble()*6.28, 0.80 + 0.42*r.NextDouble(), true); } } WoodEnd = ring;
      Table = On(-5.35, 2.75); Chair = On(-6.05, 1.35); Bag = On(-5.75, 3.35); Camp(); Index(); Load(Course.Six());
    }
    // takes the gates of the last course away and sets up another one; the picture notices it by itself (View.Sync)
    public void Load(Course c) { if (c == Course) return; if (Course != null) Take(Course.Solids); Course = c; Put(c.Solids); }
    // what the pilot has brought along; the picture has the same measures (ViewThings.Camp)
    void Camp() {
      var t = new Pose(Table, Quat.Axis(V3.UZ, TableYaw)); Action<Pose, V3, V3, double, Stuff> rod = (at, a, b, w, on) => Solids.Add(Solid.Rod(at*a, at*b, w, on)); Solids.Add(Solid.Box(t*new Pose(0, 0, 0.694), new V3(0.27, 0.42, 0.018), Stuff.Wood));
      foreach (int k in new[] { -1, 1 }) { rod(t, new V3(-0.23, k*0.36, 0), new V3(0.22, k*0.36, 0.68), 0.010, Stuff.Metal); rod(t, new V3(0.23, k*0.345, 0), new V3(-0.22, k*0.345, 0.68), 0.010, Stuff.Metal); }
      Solids.Add(Solid.Box(t*new Pose(new V3(-0.02, 0.16, 0.740), Quat.Axis(V3.UZ, 0.5)), new V3(0.10, 0.075, 0.028), Stuff.Rubber)); rod(t, new V3(-0.17, -0.30, 0.74), new V3(-0.17, -0.30, 0.88), 0.03, Stuff.Rubber);
      for (int i = 0; i < 3; i++) Solids.Add(Solid.Box(t*new Pose(new V3(0.10 - 0.035*i, -0.22 + 0.055*i, 0.7335), Quat.Axis(V3.UZ, 0.15*i - 0.1)), new V3(0.038, 0.0185, 0.021), Stuff.Rubber));
      var c = new Pose(Chair, Quat.Axis(V3.UZ, ChairYaw)); foreach (int k in new[] { -1, 1 }) { double y = k*0.27; rod(c, new V3(0.24, y, 0.01), new V3(-0.20, y*0.96, 0.46), 0.009, Stuff.Metal); rod(c, new V3(-0.24, y, 0.01), new V3(0.22, y*0.96, 0.44), 0.009, Stuff.Metal); rod(c, new V3(-0.18, y*0.97, 0.40), new V3(-0.36, y*0.93, 0.93), 0.009, Stuff.Metal); rod(c, new V3(0.22, y, 0.02), new V3(0.22, y, 0.62), 0.009, Stuff.Metal); Solids.Add(Solid.Box(c*new Pose(-0.03, y, 0.625), new V3(0.27, 0.03, 0.006), Stuff.Fabric)); }
      Solids.Add(Solid.Box(c*new Pose(0.01, 0, 0.41), new V3(0.22, 0.26, 0.012), Stuff.Fabric)); Solids.Add(Solid.Box(c*new Pose(new V3(-0.29, 0, 0.68), Quat.Axis(V3.UY, -0.32)), new V3(0.012, 0.25, 0.24), Stuff.Fabric));
      Solids.Add(Solid.Box(new Pose(Bag, Quat.Axis(V3.UZ, BagYaw))*new Pose(new V3(0.0, 0, 0.24), Quat.Axis(V3.UY, -0.10)), new V3(0.12, 0.145, 0.23), Stuff.Fabric));
    }
    void Tree(int kind, double x, double y, double yaw, double size, bool outer = false) {
      V3 p = On(x, y, -0.05); (outer ? Outer : Plants).Add(new Plant { Kind = kind, P = p, Yaw = yaw, Size = size }); var at = new Pose(p, Quat.Axis(V3.UZ, yaw)); var t = Trees.All[kind];
      foreach (var l in t.Wood) if (l.Rb*size > 0.018) Solids.Add(Solid.Rod(at*(l.A*size), at*(l.B*size), (l.Ra + l.Rb)/2*size, Stuff.Wood)); foreach (var g in t.Clumps) Green.Add(new Leaves { P = at*(g.P*size), R = g.R*size*0.92, Thick = g.Thick });
    }
    void Bale(V3 p, double yaw) { var at = new Pose(p, Quat.Axis(V3.UZ, yaw)); Bales.Add(at); V3 w = at.Y*(BaleW - 0.12); for (int i = 0; i < 6; i++) { double a = i*Math.PI/3; V3 o = at.X*(Math.Cos(a)*(BaleR - 0.3)) + V3.UZ*(Math.Sin(a)*(BaleR - 0.3)); Solids.Add(Solid.Rod(p + o - w*0.72, p + o + w*0.72, 0.3, Stuff.Straw)); } Solids.Add(Solid.Rod(p - w*0.5, p + w*0.5, 0.42, Stuff.Straw)); }
    void Put(V3 c, Quat q, V3 half, Stuff on, V3 ink) { var at = new Pose(c, q); Beams.Add(new Beam { At = at, Half = half, On = on, Ink = ink }); Solids.Add(Solid.Box(at, half, on)); }
    void Pole(V3 a, V3 b, double r, Stuff on, V3 ink) { Beams.Add(new Beam { At = new Pose((a + b)*0.5, Quat.LookZ(b - a, (b - a).Perp)), Half = new V3(r, r, (b - a).Len/2), On = on, Ink = ink, Round = true }); Solids.Add(Solid.Rod(a, b, r, on)); }

    void BuildShed() { // hay shed, open at both ends: 12 m long, 7 m wide, the ridge at 5.2 m
      V3 c = On(Shed.X, Shed.Y); var at = new Pose(c, Quat.Axis(V3.UZ, 0.5)); V3 wood = new V3(0.33, 0.25, 0.17), old = new V3(0.42, 0.36, 0.29), tin = new V3(0.36, 0.22, 0.17); const double L = 6, W = 3.5, eave = 3.3, ridge = 5.0;
      for (int i = -1; i <= 1; i++) { for (int k = -1; k <= 1; k += 2) { V3 f = at*new V3(i*L*0.97, k*W, 0); double g = Hill(f.X, f.Y) - c.Z; Put(at*new V3(i*L*0.97, k*W, (eave + g - 0.3)/2), at.R, new V3(0.11, 0.11, (eave - g + 0.3)/2), Stuff.Wood, wood); } Put(at*new V3(i*L*0.97, 0, eave), at.R, new V3(0.09, W, 0.11), Stuff.Wood, wood); Put(at*new V3(i*L*0.97, 0, (eave + ridge)/2), at.R, new V3(0.08, 0.08, (ridge - eave)/2), Stuff.Wood, wood); }
      double slope = Math.Atan2(ridge - eave, W), half = Math.Sqrt(W*W + (ridge - eave)*(ridge - eave))/2 + 0.32; for (int k = -1; k <= 1; k += 2) Put(at*new V3(0, k*(W/2 + 0.12), (eave + ridge)/2 + 0.12), at.R*Quat.Axis(V3.UX, -k*slope), new V3(L + 0.6, half, 0.055), Stuff.Metal, tin);
      for (int j = 0; j < 7; j++) Put(at*new V3(0, W + 0.05, 0.35 + j*0.42), at.R, new V3(L, 0.03, 0.185), Stuff.Wood, old*(0.9 + 0.05*(j%3))); // one side boarded
      for (int i = 0; i < 4; i++) for (int j = 0; j < (i < 2 ? 3 : 1); j++) Put(at*new V3(-L + 1.3 + i*1.25, W - 0.75, 0.42 + j*0.80), at.R*Quat.Axis(V3.UZ, 0.03*(i - j)), new V3(0.6, 0.55, 0.39), Stuff.Straw, new V3(0.62, 0.52, 0.27));
    }
    void BuildTower() { // lookout tower to dive along and fly through: 3.4 m wide, floor at 19 m
      V3 c = On(Tower.X, Tower.Y); var at = new Pose(c, Quat.Axis(V3.UZ, 0.35)); V3 wood = new V3(0.36, 0.27, 0.18), dark = new V3(0.27, 0.21, 0.15); const double foot = 2.6, top = 1.7, H = 19; Func<int, double, V3> leg = (k, z) => { double w = foot + (top - foot)*z/H; return at*new V3((k == 0 || k == 3 ? -1 : 1)*w, (k < 2 ? -1 : 1)*w, z); };
      for (int k = 0; k < 4; k++) { V3 g = leg(k, 0); Pole(new V3(g.X, g.Y, Hill(g.X, g.Y) - 0.3), leg(k, 0.5), 0.14, Stuff.Wood, wood); Pole(leg(k, 0.5), leg(k, H + 3.0), 0.13, Stuff.Wood, wood); }
      double[] ring = { 4.6, 9.4, 14.2, 18.7 }; for (int i = 0; i < ring.Length; i++) for (int k = 0; k < 4; k++) { Pole(leg(k, ring[i]), leg((k + 1)%4, ring[i]), 0.085, Stuff.Wood, wood); if (i < 3 && k%2 == i%2) Pole(leg(k, ring[i] + 0.1), leg((k + 1)%4, ring[i+1] - 0.1), 0.06, Stuff.Wood, dark); }
      Put(at*new V3(0, 0, H), at.R, new V3(2.2, 2.2, 0.07), Stuff.Wood, new V3(0.40, 0.32, 0.23)); for (int k = 0; k < 4; k++) foreach (double z in new[] { 0.55, 1.05 }) { double s = k%2 == 0 ? 0 : Math.PI/2; Put(at*(Quat.Axis(V3.UZ, k*Math.PI/2)*new V3(0, -2.1, H + z)), at.R*Quat.Axis(V3.UZ, s), new V3(2.15, 0.03, 0.06), Stuff.Wood, wood); }
      double sl = 0.52; for (int k = 0; k < 2; k++) Put(at*new V3(0, (k == 0 ? -1 : 1)*1.28, H + 3.55), at.R*Quat.Axis(V3.UX, (k == 0 ? 1 : -1)*sl), new V3(2.6, 1.52, 0.05), Stuff.Wood, new V3(0.30, 0.18, 0.13));
    }
    public int Through(V3 a, V3 b) { return Course.Through(a, b); }
  }
}
