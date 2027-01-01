// The city: streets, houses, canal, viaduct, building site. All solid things with their sizes; the picture is drawn from the same lists. The plan is in docs/CITY.md.
namespace Wash {
  using System; using System.Collections.Generic;

  public enum House { Old, Flats, Glass, Brick, Hall, Church, Plain } // Old: plastered town house with a gable roof. Flats: panel building. Glass: office tower. Plain: core walls, podiums and the like
  public enum Top { Flat, Gable, None }                               // Flat: with a parapet of 0.8 m. Gable: ridge along the longer side, Ridge metres high. None: something else stands on it
  public class Block { public House Kind; public Top Top; public V3 Lo, Hi; public double Ridge, Over; public int Look; public bool Razed; public double Open0, Open1; /* from .. to along x: here the parapet in the south is open, for a bridge */ public V3 Mid { get { return (Lo + Hi)*0.5; } } } // one house or a wing of it, always square to the streets. Over: the gable roof goes on by so much at both ends, into the roof of the next wing. Look: random number for colours and windows
  public class Board { public Pose At; public double W, H; public int Look; } // billboard, X is where it looks to
  public class Car { public string Kind; public int Look; public Pose At; }   // parked

  public partial class City : Place {
    public const double Size = 190, Outer1 = 300, Water = -4, Kerb = 0.15, Road = 5, Street = 8, Canal = -110, Quay = 16; // half sizes: the detailed part, the outer houses; half road, half street with the pavements; the canal along y = Canal, its water 8 m to each side
    public static readonly double[] SX = { -198, -120, -50, 30, 110, 198 }, SY = { -198, -40, 40, 120, 198 };           // middle lines of the streets: along y at these x, along x at these y
    public readonly List<Block> Blocks = new List<Block>(); readonly List<Block> plots = new List<Block>(); /* also the two houses that made room for the foundry: they still take their dice, so that everything else stays as it was */ public readonly List<Board> Boards = new List<Board>(); public readonly List<Car> Parked = new List<Car>();
    public readonly List<Pose> Lamps = new List<Pose>(); // foot of the street lamp, its arm of 1.6 m points along X, 7 m high
    public readonly List<Gate> Gaps = new List<Gate>();  // openings worth flying through, all of them free; X is one way through, the other is as good
    static double Near1(double[] a, double v) { double d = 1e9; foreach (double s in a) d = Math.Min(d, Math.Abs(v - s)); return d; }
    public static double Height(double x, double y) { if (Math.Abs(y - Canal) < 9) return Water; return Kerb*Drone.Smooth(Road, Road + 0.15, Math.Min(Near1(SX, x), Near1(SY, y))); } // the quay walls are solid boxes, 1.5 m thick, so that the step of the ground lies inside them
    public override bool Wet(V3 p) { return Math.Abs(p.Y - Canal) < 8.5 && p.Z < Water + 0.12; }
    readonly Random r = new Random(21);

    public City() {
      Where = Where.City; Name = "City"; Base(false); Near = 290; Far = 400; Edge = 300; Muffle = 0; Load(Open = Course.Town());
      Houses(); Landmarks(); Waterside(); Viaduct(); Around(); Square(); Kerbside(); Foundry(); Fence(); Spots(); Furnish(); Index(); Load(new Course { Where = Where.City }); Load(Open); // the course again, now that the grid is there
    }
    // where the pilot has his pad and stands himself: on the square, in the west gate of the old foundry, or at one of the other places for freestyle. Deg: where the drone looks; Back, Left: where he stands, seen from it
    public static readonly (string Name, string Text, double X, double Y, double Deg, double Back, double Left)[] Starts = {
      ("Town square", "The middle of the town.", 0, 0, 0, 5, 1.5), ("Old foundry", "Halls, roofs, a chimney.", 126, -170, 0, 5.6, 1.4), ("Container yard", "Containers under a gantry.", -187.6, 171.6, 0, 1.6, 1.2), ("North estate", "Passages, bridges, a ball court.", 19.5, 159, 180, 2.2, 1.4), ("Lift tower", "An open shaft, houses on props.", 141, 131, 90, 2.2, 1.4), ("West estate", "A playground, passages, the canal.", -129.6, -71, 180, 1.2, 1.2),
      ("Warehouses", "The coal bridge, narrow passages.", -145, -126.5, 165, 2.2, 1.4), ("Old chapel", "No roof, a round window.", 14, -144, -90, 3, 1.5), ("South estate", "Skywalks, a well 30 m deep.", 81, -128.5, -90, 2.2, 1.4), ("Ruined house", "In the Long yard, with garages.", -145.5, 4.5, 160, 1.5, 1.2) };
    public static V3 Pad(string name) { foreach (var s in Starts) if (s.Name == name) return new V3(s.X, s.Y, 0); throw new ArgumentException("no pad called " + name); }
    public static readonly V3 Mill = new V3(126, -170, 0); public int At { get; private set; } public void Base(int i) { At = Math.Clamp(i, 0, Starts.Length - 1); var s = Starts[At]; HomeYaw = s.Deg*Math.PI/180; Home = On(s.X, s.Y); V3 f = Way(s.Deg), w = Home - f*s.Back + V3.UZ.Cross(f)*s.Left; Watch = On(w.X, w.Y, 1.7); } public void Base(bool mill) { Base(mill ? 1 : 0); } // the pad that belongs to a place where something begins: the foundry's for all around it, the others only for what begins right on them, else the square
    public static int PadAt(V3 p) { if (Math.Abs(p.X - Mill.X) < 25 && Math.Abs(p.Y - Mill.Y) < 25) return 1; for (int i = 2; i < Starts.Length; i++) if (Math.Abs(p.X - Starts[i].X) < 1 && Math.Abs(p.Y - Starts[i].Y) < 1) return i; return 0; }
    partial void Furnish(); // small things by the scenery: CityThings.cs

    // ---------- building blocks ----------
    static readonly V3 grey = new V3(0.55, 0.55, 0.54), steel = new V3(0.42, 0.44, 0.46), yellow = new V3(0.86, 0.62, 0.08), white = new V3(0.80, 0.80, 0.78), rust = new V3(0.42, 0.22, 0.14);
    void Hard(double x0, double x1, double y0, double y1, double z0, double z1, Stuff on = Stuff.Stone) { Solids.Add(Solid.Box(new Pose((x0 + x1)/2, (y0 + y1)/2, (z0 + z1)/2), new V3((x1 - x0)/2, (y1 - y0)/2, (z1 - z0)/2), on)); }      // solid only, somebody draws it
    void Slab(double x0, double x1, double y0, double y1, double z0, double z1, V3 ink, Stuff on = Stuff.Stone) { Put(new V3((x0 + x1)/2, (y0 + y1)/2, (z0 + z1)/2), Quat.Identity, new V3((x1 - x0)/2, (y1 - y0)/2, (z1 - z0)/2), on, ink); } // solid and drawn as it is
    void Gap(string name, double x, double y, double z, double deg, double w, double h) { Gaps.Add(new Gate { At = new Pose(new V3(x, y, z), Quat.Axis(V3.UZ, deg*Math.PI/180)), W = w, H = h, Look = Look.Open, Name = name }); }
    void Build(House k, double x0, double x1, double y0, double y1, double z0, double z1, Top top = Top.Flat, double ridge = 0, double over = 0, bool razed = false, int look = -1) {
      var b = new Block { Kind = k, Over = over, Top = top, Lo = new V3(x0, y0, z0), Hi = new V3(x1, y1, z1), Ridge = ridge, Look = look < 0 ? r.Next(1000) : look, Razed = razed }; plots.Add(b); if (razed) return; Blocks.Add(b); Hard(x0, x1, y0, y1, z0 < 1 ? -1 : z0, z1); const double t = 0.2, h = 0.8;
      if (top == Top.Flat) { Hard(x0, x1, y0, y0 + t, z1, z1 + h); Hard(x0, x1, y1 - t, y1, z1, z1 + h); Hard(x0, x0 + t, y0, y1, z1, z1 + h); Hard(x1 - t, x1, y0, y1, z1, z1 + h); }
      if (top == Top.Gable) { // two slopes, 0.3 m over the walls, and steps inside so that nobody gets under the roof
        bool alongX = x1 - x0 >= y1 - y0; double w = (alongX ? y1 - y0 : x1 - x0)/2, l = (alongX ? x1 - x0 : y1 - y0)/2 + over, up = ridge - z1, a = Math.Atan2(up, w), half = Math.Sqrt(w*w + up*up)/2 + 0.2; var at = new Pose(new V3((x0 + x1)/2, (y0 + y1)/2, z1), alongX ? Quat.Identity : Quat.Axis(V3.UZ, Math.PI/2));
        for (int s = -1; s <= 1; s += 2) Solids.Add(Solid.Box(at*new Pose(new V3(0, s*(w/2 + 0.08), up/2), Quat.Axis(V3.UX, -s*a)), new V3(l + 0.15, half, 0.10), Stuff.Stone));
        for (int i = 0; i < 5; i++) Solids.Add(Solid.Box(at*new Pose(0, 0, up*(i + 0.5)/5), new V3(l, w*(1 - (i + 0.75)/5), up/10), Stuff.Stone));
        if (k == House.Old) { double len = 2*(l - over); int n = Math.Max(1, (int)Math.Round(len/14)); for (int i = 0; i < n; i++) { V3 c = at*new V3(-len/2 + len*(i + 0.5)/n, 1.0, up - 0.35); Put(c, at.R, new V3(0.55, 0.30, 1.45), Stuff.Stone, new V3(0.46, 0.27, 0.20)); } } } // chimneys beside the ridge, 1.1 m higher
    }
    // houses around a yard. Arches 4.4 m wide and 4.5 m high: s, n in the walls along x, w, e in the walls along y; NaN none, otherwise the middle of the passage
    const double AW = 2.2, AH = 4.5;
    void Yard(House k, double x0, double x1, double y0, double y1, double d, double h, double ridge, double s, double n, double w, double e, string name, bool late = false) { // late: the arches in the walls along y came later and must not take more dice than a wall without one
      Top t = ridge > 0 ? Top.Gable : Top.Flat; Action<double, double, double, double, bool, double, string> wing = (a0, a1, b0, b1, alongX, gate, side) => {
        double over = alongX ? 0 : d/2; if (double.IsNaN(gate)) { Build(k, a0, a1, b0, b1, 0, h, t, ridge, over); return; }
        if (alongX) { Build(k, a0, gate - AW, b0, b1, 0, AH, Top.None); Build(k, gate + AW, a1, b0, b1, 0, AH, Top.None); Build(k, a0, a1, b0, b1, AH, h, t, ridge); Gap(name + side, gate, (b0 + b1)/2, AH/2 + 0.05, 90, 2*AW, AH - 0.2); }
        else { int look = late ? r.Next(1000) : -1; Build(k, a0, a1, b0, gate - AW, 0, AH, Top.None, look: look); Build(k, a0, a1, gate + AW, b1, 0, AH, Top.None, look: look); Build(k, a0, a1, b0, b1, AH, h, t, ridge, over, look: look); Gap(name + side, (a0 + a1)/2, gate, AH/2 + 0.05, 0, 2*AW, AH - 0.2); } };
      wing(x0, x1, y0, y0 + d, true, s, ", south arch"); wing(x0, x1, y1 - d, y1, true, n, ", north arch"); wing(x0, x0 + d, y0 + d, y1 - d, false, w, ", west arch"); wing(x1 - d, x1, y0 + d, y1 - d, false, e, ", east arch");
    }

    void Houses() {
      const double no = double.NaN; // row by row from the south west; see the plan
      Build(House.Brick, -186, -170, -184, -132, 0, 12, Top.Gable, 17); Build(House.Brick, -164, -150, -184, -132, 0, 12, Top.Gable, 17); Build(House.Brick, -144, -130, -184, -132, 0, 12, Top.Gable, 17); // warehouses, passages of 6 m
      Yard(House.Old, -110, -60, -186, -132, 11, 14, 19, -85, -85, no, no, "Miller's yard"); foreach (var (x, z, n) in new[] { (42, 18, "west"), (64, 15, "middle"), (86, 12, "east") }) Passage("Passage in the south, " + n, x, x + 12, -184, -132, 36, true, -163, -153, z, z + 9); // canyons of 10 m
      Build(House.Brick, 122, 186, -184, -152, 0, 9, razed: true); Build(House.Plain, 164, 184, -146, -134, 0, 6, razed: true); // now Works.cs
      Passage("Passage in the west, canal side", -188, -132, -92, -78, 27, false, -162, -152, 9, 18); Passage("Passage in the west, street side", -188, -132, -64, -50, 27, false, -168, -158, 6, 15); Yard(House.Old, -110, -60, -92, -50, 11, 15, 20, -85, -85, no, no, "Baker's yard");
      Build(House.Old, -40, 20, -92, -74.5, 0, 14, Top.Gable, 20); Build(House.Old, -40, 20, -69.5, -50, 0, 14, Top.Gable, 20); Build(House.Old, -22, -18, -74.5, -69.5, 6, 9, Top.Flat); Build(House.Old, 3, 6.5, -74.5, -69.5, 4.6, 7.4, Top.Flat); Gap("Narrow alley", -10, -72, 3.4, 0, 5, 6); // the alley between two rows, bridged twice
      Build(House.Brick, 42, 98, -90, -66, 0, 18); Build(House.Glass, 124, 150, -88, -54, 0, 44); Build(House.Glass, 150, 184, -84, -58, 0, 26);
      Yard(House.Old, -188, -130, -30, 30, 12, 15, 20, no, no, 0, 0, "Long yard"); Yard(House.Old, -110, -60, -30, 30, 12, 16, 21, no, no, 0, 0, "Mint yard"); // four arches in one line with the square and the market hall
      Build(House.Flats, -186, -172, 52, 108, 0, 30); Build(House.Flats, -150, -136, 52, 108, 0, 24); Build(House.Glass, 124, 184, 54, 80, 0, 24); Build(House.Glass, 124, 150, 80, 106, 0, 52);
      Build(House.Brick, -186, -132, 134, 160, 0, 16); Yard(House.Old, -110, -60, 132, 188, 12, 15, 20, -85, no, 165, 159, "School yard", true); Passage("Passage in the north, railway side", -38, 18, 136, 150, 33, false, -16, -6, 9, 18); Passage("Passage in the north, far side", -38, 18, 168, 182, 33, false, -10, 0, 15, 24);
      Yard(House.Old, 40, 100, 132, 188, 12, 16, 21, 70, 70, 158.5, no, "Tailor's yard", true); Build(House.Flats, 122, 136, 134, 184, 0, 27); Passage("Passage in the north east", 146, 160, 134, 184, 27, true, 143, 153, 15, 24); Build(House.Flats, 170, 184, 134, 184, 0, 27);
      Billboard(130, 67, 24, 180); Billboard(90, -78, 18, 90);
    }
    void Billboard(double x, double y, double roof, double deg) { var at = new Pose(new V3(x, y, roof), Quat.Axis(V3.UZ, deg*Math.PI/180)); Boards.Add(new Board { At = at*new Pose(0, 0, 5.2), W = 9, H = 4, Look = Boards.Count }); Solids.Add(Solid.Box(at*new Pose(0, 0, 5.2), new V3(0.12, 4.5, 2), Stuff.Metal)); foreach (int k in new[] { -1, 1 }) { Pole(at*new V3(-0.25, k*4, 0), at*new V3(-0.25, k*4, 7), 0.08, Stuff.Metal, steel); Pole(at*new V3(-2.4, k*4, 0), at*new V3(-0.25, k*4, 5.5), 0.05, Stuff.Metal, steel); Pole(at*new V3(-0.2, k*4, 3.4), at*new V3(-0.2, 0, 7), 0.045, Stuff.Metal, steel); } foreach (double z in new[] { 3.4, 5.2, 7 }) Pole(at*new V3(-0.2, -4, z), at*new V3(-0.2, 4, z), 0.05, Stuff.Metal, steel); Gap("Under the billboard " + Boards.Count, x, y, roof + 1.7, deg, 7.4, 2.4); }

    void Landmarks() {
      // market hall, open at both ends
      const double hx0 = 42, hx1 = 98, hw = 15, wall = 9, ridge = 14; foreach (int k in new[] { -1, 1 }) { Hard(hx0, hx1, k > 0 ? hw - 0.4 : -hw, k > 0 ? hw : -hw + 0.4, -1, wall); double a = Math.Atan2(ridge - wall, hw), half = Math.Sqrt(hw*hw + (ridge - wall)*(ridge - wall))/2 + 0.3; Solids.Add(Solid.Box(new Pose(new V3((hx0 + hx1)/2, k*(hw/2 + 0.1), (wall + ridge)/2 + 0.1), Quat.Axis(V3.UX, -k*a)), new V3((hx1 - hx0)/2 + 0.8, half, 0.08), Stuff.Metal)); }
      for (int e = 0; e < 2; e++) { double x = e == 0 ? hx0 : hx1 - 0.4; Hard(x, x + 0.4, -hw, -4.5, -1, wall); Hard(x, x + 0.4, 4.5, hw, -1, wall); Hard(x, x + 0.4, -4.5, 4.5, 6, wall); for (int i = 0; i < 5; i++) { double w = hw*(1 - (i + 0.6)/5); Hard(x, x + 0.4, -w, w, wall + i, wall + i + 1, Stuff.Metal); } Gap("Market hall, " + (e == 0 ? "west" : "east") + " door", x + 0.2, 0, 3.05, 0, 9, 5.7); }
      for (int i = 1; i < 7; i++) { double x = hx0 + i*8; foreach (int k in new[] { -1, 1 }) Pole(new V3(x, k*8, 0), new V3(x, k*8, 11.2), 0.14, Stuff.Metal, new V3(0.16, 0.30, 0.25)); Pole(new V3(x, -hw, wall - 0.2), new V3(x, hw, wall - 0.2), 0.07, Stuff.Metal, new V3(0.16, 0.30, 0.25)); }
      for (int i = 0; i < 6; i++) foreach (int k in new[] { -1, 1 }) Slab(hx0 + 5 + i*8, hx0 + 9 + i*8, k*11 - 1.2, k*11 + 1.2, 0.15, 1.1, new V3(0.45, 0.33, 0.20), Stuff.Wood); // stalls along the walls
      // two glass towers with a bridge between them, 14 m apart
      Build(House.Glass, 126, 150, -29, -7, 0, 78); Build(House.Glass, 126, 150, 7, 29, 0, 62); Build(House.Glass, 134, 142, -7, 7, 40, 44, Top.Flat); Build(House.Plain, 158, 188, -28, -6, 0, 9, Top.None); Terrace(StreetX0, StreetX1); Build(House.Plain, 158, 188, 6, 28, 0, 9); Slab(131, 145, -25, -11, 79.6, 80, grey); foreach (int a in new[] { -5, 5 }) foreach (int b in new[] { -5, 5 }) Pole(new V3(138 + a, -18 + b, 78), new V3(138 + a, -18 + b, 79.6), 0.12, Stuff.Metal, steel); // helipad on the roof
      Gap("Between the towers", 138, 0, 20, 0, 13, 30); Gap("Under the skybridge", 138, 0, 37, 0, 13, 5.5); Gap("Over the skybridge", 138, 0, 48.5, 0, 13, 6);
      // car park with four decks, open on all sides; the ramps lie one above the other in the middle
      const double gx0 = -108, gx1 = -62, gy0 = 52, gy1 = 108, fh = 3, rx0 = -88, rx1 = -82, ry0 = 70, ry1 = 90; for (int f = 1; f <= 4; f++) { double z = f*fh; Slab(gx0, rx0, gy0, gy1, z - 0.25, z, grey); Slab(rx1, gx1, gy0, gy1, z - 0.25, z, grey); Slab(rx0, rx1, gy0, ry0, z - 0.25, z, grey); Slab(rx0, rx1, ry1, gy1, z - 0.25, z, grey);
        Slab(gx0, gx1, gy0, gy0 + 0.15, z, z + 1, white); if (f < 4) Slab(gx0, gx1, gy1 - 0.15, gy1, z, z + 1, white); else { Slab(gx0, RailX - 1.5, gy1 - 0.15, gy1, z, z + 1, white); Slab(RailX + 1.5, gx1, gy1 - 0.15, gy1, z, z + 1, white); } /* open for the bridge over the railway */ foreach (double x in new[] { rx0 - 0.15, rx1 }) Slab(x, x + 0.15, ry0, 83, z, z + 1, white); if (f == 4) Slab(rx0 - 0.15, rx1 + 0.15, ry0 - 0.15, ry0, z, z + 1, white); /* beside the ramp as far as it lies more than 1 m lower */ Slab(gx0, gx0 + 0.15, gy0, gy1, z, z + 1, white); Slab(gx1 - 0.15, gx1, gy0, gy1, z, z + 1, white); double l = Math.Sqrt((ry1 - ry0)*(ry1 - ry0) + fh*fh); Put(new V3((rx0 + rx1)/2, (ry0 + ry1)/2, z - fh/2 - 0.1), Quat.Axis(V3.UX, Math.Atan2(fh, ry1 - ry0)), new V3(2.9, l/2, 0.1), Stuff.Stone, grey); if (f < 4) Gap("Car park, floor " + f, gx0 + 0.1, 72.1, z + 1.87, 0, 7, 1.7); }
      for (int i = 0; i <= 6; i++) for (int j = 0; j <= 7; j++) { double x = gx0 + 0.4 + i*(gx1 - gx0 - 0.8)/6, y = gy0 + 0.4 + j*(gy1 - gy0 - 0.8)/7; if (x > rx0 - 0.5 && x < rx1 + 0.5 && y > ry0 - 2.5 && y < ry1 + 2.5) continue; /* nor right before the ramp */ Slab(x - 0.2, x + 0.2, y - 0.2, y + 0.2, 0, 4*fh - 0.25, grey); }
      // shell of a new building: seven floors, a shaft of 5 by 5 m through all of them
      const double bx0 = 50, bx1 = 82, by0 = 58, by1 = 80, bh = 3.5; for (int f = 1; f <= 7; f++) { double z = f*bh; if (f > 1) Slab(bx0, 63.5, by0, by1, z - 0.25, z, grey); else { Slab(bx0, 63.5, by0, 59.5, z - 0.25, z, grey); Slab(bx0, 63.5, 71.5, by1, z - 0.25, z, grey); } /* a hall two floors high in the west */ Slab(68.5, bx1, by0, by1, z - 0.25, z, grey); Slab(63.5, 68.5, by0, 66.5, z - 0.25, z, grey); Slab(63.5, 68.5, 71.5, by1, z - 0.25, z, grey); if (f < 7) foreach (double y in new[] { by0 + 0.1, by1 - 0.1 }) foreach (double h in new[] { 0.5, 1.0 }) Pole(new V3(bx0, y, z + h), new V3(bx1, y, z + h), 0.03, Stuff.Metal, yellow); }
      for (int i = 0; i < 5; i++) for (int j = 0; j < 3; j++) { double x = bx0 + 0.3 + i*7.85, y = by0 + 0.3 + j*10.7; if (i == 2 && j == 1) continue; Slab(x - 0.22, x + 0.22, y - 0.22, y + 0.22, 0, 7*bh - 0.25, grey); for (int k = 0; k < 4; k++) Pole(new V3(x + (k%2 - 0.5)*0.3, y + (k/2 - 0.5)*0.3, 7*bh), new V3(x + (k%2 - 0.5)*0.3, y + (k/2 - 0.5)*0.3, 7*bh + 0.9), 0.012, Stuff.Metal, rust); }
      Gap("Building site, double hall", bx0, 64.15, 3.4, 0, 9.2, 6.2); Gap("Building site, second floor", bx0, 63.5, 2*bh + 1.6, 0, 9, 3); Gap("Building site, fifth floor", bx0, 74.7, 5*bh + 1.6, 0, 9, 3); Gaps.Add(new Gate { At = new Pose(new V3(66, 69, 7*bh), Quat.Axis(V3.UY, Math.PI/2)), W = 4.6, H = 4.6, Look = Look.Open, Name = "Lift shaft" });
      Crane(92, 94, 46, 200, 26); Church(); Scaffold(46, 94, -66, 8);
    }
    void Crane(double x, double y, double h, double deg, double trolley) { // tower crane: mast, jib of 44 m, a steel frame of 3.4 m hanging on it
      const double m = 0.8; for (int k = 0; k < 4; k++) Pole(new V3(x + (k%2*2 - 1)*m, y + (k/2*2 - 1)*m, 0), new V3(x + (k%2*2 - 1)*m, y + (k/2*2 - 1)*m, h), 0.09, Stuff.Metal, yellow); for (int i = 0; i < (int)(h/2); i++) for (int k = 0; k < 4; k++) { double a = i*2, s = i%2 == 0 ? 1 : -1; V3 p = k < 2 ? new V3(-m*s, k == 0 ? -m : m, a) : new V3(k == 2 ? -m : m, -m*s, a), q = k < 2 ? new V3(m*s, p.Y, a + 2) : new V3(p.X, m*s, a + 2); Pole(new V3(x, y, 0) + p, new V3(x, y, 0) + q, 0.045, Stuff.Metal, yellow); }
      var at = new Pose(new V3(x, y, h), Quat.Axis(V3.UZ, deg*Math.PI/180)); Action<double, double, double, double, double, double, double> rod = (a, b, c, d, e, f, w) => Pole(at*new V3(a, b, c), at*new V3(d, e, f), w, Stuff.Metal, yellow); Put(at*new V3(0, 0, 0.6), at.R, new V3(1.1, 1.1, 0.6), Stuff.Metal, yellow); Put(at*new V3(1.6, -1.3, 0.2), at.R, new V3(0.9, 0.7, 1.0), Stuff.Metal, white); Put(at*new V3(-12, 0, 0.4), at.R, new V3(1.4, 0.8, 1.3), Stuff.Stone, grey);
      rod(-13.5, -0.6, 1, 44, -0.6, 1, 0.08); rod(-13.5, 0.6, 1, 44, 0.6, 1, 0.08); rod(1, 0, 2.3, 44, 0, 2.1, 0.08); for (int i = 0; i < 21; i++) { double a = 1 + i*2.05; rod(a, -0.6, 1, a + 1, 0, 2.25, 0.035); rod(a + 1, 0, 2.25, a + 2.05, 0.6, 1, 0.035); rod(a, 0.6, 1, a, -0.6, 1, 0.035); } rod(0, 0, 1, 0, 0, 7, 0.14); rod(0, 0, 7, 30, 0, 2.2, 0.03); rod(0, 0, 7, -12.5, 0, 1.2, 0.03);
      V3 t = at*new V3(trolley, 0, 0.8), c0 = new V3(t.X, t.Y, 12); Put(t, at.R, new V3(0.7, 0.75, 0.15), Stuff.Metal, steel); const double f1 = 1.7; Pole(t, c0 + V3.UZ*(f1 + 1.4), 0.02, Stuff.Metal, steel); foreach (int k in new[] { -1, 1 }) { Pole(c0 + new V3(0, k*f1, -f1), c0 + new V3(0, k*f1, f1), 0.10, Stuff.Metal, rust); Pole(c0 + new V3(0, -f1, k*f1), c0 + new V3(0, f1, k*f1), 0.10, Stuff.Metal, rust); Pole(c0 + new V3(0, k*f1, f1), c0 + new V3(0, 0, f1 + 1.4), 0.015, Stuff.Metal, steel); } Gap("Frame on the crane", c0.X, c0.Y, c0.Z, 0, 3.0, 3.0);
    }
    void Church() { // nave, and a bell tower by the canal with a belfry open to all sides
      Build(House.Church, -18, -2, -184, -141, 0, 12, Top.Gable, 21); Build(House.Church, -14, -6, -141, -133, 0, 25, Top.None); foreach (int a in new[] { -1, 1 }) foreach (int b in new[] { -1, 1 }) Hard(-10 + a*3.4 - 0.6, -10 + a*3.4 + 0.6, -137 + b*3.4 - 0.6, -137 + b*3.4 + 0.6, 25, 30.5); Hard(-14.3, -5.7, -141.3, -132.7, 30.5, 31.2); double[] rr = { 3.4, 2.5, 1.7, 1.0, 0.45, 0.12 }; for (int i = 0; i < 5; i++) { double z = 31.2 + i*3.2; Hard(-10 - rr[i], -10 + rr[i], -137 - rr[i], -137 + rr[i], z, z + 3.2); } Solids.Add(Solid.Rod(new V3(-10, -137, 47), new V3(-10, -137, 49.5), 0.05, Stuff.Metal));
      Gap("Belfry", -10, -137, 27.8, 0, 5.4, 5.0); Gap("Belfry, across", -10, -137, 27.8, 90, 5.4, 5.0);
    }
    void Scaffold(double x0, double x1, double y, int levels) { // in front of the brick house, 1.5 m deep, a deck every 2.2 m
      for (double x = x0; x <= x1 + 0.1; x += 3) foreach (double d in new[] { 0.15, 1.5 }) Pole(new V3(x, y + d, 0), new V3(x, y + d, levels*2.2 + 1.1), 0.026, Stuff.Metal, steel); for (int i = 1; i <= levels; i++) { double z = i*2.2; Slab(x0, x1, y + 0.2, y + 1.45, z - 0.05, z, new V3(0.50, 0.40, 0.26), Stuff.Wood); foreach (double h in new[] { 0.5, 1.0 }) Pole(new V3(x0, y + 1.5, z + h), new V3(x1, y + 1.5, z + h), 0.024, Stuff.Metal, steel); }
    }

    void Waterside() { // quay walls, four road bridges, a footbridge
      V3 stone = new V3(0.42, 0.40, 0.37); foreach (int k in new[] { -1, 1 }) { double a = Canal + k*8, b = Canal + k*9.5; double at = -340; foreach (double x in SX) { Slab(at, x - Street, Math.Min(a, b), Math.Max(a, b), -6, 0.15, stone); Slab(x - Street, x + Street, Math.Min(a, b), Math.Max(a, b), -6, 0, stone); at = x + Street; } Slab(at, 340, Math.Min(a, b), Math.Max(a, b), -6, 0.15, stone); } // lower where a road crosses
      foreach (double x in SX) { Slab(x - Street, x + Street, Canal - 10, Canal + 10, -0.75, 0.02, stone); foreach (int k in new[] { -1, 1 }) { Slab(x + (k > 0 ? 5.15 : -7.65), x + (k > 0 ? 7.65 : -5.15), Canal - 10, Canal + 10, 0.02, Kerb, stone); Slab(x + k*(Street - 0.2) - 0.15, x + k*(Street - 0.2) + 0.15, Canal - 10, Canal + 10, 0, 1.0, stone); } if (Math.Abs(x) < 190) Gap("Bridge " + (x < -100 ? "one" : x < 0 ? "two" : x < 100 ? "three" : "four"), x, Canal, -2.35, 0, 14, 2.8); }
      const double fx = -10; double z0 = 0.5; Slab(fx - 1.5, fx + 1.5, Canal - 12, Canal + 12, z0 - 0.2, z0, new V3(0.44, 0.33, 0.22), Stuff.Wood); foreach (int k in new[] { -1, 1 }) { V3 last = V3.Zero; for (int i = 0; i <= 8; i++) { double y = Canal - 12 + i*3, z = z0 + 4*Math.Sin(Math.PI*i/8); V3 p = new V3(fx + k*1.55, y, z); if (i > 0) { Pole(last, p, 0.09, Stuff.Metal, new V3(0.18, 0.34, 0.30)); if (i < 8) Pole(new V3(p.X, y, z0), p, 0.03, Stuff.Metal, steel); } last = p; } Pole(new V3(fx + k*1.55, Canal - 12, z0 + 1), new V3(fx + k*1.55, Canal + 12, z0 + 1), 0.03, Stuff.Metal, steel); }
      Gap("Under the footbridge", fx, Canal, -1.9, 0, 15, 3.6);
    }
    void Viaduct() { // the railway runs along the street at y = 120, 7.6 m up, on piers every 14 m
      V3 stone = new V3(0.50, 0.47, 0.43); for (double x = -308; x < 308; x += 28) Slab(x, x + 28, 115.8, 124.2, 6.6, 7.6, stone); foreach (int k in new[] { -1, 1 }) Slab(-308, 308, 120 + k*4.1 - 0.1, 120 + k*4.1 + 0.1, 7.6, 8.5, stone);
      for (double x = -301; x < 308; x += 14) { if (Near1(SX, x) < 6.5) continue; Slab(x - 0.6, x + 0.6, 118.4, 121.6, -1, 6.6, stone); } Gap("Under the railway, west", -84, 120, 3.3, 90, 12, 6); Gap("Under the railway, east", 70, 120, 3.3, 90, 12, 6);
    }
    void Around() { // simpler houses outside the detailed part, so that the streets go on
      double[] xs = { -294, -206, -190, -128, -112, -58, -42, 22, 38, 102, 118, 190, 206, 294 }, ys = { -294, -206, -190, -128, -92, -48, -32, 32, 48, 112, 128, 190, 206, 294 };
      for (int i = 0; i < xs.Length; i += 2) for (int j = 0; j < ys.Length; j += 2) { if (i > 0 && i < xs.Length - 2 && j > 0 && j < ys.Length - 2) continue; double x0 = xs[i] + 2, x1 = xs[i+1] - 2, y0 = ys[j] + 2, y1 = ys[j+1] - 2; int nx = x1 - x0 > 60 ? 2 : 1, ny = y1 - y0 > 60 ? 2 : 1; for (int a = 0; a < nx; a++) for (int b = 0; b < ny; b++) { double wx = (x1 - x0 - (nx - 1)*10)/nx, wy = (y1 - y0 - (ny - 1)*10)/ny, u = x0 + a*(wx + 10), v = y0 + b*(wy + 10); int k = r.Next(10); double h = k < 5 ? 12 + r.Next(3)*3 : k < 8 ? 21 + r.Next(5)*3 : 12; Build(k < 5 ? House.Old : k < 8 ? House.Flats : House.Brick, u, u + wx, v, v + wy, 0, h, Math.Min(wx, wy) < 30 && k < 5 ? Top.Gable : Top.Flat, h + 5); } }
    }
    void Square() { // town square with the landing pad, and the park north of it. The line y = 0 stays free from the west end to the east end
      Slab(-27, -23, -18, -14, 0.15, 1.4, new V3(0.52, 0.50, 0.46)); Pole(new V3(-25, -16, 1.4), new V3(-25, -16, 9), 0.45, Stuff.Stone, new V3(0.60, 0.58, 0.53)); // column
      Slab(-29, -19, 13, 14, 0.15, 0.7, white); Slab(-29, -19, 22, 23, 0.15, 0.7, white); Slab(-29, -28, 14, 22, 0.15, 0.7, white); Slab(-20, -19, 14, 22, 0.15, 0.7, white); Slab(-24.6, -23.4, 17.4, 18.6, 0.15, 2.2, white);                    // fountain
      for (int i = 0; i < 6; i++) { double x = -36 + i*10.5; Tree(i%3, x, -27, r.NextDouble()*6, 0.42 + 0.06*r.NextDouble()); Tree((i + 1)%3, x, 27, r.NextDouble()*6, 0.42 + 0.06*r.NextDouble()); }
      for (int i = 0; i < 200 && Plants.Count < 44; i++) { double x = -38 + 56*r.NextDouble(), y = 52 + 56*r.NextDouble(); if (new V3(x + 10, y - 80, 0).Len < 9 || Math.Abs(y - 80 - (x + 10)*0.4) < 4 || Plants.Exists(p => new V3(p.P.X - x, p.P.Y - y, 0).Len < 7)) continue; Tree(r.Next(4), x, y, r.NextDouble()*6, 0.55 + 0.35*r.NextDouble()); }
      for (int k = 0; k < 6; k++) { if (k%3 == 0) continue; /* two would stand in the way through the rose arches */ double a = (k + 0.5)*Math.PI/3; V3 p = new V3(-10 + 3*Math.Cos(a), 80 + 3*Math.Sin(a), 0); Pole(p, p + V3.UZ*3.2, 0.08, Stuff.Wood, white); } Hard(-13.4, -6.6, 76.6, 83.4, 3.2, 3.5, Stuff.Wood); Hard(-12, -8, 78, 82, 3.5, 4.6, Stuff.Wood); Gap("Pavilion in the park", -10, 80, 1.7, 0, 2.4, 2.8); // roof of the pavilion: drawn by the scenery
      foreach (double x in new[] { -160.0, -161, -159 }) for (int i = 0; i < 3; i++) Tree(r.Next(3), x + (i - 1)*2, 62 + i*18, i, 0.5); for (int i = 0; i < 6; i++) Tree(6 + i%2, 48 + i*9, -56, i, 0.7);
    }
    void Kerbside() { // lamps and parked cars. Lamps stand 5.7 m from the middle of the street, cars on one side only, 3.9 m from it
      Func<double, double, bool> free = (x, y) => Math.Abs(y - Canal) > Quay + 2 && (Near1(SX, x) > 11 || Near1(SY, y) > 11); int side = 1;
      foreach (double x in SX) for (double y = -184; y < 190; y += 27, side = -side) if (free(x, y)) Lamp(x + side*5.7, y, side > 0 ? 180 : 0); foreach (double y in SY) if (y != 120) for (double x = -182; x < 190; x += 27, side = -side) if (free(x, y)) Lamp(x == 142 && y < -190 ? 146.4 : x, y + side*5.7, side > 0 ? -90 : 90);
      foreach (double x in SX) for (double y = -186; y < 188; y += 6.4) if (Near1(SY, y) > 14 && Math.Abs(y - Canal) > Quay + 3 && r.NextDouble() < 0.42) Park(x - 3.9, y, -90); foreach (double y in SY) if (y != 120) for (double x = -186; x < 188; x += 6.4) if (Near1(SX, x) > 14 && r.NextDouble() < 0.42) Park(x, y + 3.9, 180);
    }
    void Lamp(double x, double y, double deg) { var at = new Pose(On(x, y), Quat.Axis(V3.UZ, deg*Math.PI/180)); Lamps.Add(at); Solids.Add(Solid.Rod(at.P, at*new V3(0, 0, 7), 0.07, Stuff.Metal)); Solids.Add(Solid.Rod(at*new V3(0, 0, 7), at*new V3(1.6, 0, 7.15), 0.05, Stuff.Metal)); }
    void Park(double x, double y, double deg) { string k = r.NextDouble() < 0.14 ? "van" : "car"; var at = new Pose(new V3(x + (r.NextDouble() - 0.5)*0.2, y + (r.NextDouble() - 0.5)*0.2, 0), Quat.Axis(V3.UZ, deg*Math.PI/180 + (r.NextDouble() - 0.5)*0.03)); int look = r.Next(1000); if (Math.Abs(y) < 5 || x > 190 && y > -176 && y < -163) return; /* the line y = 0 and the gate of the foundry stay free */ Parked.Add(new Car { Kind = k, Look = look, At = at }); foreach (var s in Vehicles.Make(k, 0).Parts) Solids.Add(Solid.Box(at*s.At, s.Half, s.On)); }
  }

  public static class Vehicles { // sizes of everything on wheels, for the collisions; the picture has the same
    public static bool Known(string kind) { return kind is "car" or "van" or "truck" or "bus" or "coach"; }
    public static Mover Make(string kind, int look) {
      var m = new Mover { Kind = kind, Look = look }; switch (kind) {
        case "car": return m.Box(0, 0, 0.58, 2.15, 0.88, 0.34).Box(-0.25, 0, 1.18, 1.15, 0.72, 0.27);
        case "van": return m.Box(0, 0, 1.20, 2.5, 0.98, 0.95).Box(2.55, 0, 0.75, 0.25, 0.95, 0.45);
        case "truck": return m.Box(-1.0, 0, 0.98, 3.1, 1.2, 0.12, Stuff.Wood).Box(-1.0, 0, 0.62, 3.1, 0.5, 0.24).Box(3.1, 0, 1.45, 0.9, 1.15, 1.05); // flat bed 6.2 by 2.4 m, 1.10 m above the road
        case "bus": return m.Box(0, 0, 1.62, 5.9, 1.25, 1.33);
        case "coach": return m.Box(0, 0, 1.95, 8.8, 1.4, 1.75); // one carriage of the train, z = 0 on the rails
        default: throw new ArgumentException(kind); } }
  }
}
