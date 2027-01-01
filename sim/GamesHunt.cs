// Games for a free pilot: balloons to burst, openings of the city to fly through against the clock, and tricks for points. The automatic pilot that plays them is at the end.
namespace Wash {
  using System; using System.Collections.Generic; using Wash.Hunts;

  public static partial class Games {
    static partial void Hunt(List<GameInfo> to) {
      var a = new GameInfo { Id = "balloons", Name = "Balloon hunt", Level = 1, Points = true, Seconds = 90, Unit = "points", Bronze = 80, Silver = 160, Gold = 240,
        Text = "24 balloons hang over the streets, the roofs and the canal. Fly through them to burst them, in any order. A coloured one gives 10 points. The small golden ones hide in tight places and give 30. You have 90 seconds." };
      a.Make = (p, m) => new Balloons(a, p, m, Balloons.Town); to.Add(a);
      var b = new GameInfo { Id = "meadowballoons", Name = "Balloons on the meadow", Where = Where.Meadow, Level = 1, Points = true, Seconds = 60, Unit = "points", Bronze = 60, Silver = 120, Gold = 180,
        Text = "14 balloons between the trees, the shed and the lookout tower. Fly through them to burst them, in any order. A coloured one gives 10 points, a small golden one 30. You have 60 seconds." };
      b.Make = (p, m) => new Balloons(b, p, m, Balloons.Field); to.Add(b);
      var c = new GameInfo { Id = "gaps", Name = "Gap hunt", Level = 3, Unit = "s", Bronze = 240, Silver = 130, Gold = 95,
        Text = "Twelve openings: arches, doors, bridges, a narrow alley, a steel frame on a crane. Fly through all of them, in any order and from either side, as quickly as you can. Touching a wall costs 2 seconds." };
      c.Make = (p, m) => new Openings(c, p, m); to.Add(c);
      var e = new GameInfo { Id = "backyards", Name = "Back yards", Level = 4, Unit = "s", Bronze = 280, Silver = 160, Gold = 115,
        Text = "Fourteen openings low down in the west: containers, a playground, a ruined house, garages, a glass roof. All of them in any order and from either side, as quickly as you can. Touching something costs 2 seconds." };
      e.Make = (p, m) => new Openings(e, p, m, Openings.Yards) { Start = City.Pad("West estate"), Yaw = Math.PI }; to.Add(e);
      var h = new GameInfo { Id = "highlow", Name = "High and low", Level = 5, Unit = "s", Bronze = 320, Silver = 180, Gold = 130,
        Text = "Fourteen openings in the east, from a bridge 48 m up to the foot of a lift shaft: wells, rings on roofs, a chapel. Any order, either side, as quickly as you can. Touching something costs 2 seconds." };
      h.Make = (p, m) => new Openings(h, p, m, Openings.Heights) { Start = City.Pad("South estate"), Yaw = -Math.PI/2 }; to.Add(h);
      var d = new GameInfo { Id = "tricks", Name = "Trick run", Level = 3, Only = Mode.Acro, Points = true, Seconds = 90, Unit = "points", Bronze = 1000, Silver = 3000, Gold = 8000, // in Angle the drone cannot turn over
        Text = "Rolls, flips, loops, dives, gaps, flying close to walls: all give points. A trick within 4 s of the last one counts double, the next triple, up to 5 times. Repeats count less. A crash costs what is not safe yet." };
      d.Make = (p, m) => new Tricks(d, p, m); to.Add(d);
    }
  }
}

namespace Wash.Hunts {
  using System; using System.Collections.Generic; using System.Globalization; using System.Linq;

  // What all of them share: countdown, time limit with ticks, a free place to go on after a crash, distances to what is near.
  abstract class Timed : Game {
    protected readonly Place place; readonly double limit; int tick = 11; V3 last; bool has; protected bool jumped; // jumped: put somewhere else since the last step
    protected Timed(GameInfo g, Place p, Mode m, double limit) { Info = g; place = p; Mode = m; Id = g.Id; Title = g.Name; this.limit = limit; Course = new Course { Id = g.Id, Name = g.Name, Where = g.Where }; Count = 3; Stage = Stage.Count; Goal = "Get ready"; if (g.Seconds > 0) Left = limit; }
    protected static string S(double v, string f = "0.#") { return v.ToString(f, CultureInfo.InvariantCulture); }
    protected static string Clock(double t) { int m = (int)(t/60); return m > 0 ? m + ":" + S(t - 60*m, "00.0") : S(t, "0.0") + " s"; }
    protected abstract void Go(); protected abstract void Fly(Drone d, Fc f, V3 before, double dt); protected abstract void Late();

    public override void Step(Drone d, Fc f, V3 before, double dt) {
      if (Stage == Stage.Count) { int c = (int)Math.Ceiling(Count); Count -= dt; if (Count <= 0) { Count = 0; Stage = Stage.Fly; Goal = ""; News.Enqueue("go"); Go(); } else if ((int)Math.Ceiling(Count) != c) News.Enqueue("count"); return; }
      if (Stage != Stage.Fly) return; Time += dt; jumped = has && (d.At.P - last).Len2 > 0.09; if (jumped) before = d.At.P; last = d.At.P; has = true; // a drone that is carried bursts nothing on its way
      double left = Math.Max(0, limit - Time); if (Info.Seconds > 0 || left <= 30) Left = left; int s = (int)Math.Ceiling(left); if (s < tick && s > 0) { tick = s; News.Enqueue("tick"); }
      Fly(d, f, before, dt); if (Stage == Stage.Fly && Time >= limit) Late();
    }
    protected void End(bool passed, string result) { Stage = Stage.Done; Passed = passed; Stars = passed ? Info.Medal(Score) : 0; Result = result; Goal = Hint = ""; Target = Then = -1; Left = Info.Seconds > 0 ? Math.Max(0, limit - Time) : double.NaN; foreach (var t in Things) t.Next = false; News.Enqueue(passed ? "done" : "fail"); }
    protected void Won(string what, string news) { Bonus = what; Bonuses++; News.Enqueue(news); }

    // distance to the next solid thing, exact up to about a metre and a half
    protected static double Near(World w, V3 q, double far, out V3 n) {
      double best = far; n = V3.UZ; V3 e; for (int i = 0; i < 5; i++) { V3 c = new V3(q.X + (i == 1 ? 1.2 : i == 2 ? -1.2 : 0), q.Y + (i == 3 ? 1.2 : i == 4 ? -1.2 : 0), q.Z); var l = w.SolidsAt(c); if (i > 0 && ReferenceEquals(l, w.SolidsAt(q))) continue;
        foreach (var s in l) { if (q.X < s.Lo.X - best || q.X > s.Hi.X + best || q.Y < s.Lo.Y - best || q.Y > s.Hi.Y + best || q.Z < s.Lo.Z - best || q.Z > s.Hi.Z + best) continue; double a = s.Dist(q, out e); if (a < best) { best = a; n = e; } } } return best;
    }
    internal static bool Free(Place w, V3 p, double room) { // enough air around for a drone that has just been lifted there; not in leaves and not in the water
      if (p.Z - w.Ground(p.X, p.Y) < room || w.Wet(p)) return false; V3 n; if (Near(w, p, room + 0.01, out n) < room || w.Clear(p) < 0.46 || w.Clear(p - V3.UZ*0.4) < 0.46) return false; foreach (var g in w.GreenAt(p)) if ((g.P - p).Len < g.R + 0.35) return false; return true;
    }
    // the nearest free place above where it lies, never lower than the street: whoever falls into the canal comes out above the quay
    public override void Back(Drone d, out V3 at, out double yaw) {
      V3 p = d.At.P, q = p; double most = place.Where == Where.City ? 185 : 260; p.X = Math.Clamp(p.X, -most, most); p.Y = Math.Clamp(p.Y, -most, most); bool found = false; double floor = place.Where == Where.City ? 0 : -1e9;
      for (double room = 0.9; !found && room > 0.4; room -= 0.4) for (double r = 0; r < 16 && !found; r += 1) for (int k = 0; k < (r > 0 ? 12 : 1) && !found; k++) foreach (double up in ups) { q = p + new V3(r*Math.Cos(k*Math.PI/6), r*Math.Sin(k*Math.PI/6), 0); q.Z = Math.Max(Math.Max(p.Z, floor), place.Ground(q.X, q.Y)) + up; if (Free(place, q, room)) { found = true; break; } }
      if (!found) { q = place.On0(Start.X, Start.Y, 2); } yaw = Lessons.Exercise.Nose(d); V3 to; if (Where_(out to)) { to -= q; if (to.X*to.X + to.Y*to.Y > 1) yaw = Math.Atan2(to.Y, to.X); } at = new V3(q.X, q.Y, q.Z - place.Ground(q.X, q.Y));
    }
    static readonly double[] ups = { 1.6, 2.6, 4.5, 7 }; protected virtual bool Where_(out V3 to) { to = V3.Zero; return false; } // what to look at when going on
  }
  static class More { public static V3 On0(this Place p, double x, double y, double up) { return new V3(x, y, p.Ground(x, y) + up); } }

  // ---------- balloons ----------
  class Spot { public V3 P; public string Name; public bool Gold; public double Yaw = double.NaN; } // P: in the city as it is, on the meadow with the height above the ground in Z. Yaw: from where to get at it, a help for the automatic pilot
  class Balloons : Timed {
    static Spot B(double x, double y, double z, string name) { return new Spot { P = new V3(x, y, z), Name = name }; } static Spot G(double x, double y, double z, string name) { return new Spot { P = new V3(x, y, z), Name = name, Gold = true }; }
    public static readonly Spot[] Town = {
      B(16, 5, 2.6, "on the square"), B(-16, -12, 3.5, "on the square"), B(-12, 14, 5, "on the square"), B(30, -20, 4, "in the street"), B(30, 24, 3.2, "in the street"), B(0, 40, 4.5, "in the street"), B(4, -40, 3, "in the street"), B(-50, 6, 3.5, "in the street"), B(-50, -40, 7, "over the crossing"), B(66, 40, 3.5, "in the street"), B(110, -14, 5, "in the street"),
      B(70, 0, 4.2, "in the market hall"), B(62, 0, 16.6, "on the roof of the market hall"), B(-10, -60, 22.5, "on the roof ridge"), B(60, -80, 20.5, "on the brick house"), B(-94, 84, 14.6, "on top of the car park"), B(-30, -110, -1.2, "over the canal"), B(12, -110, 1.2, "over the canal"), B(-85, 6, 5, "in the yard"),
      G(-10, -110, -1.9, "under the footbridge"), G(-10, -137, 27.6, "in the church tower"), G(67.6, 85.7, 12, "in the frame on the crane"), G(-10, 80, 1.8, "in the pavilion"), G(-10, -72, 3.4, "in the narrow alley") };
    public static readonly Spot[] Field = {
      B(16, 4, 2, "ahead of the pad"), B(30, -12, 3.5, "over the grass"), B(12, 20, 5, "over the grass"), B(-14, 14, 2.5, "over the grass"), B(52, 6, 3, "over the grass"), B(28, 40, 4, "over the grass"), B(-16, -18, 3, "over the grass"), B(24.8, -36, 4, "behind the bales"), B(46, -34, 6, "over the grass"), B(4, 56, 6, "behind the oak"),
      G(-34, 46, 2.0, "in the hay shed"), new Spot { P = new V3(78, -58, 21.1), Name = "at the top of the lookout tower", Gold = true, Yaw = 0.35 }, G(78, -58, 7.0, "inside the lookout tower"), G(-24, -6, 4.6, "above the flag") };
    readonly Spot[] spots; readonly double[] near; int next = -1, wait; const double Reach = 0.18; // from the middle of the drone to the tips of its propellers
    public Balloons(GameInfo g, Place p, Mode m, Spot[] spots) : base(g, p, m, g.Seconds) {
      this.spots = spots; Of = spots.Length; near = new double[Of]; for (int i = 0; i < Of; i++) { var s = spots[i]; V3 at = s.P; if (g.Where == Where.Meadow) at.Z += place.Ground(at.X, at.Y); double r = s.Gold ? 0.42 : 0.65; near[i] = (r + Reach)*(r + Reach); Things.Add(new Thing { Kind = "balloon", At = new Pose(at, Quat.Identity), Size = r, Look = s.Gold ? 9 : i%6 }); }
    }
    protected override void Go() { Hint = "Fly right through them"; }
    void Choose(V3 p, bool now) { // the nearest one; it changes only when another is clearly nearer, so that the arrow doesn't jump to and fro
      int best = -1; double d = 1e9; for (int i = 0; i < Of; i++) if (!Things[i].Gone) { double l = (Things[i].At.P - p).Len; if (i == next && !now) l -= 4; if (l < d) { d = l; best = i; } } if (best == next) return;
      if (next >= 0) Things[next].Next = false; next = best; if (next >= 0) { Things[next].Next = true; Goal = names[next] ??= (spots[next].Gold ? "Golden one " : "Balloon ") + spots[next].Name; }
    }
    readonly string[] names = new string[40]; protected override bool Where_(out V3 to) { to = next >= 0 ? Things[next].At.P : V3.Zero; return next >= 0; }
    protected override void Fly(Drone d, Fc f, V3 before, double dt) {
      V3 p = d.At.P; for (int i = 0; i < Of; i++) { var t = Things[i]; if (t.Gone || !((t.At.P - p).Len2 < near[i])) continue; t.Gone = true; t.Next = false; Done++; int v = spots[i].Gold ? 30 : 10; Score += v; Won(spots[i].Gold ? "Golden +30" : "+10", "pop"); if (i == next) next = -1; wait = 0; }
      Progress = Done/(double)Of; if (Done == Of) { double left = Math.Floor(limitLeft); Score += 2*left; if (left > 0) { Bonus = S(left) + " s left +" + S(2*left); Bonuses++; } End(true, "All " + Of + " burst in " + Clock(Time) + ", " + S(Score) + " points"); return; }
      if (--wait < 0) { wait = 100; Choose(p, next < 0); if (Time > 8) Hint = ""; }
    }
    double limitLeft { get { return Math.Max(0, Info.Seconds - Time); } }
    protected override void Late() { int gold = 0; for (int i = 0; i < Of; i++) if (Things[i].Gone && spots[i].Gold) gold++; End(Score > 0, Done == 0 ? "No balloon burst" : S(Score) + " points, " + Done + " of " + Of + " balloons, " + gold + " of them golden"); }
    public int Worth(int i) { return spots[i].Gold ? 30 : 10; } public new double Yaw(int i) { return spots[i].Yaw; }
    public override Coach Player(Place p, Drone d, Fc f, double skill, int seed) { return new Hunter(this, p, d, f, skill, seed); }
  }

  // ---------- openings against the clock ----------
  class Openings : Timed {
    public static readonly string[] Names = { "Market hall, west door", "Market hall, east door", "Between the towers", "Mint yard, east arch", "Mint yard, west arch", "Under the railway, west", "Pavilion in the park", "Frame on the crane", "Building site, second floor", "Bridge three", "Under the footbridge", "Narrow alley" };
    public static readonly string[] Foundry = { "Foundry, under the bridge", "Foundry, through the press", "Foundry, east gate", "Foundry, loading door", "Foundry, under the conveyor", "Foundry, foot of the stairs", "Foundry, broken wall", "Foundry, aisle roof, south", "Foundry, roof hole, west", "Foundry, alley door", "Gallery", "Boiler house, roof hole", "Pipe in the yard", "Foundry, flue" };
    public static readonly string[] Yards = { "Container tunnel, middle", "Container gate", "Hanging container", "Passage in the west, canal side", "Playground tower", "Playground hoops", "Ruin in the Long yard, inner wall", "Ruin in the Long yard, upper east side", "Garages, wall 3", "Glass roof of the Mint yard, middle", "Arcade, along", "Warehouse bridge two", "Warehouse bridge four", "Coal bridge, north end" };
    public static readonly string[] Heights = { "Light well, top", "Light well, bottom", "Skywalk, middle", "Passage in the south, middle", "Old chapel, rose window", "Old chapel, through the roof", "Under the water tank", "Ring over the edge", "Over the skybridge", "Three rings, large", "Twisted tunnel, middle", "Open lift tower, top", "Open lift tower, foot", "Between the props, middle" };
    public const double Limit = 360, Fine = 2; readonly double[] reach; readonly bool[] done; readonly string[] goals; int wait; double sore, since = 9; public double Fines; // sore: seconds until the next touch counts; since: time since the last note
    public Openings(GameInfo g, Place p, Mode m, string[] which = null) : base(g, p, m, Limit) {
      var all = ((City)p).Gaps; foreach (string n in which ?? Names) { var x = all.Find(q => q.Name == n); if (x == null) throw new InvalidOperationException("no opening called " + n); Course.Gates.Add(x); Course.Order.Add(Course.Order.Count); } Of = Course.Gates.Count; done = new bool[Of]; reach = new double[Of]; goals = new string[Of];
      for (int i = 0; i < Of; i++) { var q = Course.Gates[i]; double r = Math.Sqrt(q.W*q.W + q.H*q.H)/2 + 1; reach[i] = r*r; goals[i] = q.Name; }
    }
    public bool Open(int i) { return !done[i]; }
    protected override void Go() { Hint = "Any order, from either side"; }
    int Nearest(V3 p, int but, int keep) { int best = -1; double d = 1e9; for (int i = 0; i < Of; i++) if (!done[i] && i != but) { double l = (Course.Gates[i].At.P - p).Len - (i == keep ? 5 : 0); if (l < d) { d = l; best = i; } } return best; }
    void Choose(V3 p) { int n = Nearest(p, -1, Target); if (n != Target) { Target = n; Then = n < 0 ? -1 : Nearest(Course.Gates[n].At.P, n, -1); } if (n >= 0 && since > 2) Goal = goals[n]; }
    protected override bool Where_(out V3 to) { to = Target >= 0 ? Course.Gates[Target].At.P : V3.Zero; return Target >= 0; }
    protected override void Fly(Drone d, Fc f, V3 before, double dt) {
      V3 p = d.At.P; since += dt; for (int i = 0; i < Of; i++) { if (done[i] || !((Course.Gates[i].At.P - p).Len2 < reach[i]) || Course.Gates[i].Pass(before, p) == 0) continue; done[i] = true; Done++; Won(goals[i], "gate"); since = 9; Target = -1; Choose(p); }
      if (d.Touching && !f.Landed && d.Ground > 0.3 && sore <= 0) { Fines += Fine; Won("Touched +2 s", "miss"); } sore = d.Touching && d.Ground > 0.3 ? 1 : sore - dt; // scraping along a wall counts once until it has been free of it for a second
      Score = Time + Fines; Progress = Done/(double)Of; if (Done == Of) { End(true, Clock(Score) + (Fines > 0 ? ", " + S(Fines) + " s of it for touching" : ", nothing touched")); return; } if (--wait < 0) { wait = 100; Choose(p); if (Time > 8) Hint = ""; }
    }
    protected override void Late() { End(false, "Time is up, " + Done + " of " + Of + " openings"); }
    public override Coach Player(Place p, Drone d, Fc f, double skill, int seed) { return new Hunter(this, p, d, f, skill, seed); }
  }

  // ---------- tricks ----------
  enum Kind { None = -1, Roll, Flip, BackFlip, Loop, Split, Half, Upside, Dive, Close, Gaps }
  // Recognises a trick by what the drone has turned about its own axes since it was last upright, counted from the level attitude, so that it doesn't matter how it was tilted before.
  class Spin {
    const double Deg = 180/Math.PI; bool away, over, rollFirst, hit; double rx, ry, t, z0, top, nose, calm, turnedBack; V3 way; public double Under; // Under: seconds upside down in free air without a break; lying on its back on a roof does not count
    public void Clear() { away = over = hit = false; Under = calm = 0; }
    static void Lean(Drone d, double up, out double x, out double y) { Quat i = d.At.R.Inv; V3 u = i*V3.UZ; double s = Math.Sqrt(u.X*u.X + u.Y*u.Y), k = s < 1e-6 ? 0 : Math.Atan2(s, up)*Deg/s; x = u.Y*k; y = -u.X*k; } // how far it is from level, about its own axes
    public Kind Step(Drone d, double dt) {
      double up = d.Up.Z; if (d.Touching) { hit = true; calm = 0.3; } else if (calm > 0) calm -= dt; else if (!away) hit = false;
      if (!away) { if (up >= 0.5) return Kind.None; away = true; over = false; t = 0; hit = calm > 0; Lean(d, up, out rx, out ry); z0 = d.At.P.Z; top = -1e9; turnedBack = 0; nose = Lessons.Exercise.Nose(d); way = new V3(d.V.X, d.V.Y, 0).Unit; }
      t += dt; rx += d.Om.X*dt*Deg; ry += d.Om.Y*dt*Deg; if (up < -0.3) { if (!over) { over = true; rollFirst = Math.Abs(rx) > Math.Abs(ry); } top = Math.Max(top, d.At.P.Z); if (calm > 0) Under = 0; turnedBack = Math.Max(turnedBack, -d.V.Dot(way)); Under += dt; } else Under = 0;
      if (up < 0.5) return Kind.None; away = false; if (!over || hit || t > 8) return Kind.None; double lx, ly; Lean(d, up, out lx, out ly); double x = rx - lx, y = ry - ly, a = Math.Abs(x), b = Math.Abs(y), all = Math.Sqrt(a*a + b*b), turned = Lessons.Exercise.Off(Lessons.Exercise.Nose(d), nose);
      if (all > 295 && all < 480 && turned < 1.4) return a > b ? Kind.Roll : y > 0 ? Kind.Flip : turnedBack > 1.5 && t > 0.7 ? Kind.Loop : Kind.BackFlip; // in a loop the flight itself goes round: at the top it flies back where it came from
      if (!rollFirst) y = ry + ly; // after the half roll at the end nose up is the other way round
      if (a > 110 && a < 250 && y < -110 && y > -250 && turned > 1.75) return rollFirst ? z0 - d.At.P.Z > 1 ? Kind.Split : Kind.None : top - z0 > 1.5 ? Kind.Half : Kind.None; return Kind.None;
    }
  }
  class Tricks : Timed {
    static readonly string[] names = { "Roll", "Flip", "Flip backward", "Loop", "Split S", "Half loop", "Upside down", "Dive", "Close", "" }; static readonly double[] worth = { 100, 100, 120, 200, 200, 250, 100, 150, 20, 150 };
    public const double Hold = 4; const int N = 80; const double Cell = 8; // the seconds a combo lives on; the city in squares: flying close pays only once in each of them, otherwise circling around one lamp would be the best trick
    readonly bool[] used = new bool[N*N]; readonly int[] count; readonly List<Gate> gaps; readonly double[] reach; readonly Spin spin = new Spin(); double hold, pot, zTop, fast, steep, metres; int cell = -1, chain, wait, under; bool paid; public int Best, Won_; public double Pot { get { return pot; } }
    public Tricks(GameInfo g, Place p, Mode m) : base(g, p, m, g.Seconds) { gaps = ((City)p).Gaps; count = new int[10 + gaps.Count]; reach = new double[gaps.Count]; for (int i = 0; i < reach.Length; i++) { double r = Math.Sqrt(gaps[i].W*gaps[i].W + gaps[i].H*gaps[i].H)/2 + 1; reach[i] = r*r; } }
    protected override void Go() { Goal = "Fly tricks, one soon after the other"; Hint = "Climb first, 10 metres are good"; }
    // what: which count it belongs to; every repeat is worth a quarter less than the time before, down to a tenth
    void Give(int what, string name, double points, bool trick) {
      double k = Math.Max(0.1, Math.Pow(0.75, count[what])); if (trick) { count[what]++; if (chain < 5) chain++; Best = Math.Max(Best, chain); Won_++; } double p = Math.Max(5, Math.Round(points*k/5)*5); int x = Math.Max(1, chain); pot += p*x; hold = Hold; Chain = chain;
      Won(name + " +" + S(p) + (x > 1 ? " x" + x : ""), trick ? "trick" : "bonus"); Goal = S(pot) + " points not safe yet"; Hint = "";
    }
    void Bank() { if (pot <= 0) return; Score += pot; if (chain > 1) Won("Combo safe +" + S(pot), "bonus"); pot = hold = 0; chain = 0; Chain = ChainLeft = 0; Goal = ""; }
    void Lose() { spin.Clear(); fast = steep = metres = 0; zTop = -1e9; if (pot > 0) { Won("Combo lost -" + S(pot), "miss"); Goal = "Start a new combo"; } pot = hold = 0; chain = 0; Chain = ChainLeft = 0; }
    public override void Fallen(Drone d, Fc f) { if (Stage == Stage.Fly) Lose(); }
    public override void Back(Drone d, out V3 at, out double yaw) { if (Stage == Stage.Fly) Lose(); base.Back(d, out at, out yaw); } // also when he gives up in the air, otherwise the button would save the points from the crash

    protected override void Fly(Drone d, Fc f, V3 before, double dt) {
      V3 p = d.At.P; if (f.Off || f.Landed || jumped) { spin.Clear(); zTop = p.Z; fast = steep = 0; under = 0; } else {
        var k = spin.Step(d, dt); if (k != Kind.None) Give((int)k, names[(int)k], worth[(int)k], true); if (spin.Under <= 0) under = 0; else if (spin.Under > under + 1) { under++; Give((int)Kind.Upside, names[(int)Kind.Upside], worth[(int)Kind.Upside], true); }
        // a dive: nose down, at least 12 m deep, faster than 9 m/s, and caught again without touching. Only to sag after a roll is none
        double v = d.V.Z; if (v > -2) { double drop = zTop - p.Z; if (fast > 9 && steep > 0.35 && drop >= 12 && d.Ground > 0.2) { double w = worth[(int)Kind.Dive] + 5*Math.Min(30, Math.Floor(drop - 12)); Give((int)Kind.Dive, "Dive " + S(drop, "0") + " m", w, true); } zTop = p.Z; fast = steep = 0; } else { fast = Math.Max(fast, -v); if (v < -4 && d.At.X.Z < -0.5 && d.Up.Z > -0.2) steep += dt; } if (d.Touching) { zTop = p.Z; fast = steep = 0; }
        for (int i = 0; i < reach.Length; i++) if ((gaps[i].At.P - p).Len2 < reach[i] && gaps[i].Pass(before, p) != 0) { Give(10 + i, "Through " + gaps[i].Name, worth[(int)Kind.Gaps], true); }
        if (--wait < 0) { wait = 9; Close(d, p); } }
      if (hold > 0) { hold -= dt; ChainLeft = Math.Max(0, hold/Hold); if (hold <= 0) Bank(); }
    }
    void Close(Drone d, V3 p) { // every tenth step: metres flown fast and close to something, in squares where that has not been done yet
      int c = Math.Clamp((int)(p.X/Cell + N/2), 0, N - 1)*N + Math.Clamp((int)(p.Y/Cell + N/2), 0, N - 1); if (c != cell) { if (paid) used[cell] = true; paid = false; cell = c; } double v = d.V.Len; if (used[c] || v < 8 || d.Touching) return;
      V3 n; if (!(d.Ground < 1.0) && !(Near(place, p, 1.2, out n) < 1.2)) return; paid = true; metres += v*0.01; if (metres < 10) return; metres -= 10; Give((int)Kind.Close, d.Ground < 1.0 ? "Low" : "Close", worth[(int)Kind.Close], false);
    }
    public override Coach Player(Place p, Drone d, Fc f, double skill, int seed) { return new Acrobat(this, p, d, f, skill, seed); }
    protected override void Late() { Bank(); End(Score > 0, Score <= 0 ? "No trick" : S(Score) + " points, " + Won_ + (Won_ == 1 ? " trick" : " tricks") + (Best > 1 ? ", best combo x" + Best : "")); }
  }
}

// ---------- the automatic pilots ----------
namespace Wash.Hunts {
  using System; using System.Collections.Generic; using System.Linq; using System.Runtime.CompilerServices;

  // A hand on the cap: late, soft, trembling a little. skill 0: careful beginner, 1: very good, as in Racer.
  abstract class Hand : Coach {
    protected readonly Place m; protected readonly Drone d; protected readonly Fc f; protected readonly Random rnd; protected readonly double skill; const double Deg = Math.PI/180; readonly double delay, lag, shake; readonly double[] want = new double[6], hand = new double[6], tremor = new double[6]; readonly double[,] late; int at; protected bool reset; V3 seen; protected double T, Rx, Ry, clock; // T: seconds in this phase; Rx, Ry: degrees turned in it
    protected Hand(Place m, Drone d, Fc f, double skill, int seed) { this.m = m; this.d = d; this.f = f; this.skill = Math.Clamp(skill, 0, 1.2); rnd = new Random(seed*7919 + 5); delay = By(0.15, 0.08); lag = By(0.07, 0.045); shake = By(0.03, 0.01); late = new double[(int)(delay*1000), 6]; seen = d.At.P; }
    protected double By(double a, double b) { return a + (b - a)*skill; } protected abstract Challenge Task { get; } protected abstract void Think(double[] c, double dt);
    public override void Act(double dt) {
      Array.Clear(want, 0, 6); reset = (d.At.P - seen).Len > 0.3; seen = d.At.P; if (reset) { Array.Clear(late, 0, late.Length); Array.Clear(hand, 0, 6); } if (Task.Stage == Stage.Fly && !f.Off) { clock += dt; T += dt; Rx += d.Om.X*dt/Deg; Ry += d.Om.Y*dt/Deg; Think(want, dt); } else if (Task.Stage == Stage.Done && !f.Landed && !f.Off) Vel(want, V3.Zero, Lessons.Exercise.Nose(d));
      int n = late.GetLength(0); for (int i = 0; i < 6; i++) { double w = late[at, i]; late[at, i] = Math.Clamp(want[i], -1, 1); hand[i] += (w - hand[i])*(1 - Math.Exp(-dt/lag)); tremor[i] += -tremor[i]*dt/0.12 + shake*Math.Sqrt(2*dt/0.12)*World.Normal(rnd); bool idle = Task.Stage == Stage.Count || f.Landed && Math.Abs(hand[i]) < 0.01; f.Cap[i] = idle ? 0 : Math.Clamp(hand[i] + (Math.Abs(hand[i]) > 0.01 ? tremor[i]*(0.4 + Math.Abs(hand[i])) : 0), -1, 1); } at = (at + 1)%n;
    }
    protected double Late { get { return delay + lag; } }
    // cap for a wanted speed and direction of the nose; as Tutor.Vel, a little stronger for quick pilots
    protected void Vel(double[] c, V3 v, double yaw) {
      double head = Fc.Yaw(d.At.R), e = Math.IEEERemainder(yaw - head, 2*Math.PI), most = By(6, 17); Quat face = Quat.Axis(V3.UZ, head);
      if (f.Mode == Mode.Angle) { V3 h = face.Inv*v, s = face.Inv*d.V; c[1] = h.X/f.MaxSpeed/(h.X < 0 ? 0.35 : 1); double lean = -Math.Atan(Math.Clamp((h.Y - s.Y)*1.6, -8, 8)/Spec.G)/(f.MaxTilt*Deg); c[4] = Math.Abs(lean) < 0.05 && Math.Abs(h.Y) < 0.6 ? 0 : lean; c[5] = Math.Clamp(-Math.Clamp(e*2.2, -2.6, 2.6)/(240*Deg), -0.8, 0.8); if (f.Hold) Push(c, Spec.Mass/4*(Spec.G + Math.Clamp((v.Z - d.V.Z)*2.6, -4, 5))); else c[2] = Math.Clamp(v.Z*0.10 + (v.Z - d.V.Z)*0.06, -0.5, 0.5); return; }
      V3 acc = v - d.V, flat = new V3(acc.X*1.8, acc.Y*1.8, 0); if (flat.Len > most) flat = flat.Unit*most; V3 force = flat + new V3(d.V.X, d.V.Y, 0)*(0.12 + 0.012*d.V.Len) + V3.UZ*(Spec.G + Math.Clamp(acc.Z*2.6, -6, 12)); V3 z = face.Inv*force.Unit, roll = V3.UZ.Cross(z); double q = roll.Len; roll = q < 1e-9 ? V3.Zero : roll*(Math.Atan2(q, z.Z)/q); double k = f.MaxRate*Deg;
      V3 w = (d.At.R.Inv*face*Quat.Exp(roll)).Unit.Log*4.2 + d.At.R.Inv*V3.UZ*Math.Clamp(e*2.0, -3, 3) - new V3(d.Om.X, d.Om.Y, 0)*0.14; if (w.Len > 8) w = w.Unit*8; { double turn = -d.Om.Z*Late; w = new V3(w.X*Math.Cos(turn) - w.Y*Math.Sin(turn), w.X*Math.Sin(turn) + w.Y*Math.Cos(turn), w.Z); } /* when the hand arrives the drone has turned on */ c[4] = w.X/k; c[3] = w.Y/k; c[5] = -w.Z/(f.MaxYaw*Deg); Push(c, Math.Max(0, force.Dot(d.Up))*Spec.Mass/4);
    }
    protected void Push(double[] c, double perMotor) { double t = (Spec.Duty(perMotor, d.Volt) - Spec.IdleDuty)/(1 - Spec.IdleDuty); c[2] = f.Hold ? (t - f.Level)*5 : t > f.Hover ? Fc.Unsoft((t - f.Hover)/(1 - f.Hover)) : (t - f.Hover)/f.Hover; }
    protected double Rate(double deg) { return Math.Clamp(deg/f.MaxRate, -1, 1); } // cap for a turn rate
    protected void Round(double[] c, double rate, double more = 0) { rate = Math.Min(rate, 80 + T*600); c[3] = Rate(-rate); Push(c, Math.Max(0, d.V.Len*rate*Deg + Spec.G*d.Up.Z + more)*Spec.Mass/4); } // part of a loop
    protected void Lift(double[] c) { c[2] = f.Hold ? 0.5 : 0.42; }
  }

  // Ways through the place around everything solid, on a grid of 2 m
  class Air {
    const double C = 2, Room = 1.0; readonly Place w; readonly int nx, nz; readonly double x0, z0; readonly byte[] state; readonly float[] cost; readonly int[] from, stamp; int run; static readonly ConditionalWeakTable<Place, Air> all = new ConditionalWeakTable<Place, Air>();
    public static Air Of(Place p) { lock (all) return all.GetValue(p, q => new Air(q)); }
    Air(Place p) { w = p; bool city = p.Where == Where.City; x0 = city ? -190 : -112; nx = (int)(-2*x0/C) + 1; z0 = city ? -2 : -5; nz = city ? 32 : 20; int n = nx*nx*nz; state = new byte[n]; cost = new float[n]; from = new int[n]; stamp = new int[n]; }
    V3 At(int i) { return new V3(x0 + i/nz/nx*C, x0 + i/nz%nx*C, z0 + i%nz*C); }
    bool Good(V3 p, double room) { if (p.Z - w.Ground(p.X, p.Y) < room || w.Wet(p) || w.Ground(p.X, p.Y) < -3.5 && w.Where == Where.City && p.Z < -2.6) return false; V3 n; if (Close(p, room, out n) < room) return false; foreach (var g in w.GreenAt(p)) if ((g.P - p).Len < g.R + 0.4) return false; return true; }
    public double Close(V3 p, double far, out V3 n) { double best = far; n = V3.UZ; V3 e; for (int k = 0; k < 5; k++) { V3 c = new V3(p.X + (k == 1 ? 1.2 : k == 2 ? -1.2 : 0), p.Y + (k == 3 ? 1.2 : k == 4 ? -1.2 : 0), 0); var l = w.SolidsAt(c); if (k > 0 && ReferenceEquals(l, w.SolidsAt(p))) continue; foreach (var s in l) { if (p.X < s.Lo.X - best || p.X > s.Hi.X + best || p.Y < s.Lo.Y - best || p.Y > s.Hi.Y + best || p.Z < s.Lo.Z - best || p.Z > s.Hi.Z + best) continue; double a = s.Dist(p, out e); if (a < best) { best = a; n = e; } } } return best; }
    bool Good(int i) { if (state[i] == 0) state[i] = (byte)(Good(At(i), Room) ? 1 : 2); return state[i] == 1; }
    public bool Sight(V3 a, V3 b, double room) { double l = (b - a).Len; int n = (int)(l/0.5) + 1; for (int i = 0; i <= n; i++) if (!Good(V3.Lerp(a, b, i/(double)n), room)) return false; return true; }
    int Node(V3 p) { int a = (int)Math.Round((p.X - x0)/C), b = (int)Math.Round((p.Y - x0)/C), c = (int)Math.Round((p.Z - z0)/C), best = -1; double d = 1e9; for (int r = 1; r <= 4 && best < 0; r++) for (int i = a - r; i <= a + r; i++) for (int j = b - r; j <= b + r; j++) for (int k = c - r; k <= c + r; k++) { if (i < 0 || j < 0 || k < 0 || i >= nx || j >= nx || k >= nz) continue; int q = (i*nx + j)*nz + k; if (!Good(q)) continue; V3 e = At(q); double l = (e - p).Len; if (l < d && Sight(p, e, 0.3)) { d = l; best = q; } } return best; }
    // points from a to b, both included; null when there is no way
    public List<V3> Way(V3 a, V3 b) {
      a.Z = Math.Max(a.Z, w.Ground(a.X, a.Y) + 1.1); if (Sight(a, b, 0.8)) return new List<V3> { a, b }; int s = Node(a), e = Node(b); if (s < 0 || e < 0) return null; run++; var open = new PriorityQueue<int, double>(); cost[s] = 0; stamp[s] = run; from[s] = -1; V3 goal = At(e); open.Enqueue(s, 0); int steps = 0;
      while (open.Count > 0) { int q = open.Dequeue(); if (q == e) break; if (steps++ > 400000) return null; int k = q%nz, j = q/nz%nx, i = q/nz/nx; for (int x = -1; x <= 1; x++) for (int y = -1; y <= 1; y++) for (int z = -1; z <= 1; z++) { int I = i + x, J = j + y, K = k + z; if (I < 0 || J < 0 || K < 0 || I >= nx || J >= nx || K >= nz) continue; int o = (I*nx + J)*nz + K; if (o == q || !Good(o)) continue; float g = cost[q] + (float)Math.Sqrt(x*x + y*y + z*z*1.7); if (stamp[o] == run && cost[o] <= g || x*x + y*y + z*z > 1 && !Good((At(q) + At(o))*0.5, 0.75)) continue; /* a slanting step could go through a thin roof */ stamp[o] = run; cost[o] = g; from[o] = q; open.Enqueue(o, g + 1.15*(At(o) - goal).Len/C); } }
      if (stamp[e] != run) return null; var raw = new List<V3> { b }; for (int q = e; q >= 0; q = from[q]) raw.Add(At(q)); raw.Add(a); raw.Reverse(); var way = new List<V3> { a }; int at = 0; while (at < raw.Count - 1) { int to = Math.Min(raw.Count - 1, at + 40); while (to > at + 1 && !Sight(raw[at], raw[to], 0.85)) to--; way.Add(raw[to]); at = to; } return way; // pulled tight
    }
  }

  // flies to balloons and openings
  class Hunter : Hand {
    readonly Timed g; readonly Air air; readonly List<V3> way = new List<V3>(); int seg, done, goal = -1, mark; /* mark: place of the goal in the way */ double pause, still, best, wait, climb, rest; /* climb: gets away from something it is stuck at; rest: until it may think of a new way again */ readonly HashSet<int> skip = new HashSet<int>(); public int Lost; protected override Challenge Task { get { return g; } } readonly Gate[] gate; readonly V3[] spot; List<int> tour;
    public Hunter(Timed g, Place m, Drone d, Fc f, double skill, int seed) : base(m, d, f, skill, seed) {
      this.g = g; air = Air.Of(m); if (g is Openings o) { gate = o.Course.Gates.ToArray(); spot = gate.Select(x => x.At.P).ToArray(); } else { spot = g.Things.Select(t => t.At.P).ToArray(); var gaps = (m as City)?.Gaps; var b = g as Balloons; gate = spot.Select((p, i) => b == null || double.IsNaN(b.Yaw(i)) ? gaps?.Find(x => (x.At.P - p).Len < 1.2) : new Gate { At = new Pose(p, Quat.Axis(V3.UZ, b.Yaw(i))) }).ToArray(); }
      if (g is Openings && skill > 0.45) tour = Tour(d.At.P); wait = By(0.45, 0.2);
    }
    bool Left(int i) { return g is Openings o ? o.Open(i) : !g.Things[i].Gone; }
    // a pilot who knows the place has a good order in mind
    List<int> Tour(V3 at) { var t = new List<int>(); V3 p = at; while (t.Count < spot.Length) { int b = -1; for (int i = 0; i < spot.Length; i++) if (!t.Contains(i) && (b < 0 || (spot[i] - p).Len < (spot[b] - p).Len)) b = i; t.Add(b); p = spot[b]; } Func<double> len = () => { double s = (spot[t[0]] - at).Len; for (int i = 1; i < t.Count; i++) s += (spot[t[i]] - spot[t[i-1]]).Len; return s; }; double now = len(); for (bool more = true; more;) { more = false; for (int i = 0; i < t.Count; i++) for (int j = i + 1; j < t.Count; j++) { t.Reverse(i, j - i + 1); double l = len(); if (l < now - 1e-6) { now = l; more = true; } else t.Reverse(i, j - i + 1); } } return t; }
    int Choose(V3 p, int but) {
      if (tour != null) { foreach (int i in tour) if (i != but && Left(i) && !skip.Contains(i)) return i; }
      int b = -1; double least = 1e9; for (int i = 0; i < spot.Length; i++) { if (!Left(i) || i == but || skip.Contains(i)) continue; double l = (spot[i] - p).Len + Math.Abs(spot[i].Z - p.Z)*0.5; if (g is Balloons q && q.Worth(i) > 10) l = skill < 0.35 ? l*1.6 + 25 : l/By(1.0, 1.9); if (l < least) { least = l; b = i; } } return b;
    }
    // the way to one of them and through it; the last point lies behind it
    bool Lead(V3 a, int i, List<V3> to) {
      var q = gate[i]; if (q == null) { var w = air.Way(a, spot[i]); if (w == null) return false; to.AddRange(w); return true; } List<V3> best = null; double least = 1e9;
      foreach (int s in new[] { -1, 1 }) { double far = 3, more = far; while (more < By(3, 7) && air.Sight(q.At.P + q.At.X*(far*s), q.At.P + q.At.X*((more + 1)*s), 0.9)) more += 1; V3 x = q.At.P + q.At.X*(more*s), y = q.At.P - q.At.X*(far*s); var w = air.Way(a, x); if (w == null) continue; double l = 0; for (int k = 1; k < w.Count; k++) l += (w[k] - w[k-1]).Len; V3 come = w.Count > 1 ? (w[^1] - w[^2]).Unit : V3.Zero; l += 6*(1 - come.Dot((y - x).Unit)); if (l < least) { least = l; best = w; best.Add(q.At.P); best.Add(y); } } if (best == null) return false; to.AddRange(best); return true;
    }
    void Plan() {
      rest = 0.4; way.Clear(); seg = 0; best = 1e9; still = 0; for (int t = 0; t < 4; t++) { goal = Choose(d.At.P, -1); if (goal < 0) { if (skip.Count == 0) return; skip.Clear(); continue; } if (Lead(d.At.P, goal, way)) break; way.Clear(); skip.Add(goal); Lost++; } if (way.Count == 0) return;
      int next = Choose(way[^1], goal); if (next >= 0) Lead(way[^1], next, way); else if (g is not Openings && way.Count > 1) { V3 on = (way[^1] - way[^2]).Unit; double far = 5; while (far > 1 && !air.Sight(way[^1], way[^1] + on*far, 0.8)) far -= 1; if (far > 1) way.Add(way[^1] + on*far); } /* nothing after it: through it and on, not up to it */ for (int i = way.Count - 1; i > 0; i--) if ((way[i] - way[i-1]).Len < 0.3) way.RemoveAt(i); mark = 0; for (int i = 1; i < way.Count; i++) if ((way[i] - spot[goal]).Len < (way[mark] - spot[goal]).Len - 0.01) mark = i;
    }
    protected override void Think(double[] c, double dt) {
      if (clock < wait) return; if (f.Landed) { Lift(c); return; } rest -= dt; if (climb > 0) { climb -= dt; V3 n; double q = air.Close(d.At.P, 1, out n); Vel(c, V3.UZ*(n.Z < -0.5 ? -2 : 2.5) + (q < 1 ? n*1.5 : V3.Zero), Lessons.Exercise.Nose(d)); if (climb <= 0) Plan(); return; }
      if (reset || g.Done != done || way.Count == 0 && rest < 0) { if (g.Done != done) pause = By(1.3, 0.12)*(0.6 + 0.8*rnd.NextDouble()); done = g.Done; if (goal < 0 || way.Count == 0 || reset || !Left(goal)) Plan(); } if (way.Count < 2) { Vel(c, V3.Zero, Lessons.Exercise.Nose(d)); return; }
      bool angle = f.Mode == Mode.Angle; double top = By(6.5, angle ? 14 : 18), side = By(4.5, angle ? 9 : 17), stop = By(3, angle ? 6 : 10), tau = Late + 0.08; V3 p = d.At.P + d.V*tau; if (pause > 0) { pause -= dt; top *= By(0.35, 0.8); } // looks for the next one
      while (seg < way.Count - 2) { V3 a = way[seg], b = way[seg+1], e = b - a; double l = e.Len; if (seg + 1 == mark && Left(goal) ? (d.At.P - a).Dot(e)/l > l + 0.1 : (p - a).Dot(e)/l > l - Math.Min(l*0.3, 0.10*d.V.Len + 0.3)) seg++; else break; } { V3 a = way[seg], b = way[seg+1], e = (b - a).Unit; double along = Math.Clamp((p - a).Dot(e), 0, (b - a).Len), rest = (b - a).Len - along; V3 on = a + e*along, off = on - p; double v = top; V3 dir = e;
        double s = rest; for (int i = seg + 1; i < way.Count && s < 60; i++) { double corner = 1.5; if (i + 1 < way.Count) { V3 u = (way[i] - way[i-1]).Unit, w = (way[i+1] - way[i]).Unit; double half = Math.Acos(Math.Clamp(u.Dot(w), -1, 1))/2; corner = half < 0.06 ? 99 : Math.Sqrt(side*By(0.6, 0.8)/(1/Math.Max(0.05, Math.Cos(half)) - 1)); } v = Math.Min(v, Math.Sqrt(corner*corner + 2*stop*Math.Max(0, s - d.V.Len*tau*0.5))); if (i + 1 < way.Count) s += (way[i+1] - way[i]).Len; }
        if (seg + 1 == mark && goal >= 0 && rest < 7) { if (gate[goal] != null) v = Math.Min(v, By(4.5, 9)); if (rest > 0.4) { dir = (spot[goal] - p).Unit; off = off*0.4; } } // the last metres: straight at it, slower where it is tight
        v = Math.Max(1.2, v); if (e.Z < -0.3) v = Math.Min(v, By(3, 7)/-e.Z); if (off.Len > 0.7) v = Math.Max(1.5, v*Math.Clamp(1.35 - off.Len*0.4, 0.3, 1)); V3 wish = dir*v + (off.Len > 3 ? off.Unit*3 : off)*By(1.8, 3.0); V3 n; double near = air.Close(d.At.P, 0.8, out n); if (near < 0.8) wish += n*(3*(0.8 - near)); double low = d.Ground - 0.8; if (low < 0) wish.Z = Math.Max(wish.Z, -low*3);
        V3 look = way[Math.Min(way.Count - 1, seg + 1)] - d.At.P; if (rest < v*0.35 && seg + 2 < way.Count) look = way[seg+2] - way[seg+1]; double yaw = look.X*look.X + look.Y*look.Y > 1.5 ? Math.Atan2(look.Y, look.X) : Lessons.Exercise.Nose(d); if (Lessons.Exercise.Off(yaw, Fc.Yaw(d.At.R)) > (angle ? 0.9 : 1.2)) /* turns first */ wish = new V3(wish.X*0.3, wish.Y*0.3, wish.Z); Vel(c, wish, yaw);
        double away = goal >= 0 ? (spot[goal] - d.At.P).Len : 0; double togo = rest; for (int i = seg + 1; i + 1 < way.Count; i++) togo += (way[i+1] - way[i]).Len; if (togo < best - 0.5) { best = togo; still = 0; } else still += dt; if (still > 2.5 || off.Len > 6 || seg >= way.Count - 2 && rest < 0.5 || goal >= 0 && !Left(goal) || goal >= 0 && seg > mark && away > 1.5) { if (rest > 0) { } else if (still > 2.5) { if (++Lost%3 == 2 && goal >= 0) skip.Add(goal); climb = 1.0; still = 0; } else Plan(); } }
    }
  }

  // flies tricks: along the line over the roofs from the towers to the west and back, one figure after the other. A beginner takes his time in between and sometimes spoils one
  class Acrobat : Hand {
    readonly Tricks g; protected override Challenge Task { get { return g; } } int phase, step; double pause, dir = 1; bool spoilt; readonly double high; readonly int[] list; const double Deg = Math.PI/180;
    // the figures as in Kind; 20: through the market hall and between the towers
    static readonly int[] first = { 0, 1, 0, 2, 3, 7, 0, 1, 3, 4, 1, 0, 3 }, good = { 20, 5, 0, 3, 4, 1, 5, 2, 7, 5, 0, 4, 3, 1, 5, 4, 2, 0, 7 };
    public Acrobat(Tricks g, Place m, Drone d, Fc f, double skill, int seed) : base(m, d, f, skill, seed) { this.g = g; high = 27; list = skill < 0.45 ? first : good; pause = 0.3; }
    void Next() { phase++; T = Rx = Ry = 0; } void Fresh() { phase = 0; T = Rx = Ry = 0; step++; pause = By(3.2, 0.12)*(0.6 + 0.8*rnd.NextDouble()); spoilt = rnd.NextDouble() < By(0.22, 0.02); }
    protected override void Think(double[] c, double dt) {
      if (clock < 0.4) return; if (f.Landed) { Lift(c); return; } if (reset) { phase = 0; T = 0; pause = By(2, 0.5); } int k = list[step%list.Length]; V3 p = d.At.P; double nose = Lessons.Exercise.Nose(d); bool run = k >= 3 && k <= 5; double z = k == 5 ? high - 3 : k == 7 ? high + 8 : high;
      if (k == 20) { if (T > 14 || p.X > 150) { Fresh(); return; } Vel(c, new V3(p.Z < 1.3 && p.X < 15 ? 3 : By(7, 16), -p.Y*1.5, (3 - p.Z)*1.6), 0); return; } // the line y = 0 through four openings
      if (phase == 0) { // to the line, with the speed and the height the figure needs
        double wild = d.Up.Z < 0.6 ? 0 : 1; if (d.Om.Len < 3 && T > 0.15) { if (p.X > 20) dir = -1; else if (p.X < -110) dir = 1; else if (T < 0.3) dir = Math.Cos(nose) >= 0 ? 1 : -1; } double yaw = dir > 0 ? 0 : Math.PI, v = !run ? k == 7 ? 3 : 6 : k == 4 ? 7 : 14, vz = Math.Clamp((z - p.Z)*1.4, -5, By(4, 9)); if (p.Z < 19 && p.X > -45 == false) v = Math.Min(v, 2); if (p.Z < 19 && p.X > 25) v = Math.Min(v, 1);
        Vel(c, new V3(dir*v*wild, Math.Clamp(-p.Y*0.8, -4, 4), vz), yaw); pause -= dt; bool ready = pause < 0 && d.Up.Z > 0.75 && Lessons.Exercise.Off(nose, yaw) < 0.35 && p.Z > (k == 5 ? 17 : 21.5) && (!run || d.V.X*dir > v*0.82) && Math.Abs(p.Y) < 9; if (ready) Next(); return; }
      double most = spoilt ? 170 : 292; switch (k) {
        case 0: case 1: case 2: { int a = k == 0 ? 4 : 3, s = k == 2 ? -1 : 1; if (phase == 1) { c[2] = 0.5; if (T > 0.28) Next(); return; } if (phase == 2) { c[a] = Rate(By(380, 540))*s; c[2] = -0.3; if ((k == 0 ? Rx : Ry*s) > most) Next(); return; } break; }
        case 3: if (phase == 1) { Round(c, Ry > -152 ? 135 : 330, Ry < -230 ? 15 : 0); if (Ry < (spoilt ? -210 : -318)) Next(); if (T > 5) Fresh(); return; } break;
        case 4: if (phase == 1) { c[4] = Rate(420); c[2] = -0.2; if (Rx > (spoilt ? 60 : 125)) Next(); return; } if (phase == 2) { c[2] = -0.35; if (T > 0.10) { c[3] = Rate(-280); c[4] = Rate(-150*d.At.Y.Z*Math.Sign(d.Up.Z)); } if (Ry < -130 || T > 2) { dir = -dir; Fresh(); } return; } break;
        case 5: if (phase == 1) { Round(c, 175); if (Ry < -150) Next(); if (T > 4) Fresh(); return; } if (phase == 2) { c[2] = -0.2; if (T > 0.10) c[4] = Rate(430); if (Rx > (spoilt ? 40 : 128) || T > 2) { dir = -dir; Fresh(); } return; } break;
        case 7: if (phase == 1) { double fall = -d.V.Z, up = p.Z - (m.Where == Where.City && Math.Abs(p.X + 85) < 30 ? 0.15 : p.X < -45 || p.X > 25 ? 21 : 0.15); Quat to = Quat.Axis(V3.UZ, dir > 0 ? 0 : Math.PI)*Quat.Axis(V3.UY, 1.25); V3 e = (d.At.R.Inv*to).Unit.Log*4.5; c[4] = e.X/(f.MaxRate*Deg); c[3] = Math.Clamp(e.Y/(f.MaxRate*Deg), -0.45, 0.45); c[5] = -e.Z/(f.MaxYaw*Deg); c[2] = -0.8; if (up < fall*fall/(2*By(16, 24)) + fall*By(0.45, 0.25) + By(5, 2.5) || T > 2.4) Next(); return; } break;
      }
      Fresh();
    }
  }
}
