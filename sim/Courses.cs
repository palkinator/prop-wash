// The courses. All stand on the same meadow, between its trees, bales, the hay shed and the lookout tower, and only one at a time (Meadow.Load).
// Everything solid goes through Put and Pole, so the picture and the collisions agree. tests/race checks that nothing stands in anything else and that every course can be flown.
namespace Wash {
  using System; using System.Collections.Generic;

  public partial class Course {
    public readonly Dictionary<int, V3[]> Via = new Dictionary<int, V3[]>(); // help for the automatic pilot: points on the way from the gate at this place of Order to the next one, -1 from the start (Z: height above the ground)
    static readonly V3 orange = new V3(0.86, 0.33, 0.06), blue = new V3(0.10, 0.34, 0.60), steel = new V3(0.62, 0.64, 0.66), white = new V3(0.88, 0.87, 0.83); const double Deg = Math.PI/180;
    static V3 Ink(Gate g) { return g.Colour == 0 ? orange : blue; } static Quat Face(double deg) { return Quat.Axis(V3.UZ, deg*Deg); }
    static Course New(string id, int laps, double x, double y, double yaw) { return new Course { Id = id, Laps = laps, Start = new V3(x, y, 0), Yaw = yaw*Deg }; }
    // every gate is flown once per lap, in the order in which it is built; its name is its number
    Gate Add(Pose at, double w, double h, Look look) { var g = new Gate { At = at, W = w, H = h, Look = look, Round = look == Look.Ring, Colour = Gates.Count%2 }; Order.Add(Gates.Count); Gates.Add(g); g.Name = Gates.Count.ToString(); return g; }
    void Leg(V3 top, double r = 0.025) { double z = H(top.X, top.Y); if (top.Z - z > 0.03) Pole(new V3(top.X, top.Y, z - 0.2), top, r, Stuff.Metal, steel); }
    void Next(params double[] v) { var p = new V3[v.Length/3]; for (int i = 0; i < p.Length; i++) p[i] = new V3(v[3*i], v[3*i+1], v[3*i+2]); Via[Gates.Count - 1] = p; }

    // square gate of fabric, w wide and h high inside, on two legs; mid: height of the middle above the ground
    const double Bar = 0.14; void Edge(Pose at, double w, double h, V3 ink) { // the four bars around an opening
      for (int k = -1; k <= 1; k += 2) { Put(at*new V3(0, 0, k*(h/2 + Bar)), at.R, new V3(0.05, w/2 + 2*Bar, Bar), Stuff.Fabric, ink); Put(at*new V3(0, k*(w/2 + Bar), 0), at.R, new V3(0.05, Bar, h/2), Stuff.Fabric, ink); } }
    Gate Square(double x, double y, double deg, double mid = 1.4, double w = 2.4, double h = 2.1) { var g = Add(new Pose(On(x, y, mid + 0.05), Face(deg)), w, h, Look.Frame); Edge(g.At, w, h, Ink(g)); for (int k = -1; k <= 1; k += 2) Leg(g.At*new V3(0, k*(w/2 + Bar), -h/2 - 2*Bar)); return g; }
    // hoop: short round pieces around the opening, on a post, a high one with two struts
    Gate Hoop(double x, double y, double deg, double mid, double dia = 3.0) {
      var g = Add(new Pose(On(x, y, mid), Face(deg)), dia, dia, Look.Ring); const int n = 16; const double r = 0.055; double R = (dia/2 + r + 0.01)/Math.Cos(Math.PI/n); Func<int, V3> at = i => g.At*new V3(0, R*Math.Sin((i + 0.5)*2*Math.PI/n), -R*Math.Cos((i + 0.5)*2*Math.PI/n));
      for (int i = 0; i < n; i++) Pole(at(i), at(i + 1), r, Stuff.Fabric, i%4 < 2 ? Ink(g) : white); V3 foot = g.At*new V3(0, 0, -R - 0.02); double up = foot.Z - H(x, y); Leg(foot, up > 3 ? 0.045 : 0.035);
      if (up > 1.8) for (int k = -1; k <= 1; k += 2) { V3 p = g.At*new V3(0, k*(0.35 + 0.16*up), 0); p.Z = H(p.X, p.Y) - 0.15; Pole(p, foot - V3.UZ*(up*0.35), 0.022, Stuff.Metal, steel); } return g;
    }
    // feather flag: fly past its pole, side 1: the pole stays on the right, -1: on the left; w: how wide the way is, a low peg marks its other end
    Gate Flag(double x, double y, double deg, int side, double w = 3.6) {
      V3 l = Face(deg)*V3.UY, c = new V3(x, y, 0) + l*(side*(w/2 + 0.08)); double z = H(x, y); var g = Add(new Pose(On(c.X, c.Y, 1.85), Face(deg)), w, 3.2, Look.Flag); V3 foot = new V3(x, y, z), peg = On(x + l.X*side*(w + 0.16), y + l.Y*side*(w + 0.16));
      Pole(foot - V3.UZ*0.2, foot + V3.UZ*3.7, 0.024, Stuff.Metal, steel); double[] wide = { 0.30, 0.36, 0.33, 0.22 }; for (int i = 0; i < 4; i++) Put(foot + V3.UZ*(1.15 + 0.62*i) - l*(side*(0.024 + wide[i])), Face(deg), new V3(0.010, wide[i], 0.31), Stuff.Fabric, i%2 == 0 ? Ink(g) : white); Pole(peg - V3.UZ*0.15, peg + V3.UZ*0.55, 0.03, Stuff.Metal, white); return g;
    }
    // two openings one above the other; the first is flown towards deg, the second back again. up: the lower one comes first
    void Stack(double x, double y, double deg, bool up, double w = 2.6, double h = 2.2) {
      double low = h/2 + 2*Bar + 0.15; for (int i = 0; i < 2; i++) { bool top = i == 0 != up; Add(new Pose(On(x, y, low + (top ? h + 2*Bar : 0)), Face(deg + i*180)), w, h, Look.Frame); } Gate a = Gates[Gates.Count - 2], b = Gates[Gates.Count - 1], lo = up ? a : b, hi = up ? b : a; Pose p = new Pose(lo.At.P, Face(deg));
      V3 z = V3.UZ; Put(p*(z*-(h/2 + Bar)), p.R, new V3(0.05, w/2 + 2*Bar, Bar), Stuff.Fabric, Ink(lo)); Put(p*(z*(h/2 + Bar)), p.R, new V3(0.05, w/2 + 2*Bar, Bar), Stuff.Fabric, white); Put(p*(z*(1.5*h + 3*Bar)), p.R, new V3(0.05, w/2 + 2*Bar, Bar), Stuff.Fabric, Ink(hi));
      for (int k = -1; k <= 1; k += 2) { V3 s = new V3(0, k*(w/2 + Bar), 0); Put(p*s, p.R, new V3(0.05, Bar, h/2), Stuff.Fabric, Ink(lo)); Put(p*(s + z*(h + 2*Bar)), p.R, new V3(0.05, Bar, h/2), Stuff.Fabric, Ink(hi)); Leg(p*(s - z*(h/2 + 2*Bar))); V3 f = p*new V3(-1.3, k*(w/2 + Bar), 0); f.Z = H(f.X, f.Y) - 0.1; Pole(f, p*new V3(-0.05, k*(w/2 + Bar), h*0.45), 0.022, Stuff.Metal, steel); }
    }
    // a frame lying flat on four legs, to dive through from above; deg: where one leaves underneath. Its X points down, its Z towards deg
    Gate Dive(double x, double y, double deg, double high, double w = 3.0) { var g = Add(new Pose(On(x, y, high), Face(deg)*Quat.Axis(V3.UY, Math.PI/2)), w, w, Look.Frame); Edge(g.At, w, w, Ink(g)); for (int k = 0; k < 4; k++) Leg(g.At*new V3(0.05, (k%2*2 - 1)*(w/2 + Bar), (k/2*2 - 1)*(w/2 + Bar)), 0.035); return g; }
    // a bar to hop over between two posts; the way over it is up to 1.9 m high
    Gate Hurdle(double x, double y, double deg, double bar = 1.0, double w = 3.4) { var g = Add(new Pose(On(x, y, bar + 1.05), Face(deg)), w, 1.9, Look.Open); double z = g.At.P.Z - 1.05; for (int i = 0; i < 4; i++) Pole(g.At*new V3(0, w*(i/4.0 - 0.5), -1.05), g.At*new V3(0, w*((i + 1)/4.0 - 0.5), -1.05), 0.05, Stuff.Wood, i%2 == 0 ? Ink(g) : white); for (int k = -1; k <= 1; k += 2) Leg(g.At*new V3(0, k*(w/2 + 0.06), 0.95), 0.035); return g; }
    // short tunnel of square frames; its first and last opening count
    void Tunnel(double x, double y, double deg, int frames, double gap = 1.6, double w = 2.4, double h = 2.2) { V3 d = Face(deg)*V3.UX; double floor = double.MinValue; for (int i = 0; i < frames; i++) floor = Math.Max(floor, H(x + d.X*gap*i, y + d.Y*gap*i)); for (int i = 0; i < frames; i++) { V3 c = new V3(x + d.X*gap*i, y + d.Y*gap*i, floor + h/2 + 2*Bar + 0.05); var at = new Pose(c, Face(deg)); bool end = i == 0 || i == frames - 1; if (end) Add(at, w, h, Look.Frame); Edge(at, w, h, end ? Ink(Gates[Gates.Count - 1]) : white); for (int k = -1; k <= 1; k += 2) Leg(at*new V3(0, k*(w/2 + Bar), -h/2 - 2*Bar)); } }
    // the hay shed, open at both ends: in at one end, out at the other. The bales inside lie on the left, seen along the shed
    void Barn(bool back) { V3 c = On(Meadow.Shed.X, Meadow.Shed.Y); var at = new Pose(c, Quat.Axis(V3.UZ, 0.5)); for (int i = 0; i < 2; i++) { V3 p = at*new V3((i == 0 != back ? -1 : 1)*5.1, -0.65, 0); double lo = H(p.X, p.Y) + 0.2, hi = c.Z + 3.1; Add(new Pose(new V3(p.X, p.Y, (lo + hi)/2), at.R*Quat.Axis(V3.UZ, back ? Math.PI : 0)), 4.4, hi - lo, Look.Open); } }
    // the lookout tower between its beams: floor 0 under everything (free on all sides), 1 and 3 along its X (20 degrees), 2 across; turn: 0, 90, 180, 270 degrees from X
    Gate Lookout(int floor, int turn) { double[] z = { 2.4, 7.0, 11.8, 16.4 }, w = { 4.2, 3.8, 3.4, 3.0 }, h = { 3.8, 4.2, 4.2, 3.8 }; return Add(new Pose(On(Meadow.Tower.X, Meadow.Tower.Y, z[floor]), Quat.Axis(V3.UZ, 0.35 + turn*Deg)), w[floor], h[floor], Look.Open); }

    // ---------- the courses ----------
    public static Course Slalom() { // out along one row of flags and back along the other
      var c = New("slalom", 3, 0, -8, 0); int s = 1; foreach (double x in new[] { 16.0, 31, 46, 61, 76 }) { c.Flag(x, -7, 0, s); s = -s; } c.Flag(78, 13, 180, 1); s = -1; foreach (double x in new[] { 63.0, 48, 33, 18, 3 }) { c.Flag(x, 12, 180, s); s = -s; } c.Flag(-14, 6, 270, 1); return c;
    }
    public static Course Hoops() { var c = New("hoops", 3, 0, -4, -15); c.Hoop(22, -10, -20, 2.1); c.Hoop(45, -22, -35, 5.0); c.Hoop(60, -44, -100, 2.1); c.Hoop(44, -62, 185, 6.0); c.Hoop(18, -54, 165, 2.1); c.Hoop(-8, -50, 170, 7.0); c.Hoop(-26, -38, 95, 2.1); c.Hoop(-16, -13, 28, 4.0); return c; }
    public static Course Hay() { var c = New("shed", 3, 0, -10, 175); c.Square(-20, -14, 165); c.Square(-44, 0, 118); c.Square(-55, 22, 80, 1.7); c.Barn(false); c.Square(-4, 58, 0, 2.4); c.Square(24, 48, -55); c.Square(24, 16, -100); c.Square(8, -8, -165); return c; }
    public static Course Wood() { // along the first trees, once under their crowns, and back in the open
      var c = New("wood", 2, 22, 77, 125); c.Hoop(10, 92, 165, 2.1, 2.8); c.Flag(-17, 77, 185, 1); c.Square(-37, 86, 172, 1.5); c.Square(-52.5, 90.5, 172, 1.5); c.Hoop(-71, 82, 235, 2.1, 2.8); c.Square(-85, 62, 235, 1.8); c.Flag(-97, 38, 265, -1); c.Hoop(-78, 12, 5, 2.6, 2.8); c.Flag(-48, 16, 10, 1); c.Square(-14, 18, 5); c.Square(22, 36, 72, 1.6); c.Square(24, 65, 102, 1.6); return c; }
    public static Course Long() { var c = New("long", 2, 10, -12, 0); double[,] g = { { 34, -12, 5, 1.6 }, { 66, -2, 30, 1.6 }, { 79, 24, 88, 2.4 }, { 72, 52, 128, 1.6 }, { 44, 70, 165, 1.6 }, { 8, 79, 185, 2.8 }, { -26, 66, 215, 1.6 }, { -50, 36, 252, 1.6 }, { -49, 4, 278, 2.4 }, { -34, -30, 318, 1.6 }, { 0, -42, 22, 2.4 } }; for (int i = 0; i < g.GetLength(0); i++) c.Square(g[i, 0], g[i, 1], g[i, 2], g[i, 3], 3.0, 2.4); return c; }
    public static Course Lookouts() { var c = New("tower", 2, 26, -14, -35); c.Square(46, -32, -50, 1.6, 2.6, 2.2); c.Lookout(1, 0); c.Lookout(3, 180); c.Hoop(50, -68, 200, 2.4); c.Square(30, -50, 74, 1.6, 2.6, 2.2); c.Hoop(62, -26, 0, 8.0); c.Lookout(2, 270); c.Lookout(0, 90); c.Square(62, -16, 165, 1.6, 2.6, 2.2); return c; }
    public static Course Stacks() { var c = New("stack", 2, 0, 2, 0); c.Stack(22, 2, 0, true); c.Hurdle(8, -8, -72); c.Square(36, -12, 8); c.Dive(58, -4, 70, 7.0); c.Stack(60, 40, 90, false); c.Square(46, 11, 195); c.Hurdle(17, 18, 180); return c; }
    public static Course Final() { var c = New("final", 2, 0, -6, -10); c.Hoop(22, -10, -15, 2.1, 2.6); c.Square(50, -34, -50); c.Lookout(1, 0); c.Lookout(3, 180); c.Dive(54, -66, 170, 7.0, 2.8); c.Flag(22, -52, 165, 1); c.Flag(4, -50, 180, -1); c.Hoop(-28, -36, 140, 4.5, 2.6); c.Square(-47, 3, 98); c.Barn(false); c.Stack(4, 56, 0, false); c.Hurdle(-9, 23, -68); return c; }
  }

  public static class Courses {
    static CourseInfo C(string id, string name, string text, int level, int laps, double length, double gold, double silver, double bronze, Func<Course> make) { return new CourseInfo { Id = id, Name = name, Text = text, Level = level, Laps = laps, Length = length, Gold = gold, Silver = silver, Bronze = bronze, Slow = id == "stack" ? 1.20 : id == "tower" ? 1.16 : id == "final" ? 1.15 : id == "slalom" ? 1.08 : 1, Make = () => { var c = make(); c.Id = id; c.Name = name; c.Text = text; c.Laps = laps; return c; } }; }
    // Length: one lap along the line of the automatic pilot. The times come from flights in the real physics (tests/race, --medals): bronze is the careful pilot at about 6 m/s without a mistake
    // and 6 % on top for one or two, gold the quickest opponent and 5 % on top, silver lies between them by ratio
    // Slow in the city: gold in Angle is 5 % above a clean flight of the pilot in Angle with skill 0.8, where that is longer than the gold in Acro
    public static readonly List<CourseInfo> All = new List<CourseInfo> {
      C("meadow", "Meadow round", "Six gates around the meadow.", 1, 3, 208, 57, 80, 111, Course.Six),
      C("slalom", "Flag slalom", "Two rows of flags, left and right of the poles in turn.", 1, 3, 208, 61, 83, 114, Course.Slalom),
      C("hoops", "High and low", "Eight hoops, from two to seven metres up.", 2, 3, 222, 62, 86, 119, Course.Hoops),
      C("shed", "Hay shed", "In at one end of the shed and out at the other.", 2, 3, 240, 66, 92, 128, Course.Hay),
      C("wood", "Edge of the wood", "Along the first trees and back across the meadow.", 3, 2, 346, 60, 86, 123, Course.Wood),
      C("long", "The long way", "Wide gates far apart, room for speed.", 3, 2, 385, 66, 95, 137, Course.Long),
      C("tower", "Lookout tower", "Through the tower on four levels.", 4, 2, 293, 56, 80, 113, Course.Lookouts),
      C("stack", "Over and under", "Two double gates, two hurdles and a dive.", 4, 2, 223, 49, 68, 94, Course.Stacks),
      C("final", "Everything", "Tower, dive, flags, shed and a double gate in one lap.", 5, 2, 425, 77, 111, 161, Course.Final),
      T("town", "Round the square", "Across the square and back through the streets.", 1, 2, 208, 39, 54, 75, 1, Course.Town),
      T("market", "Market hall", "In at one door and out at the other, back along the street.", 1, 2, 199, 40, 54, 73, 1.04, Course.Market),
      T("canal", "Under the bridges", "Low over the water, back along the promenade.", 2, 2, 273, 54, 74, 101, 1, Course.Bridges),
      T("yards", "Yards and arches", "Four archways, two yards and the streets between them.", 3, 2, 287, 50, 71, 102, 1.04, Course.Yards),
      T("foundry", "The old foundry", "Through the halls at the height of the doors, out through the yard.", 3, 2, 245, 51, 69, 94, 1.14, Course.Foundry),
      T("site", "Building site", "Two floors, the frame on the crane and down the lift shaft.", 4, 2, 293, 59, 86, 125, 1.25, Course.Site),
      T("roofs", "Over the roofs", "Under both billboards and down between the glass towers.", 4, 2, 532, 101, 148, 217, 1.22, Course.Roofs),
      T("tour", "Grand tour", "Hall, towers, canal and the narrow alley in one lap.", 5, 2, 553, 93, 136, 199, 1.10, Course.Tour),
      T("smelter", "Down the chimney", "Gallery, roof hole, chimney, flue and stairs of the old foundry in one go.", 5, 1, 453, 51, 74, 108, 1.28, Course.Smelter),
    };
    static CourseInfo T(string id, string name, string text, int level, int laps, double length, double gold, double silver, double bronze, double slow, Func<Course> make) { var c = C(id, name, text, level, laps, length, gold, silver, bronze, make); c.Where = Where.City; c.Slow = slow; return c; } // in the city; slow: see CourseInfo
    public static CourseInfo Find(string id) { return All.Find(c => c.Id == id); }
    // from game/rivals.bin: the recorded opponents of this course, quickest first
    public static List<Flight> Rivals(byte[] file, string id) { var c = Find(id); if (c == null || file == null) return new List<Flight>(); int of = c.Make().Order.Count*c.Laps; var l = Flight.Read(file, id); l.RemoveAll(f => f.Gates.Count != of || f.Path.Count < 2); l.Sort((a, b) => a.Time.CompareTo(b.Time)); return l; }
  }
}
