// The games in the old foundry (Works.cs): sparks that must be put out in time, a drone to fly behind, and its openings against the clock (Openings in GamesHunt.cs).
namespace Wash {
  using System.Collections.Generic; using Wash.Forge; using Wash.Hunts;
  public static partial class Games {
    public static byte[] Flights;                                                                                                 // game/rivals.bin; Main and the tests set it. The leader's flight is in there under its own name
    static partial void Forge(List<GameInfo> to) {
      to.Add(Circuit.About()); to.Add(Leader.About());
      var c = new GameInfo { Id = "foundrygaps", Name = "Foundry gaps", Level = 4, Unit = "s", Bronze = 220, Silver = 120, Gold = 85,
        Text = "Fourteen openings of the old foundry: doors, the press, both roofs, the gallery, the flue, a pipe. All of them in any order and from either side, as quickly as you can. Touching something costs 2 seconds." };
      c.Make = (p, m) => new Openings(c, p, m, Openings.Foundry) { Start = new V3(126, -170, 0) }; to.Add(c);
    }
  }
}
namespace Wash.Forge {
  using System; using System.Collections.Generic; using System.Globalization; using System.Linq; using Wash.Hunts; using Wash.Jobs;

  // ---------- 1. short circuit ----------
  class Circuit : Timed {
    public class Fuse { public V3 P; public string Name; public int Level; } static Fuse F(double x, double y, double z, int level, string name) { return new Fuse { P = new V3(x, y, z), Level = level, Name = name }; } // Level: 0 from the beginning, 1 after a few, 2 later
    public static readonly Fuse[] Places = {
      F(142, -170.3, 2.6, 0, "in the hall"), F(166, -170, 2.1, 0, "under the bridge"), F(188.6, -170, 2.3, 0, "outside the east gate"), F(182, -189.5, 2.4, 0, "on the loading ramp"), F(166, -150.6, 2.2, 0, "at the alley door"), F(168.5, -138.5, 2.8, 0, "in the boiler house"), F(146.3, -139, 3.0, 0, "under the pipe bridge"), F(117, -170, 3.0, 0, "outside the west gate"),
      F(177.8, -170, 2.0, 1, "in the press"), F(158, -175.2, 1.75, 1, "under the conveyor"), F(146, -171, 12.0, 1, "over the crane"), F(150, -181.6, 6.3, 1, "on the upper floor"), F(158, -163.6, 2.3, 1, "behind the tank"), F(137.2, -131.6, 1.7, 1, "in the pipe"), F(129.8, -182, 1.8, 1, "at the foot of the stairs"),
      F(172, -151.6, 10.2, 2, "in the gallery"), F(177.2, -138.4, 3.5, 2, "between the boilers"), F(134, -153.4, 1.6, 2, "in the flue"), F(130.5, -182, 9.9, 2, "at the door to the roof"), F(165.2, -138.2, 14.8, 2, "in the roof of the boiler house"), F(142, -166.6, 15.4, 2, "in the hole of the roof") };
    // metres to fly from each to each of those before it, as tests/forge measures them (-- ways)
    static readonly double[] ways = { 24, 46.6, 22.6, 49.6, 26.8, 23.1, 33.1, 19.4, 31.6, 43.9, 45.5, 31.8, 44, 56.3, 12.4, 35.9, 41.5, 54.7, 65.9, 23.5, 22.2, 25, 49, 71.6, 74.6, 56.8, 70.6, 47.7, 35.8, 11.8, 10.8, 22.2, 24.4, 38.2, 47.6, 60.8, 17, 9.5, 33.7, 33.4, 26.1, 39.9, 44.1, 41.9, 21.1, 12, 22.3, 46, 44.4, 32.7, 43.1, 35.2, 31.4, 33.9, 17.6, 14.5, 21.2, 42, 38.5, 36.1, 50.4, 47.7, 36.5, 32.9, 14.5, 14.7, 17.3, 10.2, 31.6, 36.6, 16, 29.7, 34, 41.5, 20.8, 14.7, 17.1, 21.2, 49.8, 54.1, 66.7, 78.6, 36.7, 32.1, 14.3, 47.6, 59, 60.9, 49.1, 61, 51.1, 16.9, 38.6, 61.1, 60.3, 49.2, 63, 51.2, 22.3, 50.3, 33.1, 22.9, 21.9, 33.8, 63.4, 39.8, 24.4, 29.8, 43, 11.2, 17.6, 30.5, 62.7, 24.2, 31.3, 35, 40.5, 25.3, 44, 56.8, 50.8, 37, 36.6, 59.6, 19.7, 19.4, 39.1, 74.6, 41.9, 43.9, 50.4, 54.3, 34, 47.5, 67.7, 19.5, 19.1, 38.1, 60.4, 63, 39.8, 53.6, 35.4, 28.1, 49, 33.1, 24.8, 33.6, 28.1, 49.4, 29.7, 44.3, 58, 24.8, 39.8, 65, 55, 53.3, 63.8, 54.7, 35.3, 51.4, 33.7, 21.2, 20.7, 37.8, 67.1, 13.7, 55, 71.5, 41.1, 45.4, 39.6, 45.9, 58.7, 19.7, 12.4, 22.5, 64.8, 41.2, 46.1, 39.6, 50.6, 36.1, 32.8, 62.1, 17, 22.1, 47.3, 60.1, 13.3, 28, 50.9, 50.8, 34, 43.9, 32.3, 29.3, 39.6, 23.2, 6.8, 21.4, 21.1, 45.9, 26.1, 34.8, 50.9, 22.4, 23.5, 37.8 }; public static double Way(int i, int j) { if (i == j) return 0; if (i < j) (i, j) = (j, i); int k = i*(i - 1)/2 + j; return k < ways.Length ? ways[k] : (Places[i].P - Places[j].P).Len*1.5; }
    public static GameInfo About() { return new GameInfo { Id = "fuse", Name = "Short circuit", Level = 3, Points = true, Unit = "fuses", Bronze = 5, Silver = 10, Gold = 16, Make = (w, m) => new Circuit(About(), w, m),
      Text = "The old wiring of the foundry is sparking. Fly through the sparks before the ring around them closes; the next ones light up elsewhere, with a little less time. The third fuse that burns through ends the game." }; }
    public const double Reach = 0.85, Size = 0.55; public const int Lives = 3; readonly Random rnd; readonly List<int> last = new List<int>(); public int Now { get; private set; } = -1; int at, lit, second; double burn, whole, since; public int Lost { get; private set; }
    public Circuit(GameInfo g, Place p, Mode m, int seed = 0) : base(g, p, m, 1200) { rnd = seed == 0 ? new Random() : new Random(seed); Start = new V3(126, -170, 0); for (int i = 0; i < Places.Length; i++) Things.Add(new Thing { Kind = "fuse", At = new Pose(Places[i].P, Quat.Identity), Size = Size, Look = i, Gone = true }); }
    protected override void Go() { Hint = "Fly right through the sparks"; Light(0, 9); }
    void Light(int i, double time) { Now = i; lit++; burn = whole = Left = time; second = 4; last.Add(i); if (last.Count > 5) last.RemoveAt(0); var t = Things[i]; t.Gone = false; t.Next = true; t.Fill = 0; Goal = names[i] ??= "Sparks " + Places[i].Name; }
    static readonly string[] names = new string[Places.Length];
    // how quick one has to be for number n (from 1): metres per second on the shortest way, and the seconds to look round first
    public static double Speed(int n) { return Math.Min(15, 3.8*Math.Pow(1.05, n)); } public static double Look(int n) { return Math.Max(1.1, 3.0 - 0.08*n); }
    void Next(int from, double more) {
      double most = Math.Min(95, 34 + 4*lit); var l = new List<int>(); for (int k = 0; k < 2 && l.Count == 0; k++) for (int i = 0; i < Places.Length; i++) { double w = Way(from, i); if (Places[i].Level <= (lit < 4 ? 0 : lit < 10 ? 1 : 2) && !last.Contains(i) && w > 12 && (k == 1 || w < most)) l.Add(i); } int next = l[rnd.Next(l.Count)]; Light(next, Way(from, next)/Speed(lit) + Look(lit) + more);
    }
    void Out() { Things[Now].Gone = true; Things[Now].Next = false; } protected override bool Where_(out V3 to) { to = Now >= 0 ? Places[Now].P : V3.Zero; return Now >= 0; }
    protected override void Fly(Drone d, Fc f, V3 before, double dt) {
      burn -= dt; since += dt; Left = Math.Max(0, burn); var t = Things[Now]; t.Fill = Math.Clamp(1 - burn/whole, 0, 1); int s = (int)Math.Ceiling(burn); if (s < second && s > 0) { second = s; News.Enqueue("tick"); } if (Time > 12) Hint = "";
      if ((t.At.P - d.At.P).Len2 < Reach*Reach) { Out(); at = Now; Done++; Score++; Won(burn > whole*0.4 ? "Out, quick" : burn < 1 ? "Out, just in time" : "Out", "zap"); Next(at, 0); return; }
      if (burn > 0) return; t.Fill = 1; Out(); Lost++; int left = Lives - Lost; Won(left == 0 ? "Burnt through" : left == 1 ? "Burnt through, the next one ends it" : "Burnt through, " + left + " to go", "miss"); if (left == 0) { End(Score > 0, Score == 0 ? "No fuse put out" : S(Score) + (Score == 1 ? " fuse" : " fuses") + " put out in " + Clock(Time)); return; } Next(Now, 2.5);
    }
    protected override void Late() { End(Score > 0, S(Score) + " fuses put out"); }
    public override Coach Player(Place p, Drone d, Fc f, double skill, int seed) { return new Hunter(this, p, d, f, skill, seed); }
  }

  // ---------- 2. follow the leader ----------
  // The leader is a recorded flight of the automatic pilot (tests/race, --leader). It has no weight and nothing to hit, and it looks back: it waits for somebody far behind and hurries when he is close.
  class Leader : Job {
    public const double NearM = 5, FarM = 14, Cone = 50, Bump = 0.30; readonly Flight line; readonly double[] way; readonly Thing it; double at, rate = 0.8, take, lost = 9, hit = -9, told, away; public double Shot { get; private set; } public double Rate { get { return rate; } }
    public static GameInfo About() { return new GameInfo { Id = "leader", Name = "Follow the leader", Level = 3, Points = true, Unit = "points", Bronze = 120, Silver = 240, Gold = 340, Make = (w, m) => new Leader(About(), w, m),
      Text = "A drone shows you a line through the old foundry. Stay close behind: every metre counts while you see it, fully below 5 m, up to double in a long chase. It waits when you fall back and hurries when you are close." }; }
    public Leader(GameInfo i, Place w, Mode m) : base(i, w, m) {
      line = Flight.Read(Games.Flights, "leader").FirstOrDefault() ?? throw new InvalidOperationException("the flight of the leader is missing"); way = new double[line.Path.Count]; for (int k = 1; k < way.Length; k++) way[k] = way[k-1] + (line.Path[k].P - line.Path[k-1].P).Len; Guide = line; Start = new V3(126, -170, 0); Hint = "Take off, it waits for you"; Things.Add(it = new Thing { Kind = "leader", Size = 0.34, Next = true, At = line.At(0) }); Metres = Along(line.Time);
    }
    public readonly double Metres; double Along(double t) { double k = Math.Clamp(t/Flight.Dt, 0, way.Length - 1.001); int i = (int)k; return way[i] + (way[i+1] - way[i])*(k - i); }
    double When(double s) { int a = 0, b = way.Length - 1; while (b - a > 1) { int c = (a + b)/2; if (way[c] > s) b = c; else a = c; } double l = way[b] - way[a]; return (a + (l < 1e-6 ? 0 : Math.Clamp((s - way[a])/l, 0, 1)))*Flight.Dt; }
    public V3 Spot(double back, out V3 dir) { double s = Math.Max(0.5, Along(at) - back); V3 p = line.At(When(s)).P; dir = (line.At(When(s + 0.6)).P - line.At(When(s - 0.4)).P).Unit; return p; } // on its line, so many metres behind it
    protected override void Go() { Goal = "Follow the leader"; }
    protected override void Roll(double dt) { if (away > 0 && at < line.Path.Count*Flight.Dt) at += rate*dt; GuideAt = at; it.At = line.At(at); }
    protected override void Play(Drone d, Fc f, double dt) {
      if (away > 0) away += dt; else if (Time > 0.6 && !f.Landed && d.Ground > 0.5 || Time > 12) { away = dt; News.Enqueue("step"); Hint = ""; } V3 to = it.At.P; double r = (to - d.At.P).Len, a = Off(d, to); bool hidden = Hidden(d.At.P, to), good = r <= FarM && (a < Cone || r < 1.5) && !hidden && !f.Off && !f.Landed; Shot = 0;
      double want = away < 1.2 ? 0.8 : Math.Clamp(1.22 - (r - 4)*0.085, hidden && r > 7 || r > 25 ? 0.35 : 0.5, 1.22); rate += (want - rate)*dt/0.6; double s = away > 0 ? (Along(at) - Along(at - rate*dt)) : 0;
      if (good) { take += dt; lost = 0; Shot = r < NearM ? 1 : 1 - 0.7*(r - NearM)/(FarM - NearM); double c = 1 + 0.25*Math.Min(4, (int)(take/6)); if (c > Chain && Chain > 0) Say("Long chase x" + c.ToString("0.##", CultureInfo.InvariantCulture), true); Chain = c; ChainLeft = 1; Score += s*Shot*Chain; }
      else { lost += dt; ChainLeft = Chain > 0 ? Math.Max(0, 1 - lost/1.0) : 0; if (lost > 1.0 && Chain > 0) { if (Chain > 1) Say("Lost it", false); Chain = take = 0; } }
      if (r < Bump && Time - hit > 1) { hit = Time; Score = Math.Max(0, Score - 30); Say("Bumped into it -30", false); } it.Fill = Shot; Progress = Math.Clamp(at/line.Time, 0, 1); if (at >= line.Time) { Over(); return; }
      if ((told -= dt) > 0) return; told = 0.4; Goal = away <= 0 ? "Take off, it waits for you" : good ? r > NearM + 1.5 ? "Good. Closer pays more" : "Good, stay behind it" : f.Landed ? "Take off and follow it" : r > FarM ? "Get closer, it is waiting" : hidden ? "It is behind something" : "Get it into the picture";
    }
    protected override void Over() { bool ok = Score >= 1; End(ok, ok ? S(Score, "0") + " points over " + S(Metres, "0") + " m" : "You never caught up with it"); }
    public override void Back(Drone d, out V3 p, out double yaw) { V3 dir; Room(Spot(6, out dir), it.At.P, out p, out yaw); }
    public override Coach Player(Place p, Drone d, Fc f, double skill, int seed) { return new Follower(this, p, d, f, skill, seed); }

    // Flies on its line some metres behind it, as fast as it was there. What he does comes late, so he thinks of where he will be by then
    class Follower : Wash.Hunts.Hand {
      readonly Leader g; readonly Wash.Hunts.Air air; double s, w; bool on; protected override Challenge Task { get { return g; } } public Follower(Leader g, Place m, Drone d, Fc f, double skill, int seed) : base(m, d, f, skill, seed) { this.g = g; air = Wash.Hunts.Air.Of(m); }
      V3 At(double x) { return g.line.At(g.When(Math.Clamp(x, 0, g.way[^1]))).P; } V3 Dir(double x) { return (At(x + 0.4) - At(x - 0.4)).Unit; }
      protected override void Think(double[] c, double dt) {
        if (f.Landed) { Lift(c); return; } if (g.away <= 0) { Vel(c, (g.Start + new V3(0.5, 0, 1.6) - d.At.P)*1.5, 0); return; } w += -w*dt/1.8 + By(1.2, 0.2)*Math.Sqrt(2*dt/1.8)*World.Normal(rnd); double now = g.Along(g.at); V3 p = d.At.P + d.V*(Late + 0.05);
        if (reset || !on) { on = true; double best = 1e9; for (double x = Math.Max(0, now - 40); x <= now; x += 0.5) { double l = (At(x) - d.At.P).Len; if (l < best) { best = l; s = x; } } } for (int i = 0; i < 8 && (At(s + 0.1) - p).Len2 < (At(s) - p).Len2; i++) s += 0.1; for (int i = 0; i < 8 && (At(s - 0.1) - p).Len2 < (At(s) - p).Len2; i++) s -= 0.1; s = Math.Clamp(s, 0.5, Math.Max(0.5, now));
        double was = g.When(s), pace = (g.Along(was + 0.1) - g.Along(was - 0.1))/0.2, v = Math.Min(By(6.5, 17), Math.Max(1.5, pace)*Math.Clamp(1 + (now - s - By(6.5, 3.4) - w)*0.14, 0.2, By(1.05, 1.5))); V3 e = Dir(s + 0.15), off = At(s) - p, bend = (Dir(s + 0.9) - Dir(s - 0.3))*(v*v/1.2); if (bend.Len > 12) bend = bend.Unit*12; if (e.Z < -0.3) v = Math.Min(v, By(3.5, 7)/-e.Z); v *= Math.Clamp(1.3 - off.Len*0.5, 0.3, 1);
        V3 wish = e*v + (off.Len > 3 ? off.Unit*3 : off)*By(2.0, 3.0) + bend*0.35, n; double near = air.Close(d.At.P, 0.6, out n); if (near < 0.6) wish += n*(4*(0.6 - near)); if (d.Ground < 0.6) wish.Z = Math.Max(wish.Z, (0.6 - d.Ground)*3); V3 look = g.it.At.P - d.At.P; Vel(c, wish, look.X*look.X + look.Y*look.Y > 1.5 ? Math.Atan2(look.Y, look.X) : Lessons.Exercise.Nose(d));
      }
    }
  }
}
