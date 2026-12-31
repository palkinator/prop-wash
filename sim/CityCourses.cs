// The courses in the city: between houses, through what is open there anyway (City.Gaps), with a few gates in the streets where the way needs one. There is no traffic in races.
// The first two are for somebody who has just finished the easy ones on the meadow: wide openings, low, no corner tighter than a street. tests/race checks them against everything solid in the city.
namespace Wash {
  using System; using System.Collections.Generic;

  public partial class Course {
    static Course Here(string id, int laps, double x, double y, double yaw) { var c = New(id, laps, x, y, yaw); c.Where = Where.City; return c; }
    // an opening of the city itself; z is its middle, above the level of the streets. The numbers are those of City.Gaps, or of the walls and columns around it
    Gate Gap(double x, double y, double z, double deg, double w, double h) { return Add(new Pose(new V3(x, y, z), Face(deg)), w, h, Look.Open); }
    // a gantry across a whole street: legs behind the kerbs, the opening from 3.5 m up. Town stands there in free flight too, and then cars and buses (3 m high) drive below it
    Gate Arch(double x, double y, double deg) {
      const double w = 10.3, h = 2.8, b = 0.13, low = 3.5; var g = Add(new Pose(new V3(x, y, low + h/2), Face(deg)), w, h, Look.Frame); for (int k = -1; k <= 1; k += 2) Put(g.At*new V3(0, 0, k*(h/2 + b)), g.At.R, new V3(0.06, w/2 + 2*b, b), Stuff.Fabric, Ink(g));
      for (int k = -1; k <= 1; k += 2) { V3 p = g.At*new V3(0, k*(w/2 + b), 0); double z = H(p.X, p.Y) - 0.1, top = low + h; Put(new V3(p.X, p.Y, (z + top)/2), g.At.R, new V3(b, b, (top - z)/2), Stuff.Fabric, white); } return g;
    }
    // a square gate standing on a roof or a deck at height z
    Gate Roof(double x, double y, double z, double deg, double mid = 1.5, double w = 3.0, double h = 2.3) { var g = Add(new Pose(new V3(x, y, z + mid + 0.05), Face(deg)), w, h, Look.Frame); Edge(g.At, w, h, Ink(g)); for (int k = -1; k <= 1; k += 2) { V3 p = g.At*new V3(0, k*(w/2 + Bar), -h/2 - 2*Bar); if (p.Z - z > 0.03) Pole(new V3(p.X, p.Y, z - 0.05), p, 0.03, Stuff.Metal, steel); } return g; }

    // what stands in the city in free flight as well: once round the northern half of the square. The pad and the line y = 0 stay free
    public static Course Town() { var c = Here("town", 2, -6, -7, 0); c.Square(14, -7, 0, 2.2, 3.4, 2.6); c.Arch(30, 13, 90); c.Arch(13, 40, 180); c.Arch(-32, 40, 180); c.Arch(-50, 28.75, 270); c.Square(-30, -7, 0, 2.2, 3.4, 2.6); return c; }
    public static Course Market() { var c = Here("market", 2, 32, 0, 0); c.Gap(42.2, 0, 3.05, 0, 9, 5.7); c.Hoop(70, 0, 0, 2.8, 3.6); c.Gap(97.8, 0, 3.05, 0, 9, 5.7); c.Square(110, -21, 270, 1.6, 3.4, 2.5); c.Square(88, -40, 180, 1.6, 3.4, 2.5); c.Square(50, -40, 180, 1.6, 3.4, 2.5); c.Square(30, -20, 90, 1.6, 3.4, 2.5); return c; }
    public static Course Bridges() { var c = Here("canal", 2, -76, -123, 35); c.Gap(-50, City.Canal, -2.35, 0, 14, 2.8); c.Gap(-10, City.Canal, -1.9, 0, 15, 3.6); c.Gap(30, City.Canal, -2.35, 0, 14, 2.8); c.Hoop(55, -112, -25, 5.0, 3.4); c.Square(40, -127, 180, 1.6, 3.0, 2.4); c.Square(0, -127, 180, 1.6, 3.0, 2.4); c.Square(-40, -127, 180, 1.6, 3.0, 2.4); c.Hoop(-69, -121, 80, 2.6, 3.4); return c; }
    public static Course Yards() { var c = Here("yards", 2, -42, 0, 180); c.Gap(-66, 0, 2.33, 180, 4.4, 4.2); c.Hurdle(-85, 0, 180, 1.3, 4.0); c.Gap(-104, 0, 2.33, 180, 4.4, 4.2); c.Square(-120, -22, 270); c.Square(-102, -40, 0); c.Gap(-85, -55.5, 2.33, 270, 4.4, 4.2); c.Gap(-85, -86.5, 2.33, 270, 4.4, 4.2); c.Square(-67, -98, 5); c.Square(-50, -72, 90); c.Hoop(-50, -32, 90, 2.4, 2.8); return c; }
    // through the second floor, back through the frame on the crane, through the fifth floor, over the roof into the lift shaft and out at the bottom
    public static Course Site() { var c = Here("site", 2, 30, 52, 40); c.Gap(50, 63.5, 8.6, 0, 9, 3); c.Gap(82, 63.5, 8.6, 0, 9, 3); c.Next(92, 67, 9.5, 93, 78, 11); c.Gap(67.57, 85.11, 12, 180, 3, 3); c.Next(46, 84.5, 15.5, 39, 79, 18); c.Gap(50, 74.7, 19.1, 0, 9, 3); c.Gap(82, 74.7, 19.1, 0, 9, 3); c.Next(90, 72, 22.5, 85, 66, 27, 74, 67.5, 29);
      c.Add(new Pose(new V3(66, 69, 24.5), Quat.Axis(V3.UY, Math.PI/2)), 4.6, 4.6, Look.Open); c.Gap(62.1, 58.1, 1.6, 270, 7, 2.7); c.Hoop(46, 43, 185, 2.4, 3.0); c.Next(33, 50, 5); return c; }
    // under both billboards, over the bridge between the glass towers and down behind it
    public static Course Roofs() { var c = Here("roofs", 2, 82, -122, 70); c.Gap(90, -78, 19.7, 90, 7.4, 2.4); c.Next(98, -40, 34, 116, -8, 46); c.Gap(138, 0, 48.5, 0, 13, 6); c.Add(new Pose(new V3(147.5, 0, 34), Quat.Axis(V3.UY, Math.PI/2)), 13, 9, Look.Open); c.Square(174, 0, 0, 3.0, 3.2, 2.6); c.Hoop(199.5, 26, 95, 8.0, 3.4); c.Roof(166, 67, 24, 180); c.Gap(130, 67, 25.7, 180, 7.4, 2.4);
      c.Hoop(110, 34, 270, 8.0, 3.2); c.Square(110, -10, 270, 1.8, 3.0, 2.4); c.Square(110, -54, 270, 1.8, 3.0, 2.4); c.Hoop(100, -97.5, 200, 8.0, 3.2); return c; }
    // hall, towers, canal and alley in one lap
    public static Course Tour() { var c = Here("tour", 2, 14, 0, 0); c.Gap(42.2, 0, 3.05, 0, 9, 5.7); c.Flag(62, 0, 0, 1); c.Flag(80, 0, 0, -1); c.Gap(97.8, 0, 3.05, 0, 9, 5.7); c.Square(134, 0, 0, 2.2); c.Hoop(154, -26, 270, 2.4, 2.8); c.Square(124, -40, 180, 1.6); c.Hoop(110, -68, 270, 3.0, 2.8); c.Hoop(74, City.Canal, 180, 2.4, 2.8); c.Gap(30, City.Canal, -2.35, 180, 14, 2.8); c.Gap(-10, City.Canal, -1.9, 180, 15, 3.6);
      c.Square(-50, -90, 90, 1.8); c.Gap(-10, -72, 3.4, 0, 5, 6); c.Square(30, -52, 90, 1.6); c.Hurdle(30, -22, 90); return c; }
  }
}
