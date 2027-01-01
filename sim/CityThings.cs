// Small things that stand in the city: traffic lights, benches, bus stops, café tables, bicycles, stalls, washing lines, units on the roofs. Every one is a Fitting with its solids; the picture (game/ViewStreet*.cs) draws the same list.
// Where they are: street furniture 5.3 to 7.5 m from the middle of a street and lower than 3 m; benches and tables on the square only at |y| > 11; canopies in the market hall at |y| 9.7 to 12.3 up to 2.7 m; washing lines in the narrow alley above 9.5 m; units and aerials up to 3.3 m high on flat roofs, at least 2 m from the edge.
// Nothing in City.Gaps (4.5 m to both sides, 14 m from the middle of the yard arches), on the line y = 0 (|y| < 6.5), over the canal or on a roadway: Fit refuses it.
namespace Wash {
  using System; using System.Collections.Generic;

  public class Fitting { public string Kind; public Pose At; public int Look; public double Size = 1; } // At: foot, X is the front. Size: length or height where the kind has several
  public partial class City {
    public readonly List<Fitting> Fittings = new List<Fitting>(); public int Bare; /* Solids.Count before the first of them: from there on ViewStreet draws */ readonly Random rf = new Random(77); // its own dice, so that houses and parked cars do not change with the furniture

    bool Allowed(V3 p, double r, bool street) {
      if (Math.Abs(p.Y) < 6.5 && p.Z < 6 || Math.Abs(p.Y - Canal) < 9.6 + r) return false; if (street && (Near1(SX, p.X) < 5.25 || Near1(SY, p.Y) < 5.25)) return false;
      foreach (var g in Gaps) { V3 q = g.At.Inv*(p + V3.UZ); if (Math.Abs(q.X) < (g.Name.EndsWith(" arch") ? 14 : 4.5) + r && /* the pose of an arch is in the middle of a passage 11 to 12 m deep */ Math.Abs(q.Y) < g.W/2 + 0.6 + r && Math.Abs(q.Z) < g.H/2 + 1.6) return false; }
      foreach (var k in Keep) if (p.X > k.X0 - r && p.X < k.X1 + r && p.Y > k.Y0 - r && p.Y < k.Y1 + r) return false;
      if (street) { foreach (var l in Lamps) if (new V3(l.P.X - p.X, l.P.Y - p.Y, 0).Len < r + 0.5) return false; foreach (var b in Blocks) if (b.Lo.Z < 3 && p.X > b.Lo.X - 0.15 && p.X < b.Hi.X + 0.15 && p.Y > b.Lo.Y - 0.15 && p.Y < b.Hi.Y + 0.15) return false; }
      foreach (var f in Fittings) if (Math.Abs(f.At.P.Z - p.Z) < 3 && new V3(f.At.P.X - p.X, f.At.P.Y - p.Y, 0).Len < r + Room(f.Kind)) return false; return true;
    }
    static double Room(string k) { switch (k) { case "shelter": return 2.1; case "cafe": return 1.3; case "kiosk": return 1.6; case "stall": return 2; case "unit": return 1.9; case "bench": return 0.95; case "bike": return 0.32; case "planter": return 0.6; default: return 0.3; } }
    bool Fit(string kind, V3 p, double deg, int look = 0, double size = 1, bool street = true) {
      if (!Allowed(p, Room(kind), street)) return false; var at = new Pose(p, Quat.Axis(V3.UZ, deg*Math.PI/180)); Fittings.Add(new Fitting { Kind = kind, At = at, Look = look, Size = size });
      Action<double, double, double, double, double, double, Stuff> box = (x, y, z, hx, hy, hz, on) => Solids.Add(Solid.Box(at*new Pose(x, y, z), new V3(hx, hy, hz), on)); Action<double, double, double, double, double, double, double, Stuff> rod = (x, y, z, u, v, w, r, on) => Solids.Add(Solid.Rod(at*new V3(x, y, z), at*new V3(u, v, w), r, on));
      switch (kind) {
        case "light": rod(0, 0, 0, 0, 0, 2.80, 0.055, Stuff.Metal); box(0.09, 0, 2.42, 0.13, 0.15, 0.44, Stuff.Metal); break;                                          // traffic light, X towards those who wait
        case "sign": rod(0, 0, 0, 0, 0, 2.55, 0.03, Stuff.Metal); box(0.045, 0, 2.25, 0.015, 0.30, 0.30, Stuff.Metal); break;
        case "stop": rod(0, 0, 0, 0, 0, 2.70, 0.035, Stuff.Metal); box(0, 0.25, 2.45, 0.02, 0.22, 0.24, Stuff.Metal); box(0.05, 0, 1.35, 0.02, 0.18, 0.26, Stuff.Metal); break; // bus stop: flag and timetable
        case "shelter": box(-0.60, 0, 1.25, 0.03, 1.80, 1.05, Stuff.Metal); foreach (int k in new[] { -1, 1 }) { box(-0.18, k*1.80, 1.25, 0.42, 0.03, 1.05, Stuff.Metal); rod(0.26, k*1.80, 0, 0.26, k*1.80, 2.4, 0.04, Stuff.Metal); rod(-0.60, k*1.80, 0, -0.60, k*1.80, 2.4, 0.04, Stuff.Metal); } box(0, 0, 2.45, 0.78, 1.95, 0.06, Stuff.Metal); box(-0.36, 0, 0.45, 0.17, 1.35, 0.04, Stuff.Wood); break;
        case "bench": box(0.02, 0, 0.23, 0.24, 0.90, 0.22, Stuff.Wood); box(-0.24, 0, 0.62, 0.05, 0.90, 0.22, Stuff.Wood); break;
        case "bin": rod(0, 0, 0.2, 0, 0, 0.72, 0.20, Stuff.Metal); break;
        case "bollard": rod(0, 0, 0, 0, 0, 0.84, 0.06, Stuff.Metal); break;
        case "post": box(0, 0, 0.62, 0.19, 0.25, 0.62, Stuff.Metal); break;                                                                                            // letter box
        case "cabinet": box(0, 0, 0.55, 0.19, 0.50, 0.55, Stuff.Metal); break;
        case "bike": box(0, 0, 0.35, 0.84, 0.03, 0.33, Stuff.Metal); box(-0.05, 0, 0.80, 0.50, 0.03, 0.14, Stuff.Metal); box(0.46, 0, 1.00, 0.08, 0.27, 0.05, Stuff.Metal); break;
        case "planter": box(0, 0, 0.26, 0.42, 0.42, 0.26, Stuff.Stone); box(0, 0, 0.66, 0.34, 0.34, 0.16, Stuff.Grass); break;
        case "cafe": rod(0, 0, 0, 0, 0, 2.55, 0.03, Stuff.Metal); box(0, 0, 0.72, 0.38, 0.38, 0.02, Stuff.Wood); box(0, 0, 2.30, 0.98, 0.98, 0.14, Stuff.Fabric); foreach (int k in new[] { -1, 1 }) { box(k*0.74, 0, 0.23, 0.20, 0.20, 0.23, Stuff.Wood); box(k*0.92, 0, 0.66, 0.03, 0.20, 0.20, Stuff.Wood); } break;
        case "kiosk": box(0, 0, 1.25, 1.10, 1.30, 1.25, Stuff.Wood); box(0.1, 0, 2.60, 1.45, 1.55, 0.10, Stuff.Metal); break;
        case "stall": box(0, 0, 0.16, 1.85, 1.08, 0.16, Stuff.Wood); foreach (int k in new[] { -1, 1 }) foreach (int m in new[] { -1, 1 }) rod(k*1.88, m*1.08, 0, k*1.88, m*1.08, 1.5, 0.025, Stuff.Metal); box(0, 0, 1.52, 1.98, 1.24, 0.08, Stuff.Fabric); break; // on top of the box that City.Landmarks puts there
        case "washing": rod(0, -2.5, 0, 0, 2.5, 0, 0.008, Stuff.Fabric); for (int i = 0; i < 4; i++) { double h = Hang(look, i); if (h > 0) box(0, -1.65 + i*1.1, -h/2 - 0.03, 0.012, 0.40, h/2, Stuff.Fabric); } break;
        case "unit": box(0, 0, 0.75*size, 1.50*size, 0.95*size, 0.75*size, Stuff.Metal); break;
        case "aerial": rod(0, 0, 0, 0, 0, size, 0.025, Stuff.Metal); foreach (double k in new[] { 0.72, 0.92 }) rod(0, -0.6, k*size, 0, 0.6, k*size, 0.02, Stuff.Metal); break;
        case "statue": box(0, 0, 0.12, 0.62, 0.62, 0.12, Stuff.Stone); rod(0, 0, 0.3, 0, 0, 1.75, 0.24, Stuff.Stone); break;                                          // on the column
        default: throw new ArgumentException(kind); }
      return true;
    }
    public static double Hang(int look, int i) { int k = (look >> (i*2)) & 3; return k == 0 ? 0 : k == 1 ? 0.55 : k == 2 ? 0.72 : 0.95; } // what hangs on a washing line: nothing, shirts, towels, sheets; how far it reaches down
    // the same thing a few metres further along the kerb if the first place is taken
    void Along(string kind, double x, double y, double deg, bool alongX, int look = 0, double size = 1) { for (int i = 0; i < 9; i++) { double o = (i + 1)/2*1.5*(i%2 == 0 ? 1 : -1); if (Fit(kind, On(x + (alongX ? o : 0), y + (alongX ? 0 : o)), deg, look, size)) return; } }
    static V3 Way(double deg) { return new V3(Math.Cos(deg*Math.PI/180), Math.Sin(deg*Math.PI/180), 0); }

    public const double StopLine = 10.5; public static readonly double[] CY = { -198, -40, 40, 198 }; // front of those who wait, from the middle of the crossing; y of the streets with traffic (the piers of the railway stand in the one at 120)
    partial void Furnish() {
      Bare = Solids.Count;
      // traffic lights: number = crossing*4 + direction of travel (0 east, 1 north, 2 west, 3 south), the same as in Traffic.cs
      for (int i = 0; i < 6; i++) for (int j = 0; j < 4; j++) if (i > 0 && i < 5 || j > 0 && j < 3) for (int d = 0; d < 4; d++) { V3 f = Way(d*90), side = f.Cross(V3.UZ), p = new V3(SX[i], CY[j], 0) - f*(StopLine - 0.7) + side*5.6; Fit("light", On(p.X, p.Y), d*90 + 180, (i*4 + j)*4 + d); }
      // bus stops, on the side where nobody parks
      foreach (var q in new[] { (-50.0, 17.0), (110, -64), (110, 78), (30, -74), (-120, 74) }) { Along("shelter", q.Item1 + 6.4, q.Item2, 180, false, rf.Next(9)); Along("stop", q.Item1 + 5.6, q.Item2 + 3.2, 180, false, 1); } foreach (var q in new[] { (-70.0, -40.0), (-8, 40), (74, 40), (70, -40) }) { Along("shelter", q.Item1, q.Item2 - 6.4, 90, true, rf.Next(9)); Along("stop", q.Item1 + 3.2, q.Item2 - 5.6, 90, true, 1); }
      // the square: benches under the trees and by the fountain, a café, a kiosk, bollards towards the streets
      for (int i = 0; i < 5; i++) { double x = -30.75 + i*10.5; if (i < 3) Fit("bench", On(x, -24.5), 90); if (i != 4) Fit("bench", On(x, 25.8), -90); } Fit("bench", On(-24, 11.6), 90); Fit("bench", On(-24, 24.4), -90); Fit("bench", On(-17.4, 18), 0); Fit("bin", On(-21.6, 11.6), 0); Fit("bin", On(-8.2, 25.8), 0); Fit("bin", On(-18.4, -24.5), 0);
      for (int i = 0; i < 4; i++) Fit("cafe", On(-6 + i*3.7, -19.6 - (i%2)*0.5), rf.Next(180), i%3); for (int i = 0; i < 3; i++) Fit("cafe", On(-4.2 + i*3.7, -22.9 + (i%2)*0.4), rf.Next(180), (i + 1)%3); Fit("kiosk", On(14, 22), -120, 0); foreach (double x in new[] { -9.0, 9.2 }) Fit("planter", On(x, -21), 0, rf.Next(9)); foreach (double y in new[] { -11.5, 11.5 }) { Fit("planter", On(19, y), 0, rf.Next(9)); Fit("planter", On(-38, y), 0, rf.Next(9)); }
      for (int i = -12; i <= 12; i++) foreach (double x in new[] { -44.5, 24.5 }) Fit("bollard", On(x, i*2.5), 0); for (int i = -10; i <= 10; i++) foreach (double y in new[] { -34.5, 34.5 }) if (y < 0 || i < -1 || i > 3) Fit("bollard", On(-10 + i*2.8, y), 0); Fit("statue", new V3(-25, -16, 9), -60, 0, 1, false);
      // the park and the promenades
      foreach (double a in new[] { 75.0, 150, 255, 330 }) { V3 p = new V3(-10, 80, 0) + Way(a)*6.6; Fit("bench", On(p.X, p.Y), a + 180); } { V3 p = new V3(-10, 80, 0) + Way(94)*6.6; Fit("bin", On(p.X, p.Y), 0); }
      for (double x = -176; x < 180; x += 19) foreach (int k in new[] { -1, 1 }) if (Near1(SX, x) > 13 && Math.Abs(x + 10) > 4) { bool with = rf.Next(3) > 0; if (with) Fit("bench", On(x, Canal + k*14.6), k > 0 ? -90 : 90); if (with && rf.Next(2) == 0) Fit("bin", On(x + 1.5, Canal + k*14.6), 0); }
      // along the kerbs: signs, bins, letter boxes, cabinets by the walls, bicycles
      foreach (double x in SX) if (Math.Abs(x) < 190) for (int j = 0; j < 4; j++) { double y = (SY[j] + SY[j+1])/2; if (Math.Abs(y - Canal) < 25) y -= 30; Along("sign", x - 5.6, SY[j+1] - 16, 90, false, rf.Next(4)); if (rf.Next(3) > 0) Along("bin", x + 5.7, y + 9, 180, false); if (rf.Next(3) == 0) Along("post", x + 7.3, y - 9, 180, false); if (rf.Next(2) == 0) Along("cabinet", x - 7.5, y + 14, 0, false); if (rf.Next(2) == 0) for (int b = 0; b < 4; b++) Fit("bike", On(x + 6.9, y + 20 + b*0.75), 175 + rf.Next(10), rf.Next(99)); }
      foreach (double y in new[] { -40.0, 40 }) for (int i = 0; i < 5; i++) { double x = (SX[i] + SX[i+1])/2; Along("sign", SX[i] + 16, y - 5.6, 180, true, rf.Next(4)); if (rf.Next(3) > 0) Along("bin", x - 12, y + 5.7, -90, true); if (rf.Next(3) == 0) Along("post", x + 11, y + 7.3, -90, true); if (rf.Next(2) == 0) Along("cabinet", x - 20, y - 7.5, 90, true); }
      for (int i = 0; i < 9; i++) if (rf.Next(5) > 0) Fit("bike", On(56 + i*0.75, -16.3), 88 + rf.Next(6), rf.Next(99)); for (int i = 0; i < 7; i++) if (rf.Next(5) > 0) Fit("bike", On(76 + i*0.75, 16.3), 268 + rf.Next(6), rf.Next(99)); for (int i = 0; i < 6; i++) Fit("bike", On(-62 + i*0.75, 130.7), 88 + rf.Next(6), rf.Next(99));
      // goods and canopies on the stalls of the market hall, washing over the alley
      for (int i = 0; i < 6; i++) foreach (int k in new[] { -1, 1 }) Fit("stall", new V3(42 + 7 + i*8, k*11, 1.1), k > 0 ? 180 : 0, i*2 + (k + 1)/2, 1, false); foreach (var q in new[] { (-35.0, 11.2), (-28.5, 12.4), (-14.5, 11.6), (-6, 10.8), (0.5, 12.6), (11, 11.0), (16, 12.2) }) Fit("washing", new V3(q.Item1, -72, q.Item2), 0, 1 + rf.Next(255), 1, false);
      // flat roofs: ventilation and aerials
      foreach (var b in plots) { V3 s = b.Hi - b.Lo, m = b.Mid; if (b.Top != Top.Flat || Math.Min(s.X, s.Y) < 10 || Math.Max(Math.Abs(m.X), Math.Abs(m.Y)) > 192 || b.Hi.Z > 70) continue; int n = Math.Min(4, 1 + (int)(s.X*s.Y/330)); for (int i = 0; i < n; i++) { double k = 0.75 + 0.35*rf.NextDouble(), ex = 2.2 + 1.5*k, x = b.Lo.X + ex + rf.NextDouble()*(s.X - 2*ex), y = b.Lo.Y + ex + rf.NextDouble()*(s.Y - 2*ex); int turn = 90*rf.Next(4), look = rf.Next(9); if (!b.Razed) Fit("unit", new V3(x, y, b.Hi.Z), turn, look, k, false); }
        if (b.Kind == House.Flats || rf.Next(3) == 0) for (int i = 0; i < 2; i++) { V3 p = new V3(b.Lo.X + 2.5 + rf.NextDouble()*(s.X - 5), b.Lo.Y + 2.5 + rf.NextDouble()*(s.Y - 5), b.Hi.Z); int turn = 20 + rf.Next(40); double tall = 2.4 + 0.8*rf.NextDouble(); if (!b.Razed) Fit("aerial", p, turn, 0, tall, false); } }
    }
  }
}
