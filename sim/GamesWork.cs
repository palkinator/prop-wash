// Games about what FPV pilots are paid for: filming a car, delivering parcels, inspecting buildings, landing on a truck. All of them in the city.
namespace Wash {
  using System.Collections.Generic;
  public static partial class Games { static partial void Work(List<GameInfo> to) { to.Add(Jobs.ChaseCam.About()); to.Add(Jobs.AirMail.About()); to.Add(Jobs.Inspection.About()); to.Add(Jobs.MovingDeck.About()); } }
}
namespace Wash.Jobs {
  using System; using System.Collections.Generic; using System.Globalization;

  // ---------- driving ----------
  // A way along the streets in the right-hand lane. In a bend the curvature grows and falls evenly, as when somebody turns a steering wheel, so nothing jerks. The speeds are planned before: slow enough in the bends, braking in time.
  class Lane {
    class Bend { // a quarter turn to the left; X: how far before and after the corner it begins and ends
      public readonly double Len, X; readonly double[] x, y, h; readonly double r, ramp; const double D = 0.05;
      public Bend(double r, double ramp) { this.r = r; this.ramp = ramp; Len = Math.PI/2*r + ramp; int n = (int)Math.Ceiling(Len/D) + 1; x = new double[n + 1]; y = new double[n + 1]; h = new double[n + 1]; for (int i = 0; i < n; i++) { double m = h[i] + K((i + 0.25)*D)*D/2; h[i+1] = h[i] + K((i + 0.5)*D)*D; x[i+1] = x[i] + Math.Cos(m)*D; y[i+1] = y[i] + Math.Sin(m)*D; } double a, b, c; At(Len, out a, out b, out c); X = (a + b)/2; }
      public double K(double u) { return u <= 0 || u >= Len ? 0 : Math.Min(1, Math.Min(u, Len - u)/ramp)/r; }
      public void At(double u, out double px, out double py, out double ph) { double t = Math.Clamp(u, 0, Len)/D; int i = Math.Min((int)t, x.Length - 2); t -= i; px = x[i] + (x[i+1] - x[i])*t; py = y[i] + (y[i+1] - y[i])*t; ph = h[i] + (h[i+1] - h[i])*t; }
    }
    struct Part { public double S, Len, H; public V3 P; public Bend B; public int Way; } // a straight (B null) or a bend, Way +1 left, -1 right
    readonly List<Part> parts = new List<Part>(); readonly double[] top; const double Grid = 0.5; public readonly double Length; public readonly bool Loop; int last;
    // points: crossings one after the other; off: metres to the right of the middle; side: sideways acceleration allowed in bends; pace: speed on each leg, m/s
    public Lane(V3[] points, bool loop, double off, double side, double brake, params double[] pace) {
      Loop = loop; Bend left = new Bend(9, 4), right = new Bend(5.5, 3.5); int n = points.Length, legs = loop ? n : n - 1; double s = 0; var leg = new List<int>();
      Func<int, V3> dir = i => (points[(i + 1)%n] - points[i%n]).Unit; Func<V3, V3> r = d => new V3(d.Y, -d.X, 0); Func<int, V3> corner = i => points[i%n] + (r(dir(i + n - 1)) + r(dir(i)))*off; Func<int, bool> turns = i => (loop || i > 0 && i < legs) && Math.Abs(dir(i + n - 1).Dot(dir(i))) < 0.5; Func<int, Bend> bend = i => dir(i + n - 1).Cross(dir(i)).Z > 0 ? left : right;
      for (int i = 0; i < legs; i++) { V3 d = dir(i), a = turns(i) ? corner(i) + d*bend(i).X : points[i] + r(d)*off, b = turns(i + 1) ? corner(i + 1) - d*bend(i + 1).X : points[(i + 1)%n] + r(d)*off; double h = Math.Atan2(d.Y, d.X), l = (b - a).Dot(d); parts.Add(new Part { S = s, Len = l, H = h, P = a }); leg.Add(i); s += l; if (turns(i + 1)) { var q = bend(i + 1); parts.Add(new Part { S = s, Len = q.Len, H = h, P = b, B = q, Way = q == left ? 1 : -1 }); leg.Add(i); s += q.Len; } }
      Length = s; top = new double[(int)(s/Grid) + 2]; for (int i = 0; i < top.Length; i++) { double u = Math.Min(i*Grid, s - 1e-6), k = Math.Abs(Curve(u)); top[i] = Math.Min(pace[leg[Find(u)]%pace.Length], k < 1e-4 ? 99 : Math.Sqrt(side/k)); } if (!loop) top[top.Length-1] = top[top.Length-2] = 0;
      for (int pass = 0; pass < 2; pass++) for (int i = top.Length - 1; i >= 0; i--) { double next = i + 1 < top.Length ? top[i+1] : loop ? top[1] : 0; top[i] = Math.Min(top[i], Math.Sqrt(next*next + 2*brake*Grid)); }
    }
    public double Wrap(double s) { return Loop ? s - Math.Floor(s/Length)*Length : Math.Clamp(s, 0, Length); }
    int Find(double s) { if (last >= parts.Count || parts[last].S > s) last = 0; while (last + 1 < parts.Count && parts[last+1].S <= s) last++; return last; }
    public double Top(double s) { s = Wrap(s); double t = s/Grid; int i = Math.Min((int)t, top.Length - 2); t -= i; return Math.Sqrt(top[i]*top[i]*(1 - t) + top[i+1]*top[i+1]*t); } // when braking it is the square of the speed that falls evenly with the way
    public double Curve(double s) { s = Wrap(s); var q = parts[Find(s)]; return q.B == null ? 0 : q.B.K(s - q.S)*q.Way; }
    public Pose At(double s) { s = Wrap(s); var q = parts[Find(s)]; double u = s - q.S, x = u, y = 0, h = 0; if (q.B != null) q.B.At(u, out x, out y, out h); y *= q.Way; h *= q.Way; double c = Math.Cos(q.H), d = Math.Sin(q.H); V3 p = q.P + new V3(c*x - d*y, d*x + c*y, 0); p.Z = 0.02*Drone.Smooth(12, 10, Math.Abs(p.Y - City.Canal)); return new Pose(p, Quat.Axis(V3.UZ, q.H + h)); } // the bridges lie 2 cm higher than the road
    public double Same(Lane b) { double s = 0; while (s < Length && s < b.Length && (At(s).P - b.At(s).P).Len < 0.01 && Math.Abs(Top(s) - b.Top(s)) < 0.01) s += 0.5; return s - 0.5; } // so far from the beginning two ways are the same, speeds included
  }
  class Driver { // keeps a vehicle on its way
    public readonly Mover M; public Lane Way; public double S, V, Limit = 99, Pull = 1.4; readonly double axles;
    public Driver(Mover m, Lane way, double s, double axles) { M = m; Way = way; S = s; this.axles = axles; Put(0); }
    void Put(double dt) { double k = Way.Curve(S); M.At = Way.At(S); M.V = M.At.X*V; M.Turn = V*k; M.Steer = Math.Atan(k*axles); M.Roll += V*dt; }
    public void Step(double dt) { double want = Math.Min(Limit, Way.Top(S)); V = Math.Max(0, V + Math.Clamp(want - V, -4*dt, Pull*dt)); if (!Way.Loop && Way.Length - S < 0.05) V = 0; S = Way.Wrap(S + V*dt); Put(dt); }
  }

  // ---------- what all four have in common ----------
  abstract class Job : Game {
    protected readonly Place W; protected double Limit; int second = 99; protected const double Deg = Math.PI/180; // Limit: seconds, 0 none
    protected Job(GameInfo i, Place w, Mode m) { Info = i; W = w; Mode = m; Id = i.Id; Title = i.Name; Course = new Course { Where = Where.City, Id = i.Id, Name = i.Name }; Count = 3; Stage = Stage.Count; Goal = "Get ready"; }
    protected virtual void Roll(double dt) { } protected abstract void Go(); protected abstract void Play(Drone d, Fc f, double dt); protected abstract void Over(); // Roll: the vehicle, it drives on after the end as well. Over: the time is up
    protected static string S(double v, string f = "0.0") { return v.ToString(f, CultureInfo.InvariantCulture); } protected static string Clock(double t) { int m = (int)(t/60); return m > 0 ? m + ":" + S(t - 60*m, "00.0") : S(t) + " s"; }
    public override void Step(Drone d, Fc f, V3 before, double dt) {
      Roll(dt); if (Stage == Stage.Count) { int c = (int)Math.Ceiling(Count); Count -= dt; if (Count <= 0) { Count = 0; Stage = Stage.Fly; News.Enqueue("go"); Go(); } else if ((int)Math.Ceiling(Count) != c) News.Enqueue("count"); return; }
      if (Stage != Stage.Fly) return; Time += dt; Play(d, f, dt); if (Stage != Stage.Fly || Limit <= 0) return;
      double left = Math.Max(0, Limit - Time); if (!double.IsNaN(Left)) Left = left; int s = (int)Math.Ceiling(left); if (s != second) { second = s; if (s > 0 && s <= 10) News.Enqueue("tick"); } if (left <= 0) Over();
    }
    protected void End(bool passed, string line) { Stage = Stage.Done; Passed = passed; Stars = passed ? Info.Medal(Score) : 0; Goal = Hint = ""; Result = line; Marks.Clear(); foreach (var t in Things) t.Next = false; Chain = ChainLeft = 0; News.Enqueue(passed ? "done" : "fail"); }
    protected void Say(string what, bool good) { Bonus = what; Bonuses++; News.Enqueue(good ? "bonus" : "miss"); }
    // does something solid at this point hide what is behind it (poles and cables don't)
    protected bool Wall(V3 p) { V3 n; var l = W.SolidsAt(p); for (int i = 0; i < l.Count; i++) { var s = l[i]; if (s.IsBox && p.X > s.Lo.X && p.X < s.Hi.X && p.Y > s.Lo.Y && p.Y < s.Hi.Y && p.Z > s.Lo.Z && p.Z < s.Hi.Z && s.Dist(p, out n) < 0) return true; } return p.Z < W.Ground(p.X, p.Y); }
    int look; double hid = -1; protected bool Hidden(V3 eye, V3 to) { look = (look + 7)%24; if (Wall(V3.Lerp(eye, to, (look + 0.5)/26))) hid = Time; return hid >= 0 && Time - hid < 0.05; } // one point of the line of sight per step, all of them within 24 ms
    protected double Off(Drone d, V3 to) { double a = CamUp*Deg; return Math.Acos(Math.Clamp((d.At.R*new V3(Math.Cos(a), 0, Math.Sin(a))).Dot((to - d.At.P).Unit), -1, 1))/Deg; } // degrees between the middle of the picture and a point
    // a free place in the air at or near p, as strict as Main.Lift, so that it stays where it is
    static bool Free(World w, V3 p) { if (w.Clear(p) < 0.47 || w.Clear(p - V3.UZ*0.4) < 0.46) return false; foreach (var g in w.GreenAt(p)) if ((g.P - p).Len < g.R + 0.32) return false; return true; }
    protected void Room(V3 p, V3 face, out V3 at, out double yaw) { p.X = Math.Clamp(p.X, -250, 250); p.Y = Math.Clamp(p.Y, -250, 250); p.Z = Math.Max(p.Z, W.Ground(p.X, p.Y) + 1.5); bool found = Free(W, p); for (double r = 0.5; !found && r < 60; r += 0.5) for (int k = 0; k < 9 && !found; k++) { V3 q = p + (k == 8 ? V3.UZ*r : new V3(r*0.5*Math.Cos(k*Math.PI/4), r*0.5*Math.Sin(k*Math.PI/4), r*0.8)); if (Free(W, q)) { p = q; found = true; } } yaw = Math.Atan2(face.Y - p.Y, face.X - p.X); at = new V3(p.X, p.Y, p.Z - W.Ground(p.X, p.Y)); }
  }

  // ---------- 1. chase cam ----------
  class ChaseCam : Job {
    public const double NearM = 4, FarM = 15, Cone = 40; public readonly Driver Car; readonly Mark ring; double shake, take, lost = 9, hit = -9, told; public double Shot; // Shot: 0..1 how good the picture is right now
    public static GameInfo About() { return new GameInfo { Id = "chase", Name = "Chase cam", Text = "A car drives through the town, you film it. It counts while it is in the picture, 4 to 15 m away and not behind a house. Close and calm flying pays more, and so does a long take. Hitting the car costs 50.", Unit = "points", Level = 2, Points = true, Seconds = 102, Gold = 1200, Silver = 650, Bronze = 90, Make = (w, m) => new ChaseCam(About(), w, m) }; }
    static Lane Route() { return new Lane(new[] { new V3(-42, 40, 0), new V3(110, 40, 0), new V3(110, -40, 0), new V3(30, -40, 0), new V3(30, -198, 0), new V3(-50, -198, 0), new V3(-50, -40, 0), new V3(-120, -40, 0), new V3(-120, -12, 0) }, false, 1.7, 2.8, 1.8, 12.5, 11, 9, 12.5, 10, 12.5, 10, 8); }
    public ChaseCam(GameInfo i, Place w, Mode m) : base(i, w, m) {
      var way = Route(); Car = new Driver(Vehicles.Make("car", 7), way, 10, 2.6) { Pull = 1.2 }; Movers.Add(Car.M); var p = way.At(1); Start = new V3(p.P.X, p.P.Y, 0); Yaw = Fc.Yaw(p.R); Hint = "Take off, stay behind it and a little higher"; ring = new Mark { Kind = MarkKind.Spot, Size = 2.7, At = Car.M.At }; Marks.Add(ring);
      var test = new Driver(Vehicles.Make("car", 0), way, 10, 2.6) { Pull = 1.2 }; double t = Wait; while (way.Length - test.S > 0.5 && t < 300) { test.Step(0.005); t += 0.005; } Limit = Left = t; // how long the drive takes
    }
    const double Wait = 1.5; // seconds before the car starts
    protected override void Go() { Goal = "Follow the car and film it"; }
    protected override void Roll(double dt) { if (Stage != Stage.Count && Time > Wait) Car.Step(dt); ring.At = Car.M.At; }
    protected override void Play(Drone d, Fc f, double dt) {
      V3 to = Car.M.At.P + V3.UZ*0.7; double r = (to - d.At.P).Len, a = Off(d, to); shake += (d.Om.Len - shake)*dt/0.5; bool hidden = Hidden(d.At.P, to), good = r >= NearM && r <= FarM && a < Cone && !hidden && !f.Off && !f.Landed; Shot = 0; // standing on the road and watching it drive off is no film
      if (good) { // near, calm and in the middle: 10 points a second, and up to twice as much in a take of 20 s
        take += dt; lost = 0; double near = r < 7 ? 1 : 1 - 0.65*(r - 7)/(FarM - 7), calm = Math.Clamp(1.15 - 0.5*shake, 0.35, 1), mid = a < 20 ? 1 : 1 - 0.5*(a - 20)/(Cone - 20), c = 1 + 0.25*Math.Min(4, (int)(take/5)); Shot = near*calm*mid; if (c > Chain && Chain > 0) Say("Long take x" + S(c, "0.##"), true); Chain = c; ChainLeft = 1; Score += 10*Shot*Chain*dt; }
      else { lost += dt; ChainLeft = Chain > 0 ? Math.Max(0, 1 - lost/0.8) : 0; if (lost > 0.8 && Chain > 0) { if (Chain > 1) Say("Cut", false); Chain = take = 0; } }
      if (d.On == Car.M) { if (Time - hit > 1) { Score = Math.Max(0, Score - 50); Say("Hit the car -50", false); } hit = Time; }
      ring.Fill = Shot; Progress = Math.Min(1, Time/Limit); if ((told -= dt) > 0) return; told = 0.4; Hint = Time < 8 ? "Stay behind it and a little higher" : "";
      Goal = good ? r > 9 ? "Good. Closer pays more" : shake > 0.9 ? "Good. Calmer flying pays more" : "Good, keep it like that" : f.Landed ? "Take off and follow the car" : r > FarM ? "Get closer, at most 15 m" : r < NearM ? "Too close, keep 4 m away" : hidden ? "The car is behind something" : "Get the car into the picture";
    }
    protected override void Over() { bool ok = Score >= 1; End(ok, ok ? S(Score, "0") + " points for " + S(Limit, "0") + " s of driving" : "The car was never in the picture"); }
    public override void Back(Drone d, out V3 at, out double yaw) { Room(Car.Way.At(Car.S - 10).P + V3.UZ*3, Car.M.At.P, out at, out yaw); }
    public override Coach Player(Place p, Drone d, Fc f, double skill, int seed) { return new Hand(this, d, f, skill, seed); }

    class Hand : Worker { // stays behind the car, on its way round the corners, as well as he can; the more the camera looks up, the lower
      readonly ChaseCam g; double w1, w2; public Hand(ChaseCam g, Drone d, Fc f, double skill, int seed) : base(g.W, d, f, skill, seed) { this.g = g; }
      protected override void Think(double dt) {
        if (F.Landed) { Lift(); return; } Wander(ref w1, 1.8, By(3.0, 0.5), dt); Wander(ref w2, 1.8, By(0.9, 0.15), dt); double back = Math.Max(5, By(10, 6) + w1); Pose at = g.Car.Way.At(g.Car.S - back); V3 e = at.P + V3.UZ*(Math.Max(1.1, By(3.2, 2.0) - (g.CamUp - 10)*By(0.03, 0.06)) + w2) - D.At.P, v = at.X*Math.Min(g.Car.V, By(9, 99)) + e*By(0.6, 1.1); double most = By(8.5, 17); if (v.Len > most) v = v.Unit*most;
        V3 c = g.Car.M.At.P - D.At.P; Vel(v, e.Len > 25 ? Math.Atan2(e.Y, e.X) : Math.Atan2(c.Y, c.X), V3.Zero, 0);
      }
    }
  }

  // ---------- 2. air mail ----------
  class AirMail : Job {
    // The parcel hangs under the drone, but the drone does not feel it, neither the weight nor the drag. A real drone of this size would fly noticeably worse with half a kilogram; this game is about aiming.
    public struct Address { public string Name; public V3 P; public double R; } static Address At(string n, double x, double y, double z, double r) { return new Address { Name = n, P = new V3(x, y, z), R = r }; }
    public static readonly Address[] To = { At("Mint yard", -85, 0, City.Kerb, 4), At("Building site", 57, 64, 24.5, 3.2), At("Footbridge", -10, City.Canal, 0.5, 1.5), At("Car park roof", -98, 98, 12, 3.5), At("Tower helipad", 138, -18, 80, 3.5) };
    const double Half = 0.11, Drag = 0.064, Quick = 2; readonly Mark pad; V3 v; double hang, still, fall; int falling = -1, sent, hits; public bool Carries { get; private set; } // sent: parcels let go so far. Quick: points for each second left
    public static GameInfo About() { return new GameInfo { Id = "mail", Name = "Air mail", Text = "Five parcels, five places. Hover low over the pad for a moment to pick one up, fly it to the rings and let go. It falls on with the speed of the drone. Up to 100 points each; time left counts if all arrive.", Unit = "points", Level = 2, Points = true, Seconds = 180, Gold = 440, Silver = 340, Bronze = 120, Press = "drop the parcel", Make = (w, m) => new AirMail(About(), w, m) }; }
    Thing Parcel(int i) { return Things[i]; } Thing Rings(int i) { return Things[To.Length + i]; }
    public AirMail(GameInfo i, Place w, Mode m) : base(i, w, m) {
      Limit = Left = i.Seconds; Of = To.Length; Start = new V3(-6, 0, 0); Hint = "Hover low over the pad"; pad = new Mark { Kind = MarkKind.Spot, Size = 1, At = new Pose(w.Home, Quat.Identity) }; Marks.Add(pad);
      for (int k = 0; k < To.Length; k++) Things.Add(new Thing { Kind = "parcel", Size = Half, Look = k }); for (int k = 0; k < To.Length; k++) Things.Add(new Thing { Kind = "target", Size = To[k].R, Look = k, Gone = true, At = new Pose(To[k].P, Quat.Identity) }); Wait(0);
    }
    void Wait(int from) { for (int k = from; k < To.Length; k++) { var t = Parcel(k); t.At = new Pose(k == from ? W.Home + V3.UZ*Half : W.Home + new V3(-1.6, (k - 2)*0.5, Half), Quat.Axis(V3.UZ, k == from ? 0 : 0.2*k)); t.Next = k == from; } } // the next one in the middle of the pad, the others beside it
    protected override void Go() { Goal = "Pick up the parcel on the pad"; Hint = "Hover less than 1.2 m above it"; }
    protected override void Play(Drone d, Fc f, double dt) {
      if (falling >= 0) Fall(dt); if (Stage != Stage.Fly || sent >= To.Length) return; V3 p = d.At.P;
      if (Carries) { V3 q = d.At*new V3(0, 0, -0.05 - Half); q.Z = Math.Max(q.Z, W.Ground(q.X, q.Y) + Half); Parcel(sent).At = new Pose(q, d.At.R); return; }
      V3 e = p - W.Home; bool there = e.X*e.X + e.Y*e.Y < 1 && e.Z < 1.2 && d.V.Len < 1.5 && !f.Off; hang = Math.Clamp(hang + (there ? dt : -2*dt), 0, 0.6); pad.Fill = hang/0.6; if (hang < 0.6 - 1e-9) return;
      hang = 0; Carries = true; Marks.Clear(); Parcel(sent).Next = false; var r = Rings(sent); r.Gone = false; r.Next = true; News.Enqueue("step"); Goal = goals[sent]; Hint = "Let go over the rings: button 3 or Space";
    }
    static readonly string[] goals = Array.ConvertAll(To, t => "To the rings: " + t.Name.ToLowerInvariant());
    public override bool Press(Drone d, Fc f) {
      if (!Carries || falling >= 0 || Stage != Stage.Fly) return false; Carries = false; falling = sent++; v = d.V; still = fall = 0; News.Enqueue("drop"); Hint = ""; Rings(falling).Next = false;
      if (sent < To.Length) { Wait(sent); Marks.Add(pad); Goal = "Back to the pad for the next one"; } else Goal = "That was the last one"; return true;
    }
    void Fall(double dt) { // in the air a box, for the contacts a ball of the same size: weight, drag, and a bounce that takes most of its speed
      var t = Parcel(falling); V3 p = t.At.P; v += (new V3(0, 0, -Spec.G) - v*(Drag*v.Len))*dt; p += v*dt; fall += dt; bool lies = false, wet = W.Wet(p); double g = W.Ground(p.X, p.Y) + Half; if (p.Z < g && !wet) { Hit(ref p, V3.UZ, g - p.Z); lies = true; }
      var l = W.SolidsAt(p); for (int i = 0; i < l.Count; i++) { var s = l[i]; if (p.X < s.Lo.X - Half || p.X > s.Hi.X + Half || p.Y < s.Lo.Y - Half || p.Y > s.Hi.Y + Half || p.Z < s.Lo.Z - Half || p.Z > s.Hi.Z + Half) continue; V3 n; double q = s.Dist(p, out n) - Half; if (q < 0) { Hit(ref p, n, -q); lies = true; } }
      t.At = new Pose(p, Quat.Slerp(t.At.R, Quat.Axis(V3.UZ, Fc.Yaw(t.At.R)), lies ? Math.Min(1, dt*25) : dt*2)); still = v.Len < 0.2 ? still + dt : 0; if (still > 0.15 || wet || fall > 12) Lies(t, wet);
    }
    void Hit(ref V3 p, V3 n, double deep) { p += n*deep; double vn = v.Dot(n); if (vn >= 0) return; double back = vn < -0.6 ? 0.25 : 0; V3 side = v - n*vn; double s = side.Len, slow = 0.6*(1 + back)*-vn; v = n*(-vn*back) + (s <= slow ? V3.Zero : side*(1 - slow/s)); }
    void Lies(Thing t, bool wet) {
      int k = falling; falling = -1; var to = To[k]; t.At.R = Quat.Axis(V3.UZ, Fc.Yaw(t.At.R)); V3 e = t.At.P - to.P; double far = Math.Sqrt(e.X*e.X + e.Y*e.Y); bool ok = !wet && far < to.R && Math.Abs(e.Z - Half) < 0.5; Rings(k).Fill = ok ? 1 : 0; if (wet) t.Gone = true; if (!ok) Rings(k).Gone = true;
      if (ok) { int pts = (int)Math.Round(100 - 80*Math.Clamp((far - 0.4)/(to.R - 0.4), 0, 1)); hits++; Done++; Score += pts; Say(to.Name + " +" + pts, true); } else Say(wet ? "In the water" : far < 30 ? S(far) + " m beside" : "Far away", false);
      Progress = sent/(double)To.Length; if (sent < To.Length) return; double rest = hits == To.Length ? Math.Floor(Limit - Time)*Quick : 0; Score += rest; Finish(rest);
    }
    void Finish(double rest) { bool ok = hits > 0; End(ok, hits + " of " + To.Length + " parcels in the rings" + (ok ? ", " + S(Score, "0") + " points" : "") + (rest > 0 ? ", " + S(rest, "0") + " of them for the time left" : "")); }
    protected override void Over() { Finish(0); }
    public override void Back(Drone d, out V3 at, out double yaw) { Room(d.At.P + V3.UZ*2, Carries ? To[sent].P : W.Home, out at, out yaw); } // the parcel stays on the hook
    public override Coach Player(Place p, Drone d, Fc f, double skill, int seed) { return new Hand(this, d, f, skill, seed); }

    class Hand : Worker { // flies above the roofs, stops over the rings and lets go when it is calm enough
      readonly AirMail g; int plan = -1; V3 aim; double calm; public Hand(AirMail g, Drone d, Fc f, double skill, int seed) : base(g.W, d, f, skill, seed) { this.g = g; }
      protected override void Think(double dt) {
        if (F.Landed) { Lift(); return; } if (g.sent >= To.Length) { Go(D.At.P, Head, 1); return; } int key = g.sent*2 + (g.Carries ? 1 : 0); if (key != plan || Lost) { plan = key; calm = 0; var to = To[g.sent]; double err = By(0.9, 0.2)*Math.Min(1, to.R/3); aim = g.Carries ? to.P + new V3(Normal()*err, Normal()*err, 0) : g.W.Home; Plan(aim + V3.UZ*(g.Carries ? 3 + (to.R < 2 ? 3 : 0) : 0.75)); }
        if (!Follow()) return; V3 e = D.At.P - aim; e.Z = 0; calm = e.Len < By(0.8, 0.5) && D.V.Len < By(0.6, 0.9) ? calm + dt : 0; if (g.Carries && calm > By(0.9, 0.12)) g.Press(D, F);
      }
    }
  }

  // ---------- 3. inspection ----------
  class Inspection : Job {
    public const double NearM = 2, FarM = 6, Cone = 12, Hold = 1.5, Still = 1; struct Spot { public string Name; public V3 P; public double Yaw; public V3? Via; } // Yaw: where the wall looks to, degrees. Via: for the automatic pilot, how to get in
    static Spot At(string n, double x, double y, double z, double yaw, V3? via = null) { return new Spot { Name = n, P = new V3(x, y, z), Yaw = yaw, Via = via }; } static readonly double jib = 200*Deg;
    static readonly Spot[] spots = { At("House on the square", -59.8, 15, 9, 0), At("Market hall gable", 41.9, 0, 11.3, 180), At("Railway pier", 63, 118.3, 4, -90), At("Crane cab", 92 + 1.6*Math.Cos(jib) + 2.05*Math.Sin(jib), 94 + 1.6*Math.Sin(jib) - 2.05*Math.Cos(jib), 46.2, 110), At("Scaffold", 70.5, -64.3, 9.6, 90), At("Chimney", 134 - 2.36*Math.Sqrt(0.5), -141 + 2.36*Math.Sqrt(0.5), 36, 135), At("Under the bridge", 30, -102.1, -1.3, -90, new V3(14, -106, -2.4)), At("Church tower", -10, -132.7, 21, 90) };
    static readonly string[] goals = Array.ConvertAll(spots, s => "Photograph: " + s.Name.ToLowerInvariant()); readonly double[] held = new double[spots.Length]; int near = -1; double pick;
    public static GameInfo About() { return new GameInfo { Id = "inspect", Name = "Inspection", Text = "Eight places have to be photographed, in any order. Hover 2 to 6 m in front of each one, get it into the middle of the picture and hold still until the photo is taken. A calm job, good in Angle.", Level = 1, Gold = 140, Silver = 175, Bronze = 320, Make = (w, m) => new Inspection(About(), w, m) }; }
    public Inspection(GameInfo i, Place w, Mode m) : base(i, w, m) { Limit = 420; Of = spots.Length; Hint = "Hold still until the photo is taken"; Yaw = Math.PI; foreach (var s in spots) Things.Add(new Thing { Kind = "photo", Size = s.Via != null ? 0.45 : 0.8, At = new Pose(s.P, Quat.Axis(V3.UZ, s.Yaw*Deg)) }); Pick(w.Home); }
    protected override void Go() { Tell(); } void Tell() { if (near < 0) return; Goal = goals[near]; Hint = "2 to 6 m away, in the middle of the picture, hold still"; }
    void Pick(V3 p) { // the nearest one, but it does not jump to and fro
      int b = near; double best = near >= 0 ? (Things[near].At.P - p).Len - 6 : 1e9; for (int k = 0; k < Things.Count; k++) if (Things[k].Fill < 1) { double l = (Things[k].At.P - p).Len; if (l < best) { best = l; b = k; } } if (b == near) return; near = b; for (int k = 0; k < Things.Count; k++) Things[k].Next = k == b; if (Stage == Stage.Fly) Tell(); }
    protected override void Play(Drone d, Fc f, double dt) {
      if ((pick -= dt) < 0) { pick = 0.25; Pick(d.At.P); } Score = Time; if (near < 0) return; var t = Things[near]; V3 e = d.At.P - t.At.P; double r = e.Len; bool good = r > NearM && r < FarM && e.Dot(t.At.X) > 0.35*r && d.V.Len < Still && !f.Off && Off(d, t.At.P) < Cone && !Hidden(d.At.P, t.At.P + t.At.X*0.1);
      held[near] = Math.Clamp(held[near] + (good ? dt : -1.5*dt), 0, Hold); t.Fill = Math.Min(0.99, held[near]/Hold); if (held[near] < Hold - 1e-9) return;
      t.Fill = 1; t.Next = false; Done++; Progress = Done/(double)Of; News.Enqueue("photo"); Bonus = spots[near].Name; Bonuses++; near = -1; if (Done < Of) Pick(d.At.P); else End(true, "All " + Of + " photos in " + Clock(Time));
    }
    protected override void Over() { End(false, "Time is up, " + Done + " of " + Of + " photos"); }
    public override void Back(Drone d, out V3 at, out double yaw) { Room(d.At.P + V3.UZ*1.5, near >= 0 ? Things[near].At.P : W.Home, out at, out yaw); }
    public override Coach Player(Place p, Drone d, Fc f, double skill, int seed) { return new Hand(this, d, f, skill, seed); }

    class Hand : Worker { // always to the nearest one; stops in front of it and a little lower, because the camera looks up
      readonly Inspection g; int plan = -1; double w1, w2, w3; public Hand(Inspection g, Drone d, Fc f, double skill, int seed) : base(g.W, d, f, skill, seed) { this.g = g; }
      V3 Stand(int k) { return g.Things[k].At*new V3(4, 0, -4*Math.Tan(g.CamUp*Deg)*0.9); }
      protected override void Think(double dt) {
        if (F.Landed) { Lift(); return; } int k = g.near; if (k < 0) { Go(D.At.P, Head, 1); return; } if (k != plan || Lost) { V3? o = plan >= 0 && D.At.P.Z < -1 ? spots[plan].Via : null; plan = k; if (spots[k].Via is V3 v) { Plan(v, o); Path.Add(Stand(k)); } else Plan(Stand(k), o); }
        Wander(ref w1, 1.2, By(0.30, 0.05), dt); Wander(ref w2, 1.2, By(0.30, 0.05), dt); Wander(ref w3, 1.5, By(0.16, 0.02), dt); V3 s = g.Things[k].At.P - D.At.P; double yaw = Math.Atan2(s.Y, s.X) + w3; if (Follow(yaw)) Go(Stand(k) + new V3(w1, w2, w1*0.5), yaw, 2);
      }
    }
  }

  // ---------- 4. moving deck ----------
  class MovingDeck : Job {
    static readonly double[] speed = { 10/3.6, 18/3.6, 25/3.6 }; const double Stay = 2, Fell = 5, Slip = 2; public readonly Driver Truck; readonly Lane big, small; readonly double same; readonly Mark deck; double on, touch = -9, fallAt = -9, extra; bool up, away = true; // up: has been in the air since the last fall; away: off the truck since the last landing
    public static GameInfo About() { return new GameInfo { Id = "deck", Name = "Moving deck", Text = "Land on the bed of a truck that drives round the blocks and stay on it for two seconds, three times: at 10, 18 and 25 km/h. The time counts. Falling into the street costs 5 s, slipping off too early 2 s.", Level = 3, Gold = 55, Silver = 90, Bronze = 180, Make = (w, m) => new MovingDeck(About(), w, m) }; }
    // Two rounds that share the way along the square. The third landing is on the small one, where a bend comes every 80 m
    static Lane Round(double east) { return new Lane(new[] { new V3(-50, 40, 0), new V3(-50, -40, 0), new V3(east, -40, 0), new V3(east, 40, 0) }, true, 1.25, 2.4, 1.5, 9); }
    public MovingDeck(GameInfo i, Place w, Mode m) : base(i, w, m) {
      Limit = 300; Of = 3; big = Round(110); small = Round(30); same = big.Same(small); double s = 0; while (!(big.At(s).P.X > -26 && big.At(s).P.Y < -40)) s += 0.25; Truck = new Driver(Vehicles.Make("truck", 3), big, s, 4.4) { Limit = speed[0], Pull = 0.9 }; Movers.Add(Truck.M); var b = big.At(s - 12); Start = new V3(b.P.X, b.P.Y, 0); Yaw = Fc.Yaw(b.R); Hint = "Fly over the bed, as fast as the truck, then sink"; deck = new Mark { Kind = MarkKind.Spot, Size = 1.1 }; Marks.Add(deck); Show();
    }
    void Show() { deck.At = new Pose(Truck.M.At*new V3(-1, 0, 1.11), Truck.M.At.R); deck.Fill = Math.Min(1, on/Stay); }
    protected override void Go() { Goal = "Land on the truck and stay for 2 seconds"; }
    protected override void Roll(double dt) { if (Stage == Stage.Count) return; if (Done == 2 && Truck.Way == big && Truck.S < same) Truck.Way = small; Truck.Step(dt); Show(); }
    protected override void Play(Drone d, Fc f, double dt) {
      var m = Truck.M; V3 r = m.At.Inv*d.At.P; if (d.On == m) touch = Time; bool over = r.X > -4.15 && r.X < 2.1 && Math.Abs(r.Y) < 1.25, lies = over && Time - touch < 0.1 && r.Z > 1 && r.Z < 1.45 && d.Up.Z > 0.8 && (d.V - m.Speed(d.At.P)).Len < 1.5 && !f.Off; if (d.Ground > 0.6) up = true;
      if (away) { if (lies) { on += dt; if (on >= Stay) Down(); } else if (on > 0 && Time - touch > 0.15) { if (on > 0.5) { extra += Slip; Say("Slipped off +2 s", false); } on = 0; } } else if (!lies && (r.Z > 3.6 || Math.Abs(r.X + 1) > 6 || Math.Abs(r.Y) > 3)) { away = true; Goal = Done == 1 ? "Land again, now it drives 18 km/h" : "Last one: 25 km/h, wait for a straight"; Hint = ""; }
      if (up && !f.Off && d.Touching && d.On == null && d.Ground < 0.15) Fall(); if (Stage == Stage.Fly) Score = Time + extra;
    }
    void Fall() { up = false; on = 0; if (Time - fallAt < 2) return; fallAt = Time; extra += Fell; Say("In the street +5 s", false); }
    public override void Fallen(Drone d, Fc f) { if (Stage == Stage.Fly && up) Fall(); } // also when it lies broken on a roof
    void Down() { on = 0; Done++; Progress = Done/3.0; if (Done == 3) { Score = Time + extra; End(true, "Three landings in " + Clock(Time) + (extra > 0 ? " and " + S(extra, "0") + " s for falls" : ", no fall")); return; } away = false; News.Enqueue("step"); Bonus = "Landing " + Done; Bonuses++; Truck.Limit = speed[Done]; Goal = "Good. Take off and climb 3 m"; Hint = "The truck drives faster now"; }
    protected override void Over() { End(false, "Time is up, " + Done + " of 3 landings"); }
    public override void Back(Drone d, out V3 at, out double yaw) { up = false; Room(Truck.Way.At(Truck.S - 11).P + V3.UZ*4, Truck.M.At.P, out at, out yaw); }
    public override Coach Player(Place p, Drone d, Fc f, double skill, int seed) { return new Hand(this, d, f, skill, seed); }

    class Hand : Worker { // comes from behind, flies along above the bed until it is steady, then sinks and lets the motors idle
      readonly MovingDeck g; double w1, w2, calm; bool down; public Hand(MovingDeck g, Drone d, Fc f, double skill, int seed) : base(g.W, d, f, skill, seed) { this.g = g; }
      protected override void Think(double dt) {
        var m = g.Truck.M; var way = g.Truck.Way; V3 r = m.At.Inv*D.At.P; bool on = r.Z < 1.2 && r.Z > 1 && r.X > -4.1 && r.X < 2.1 && Math.Abs(r.Y) < 1.2; if (on && g.away && !F.Off) { Want[2] = -0.9; calm = 0; return; } if (F.Landed || on) { Lift(); return; }
        Wander(ref w1, 1.3, By(0.55, 0.12), dt); Wander(ref w2, 1.3, By(0.35, 0.08), dt); V3 e = r - new V3(-1 + w1, w2, 0); double flat = Math.Sqrt(e.X*e.X + e.Y*e.Y); bool straight = Math.Abs(way.Curve(g.Truck.S)) + Math.Abs(way.Curve(g.Truck.S + g.Truck.V*By(3.5, 1.5))) < 0.01;
        calm = flat < By(1.0, 0.6) && r.Z < 3.6 && (straight || g.Truck.V < 3.5) && g.away ? calm + dt : 0; down = g.away && (down ? flat < By(1.6, 1.0) && r.Z > 0.9 : calm > By(1.1, 0.15)); /* once he has begun he goes through with it */ double vz = down ? -By(0.7, 1.4) : Math.Clamp(((g.away ? By(2.9, 2.2) : 4.3) - r.Z)*1.5, -2, 3); if (!down && flat > 3 && r.Z < 2.4) vz = 2;
        V3 back = m.At.R*new V3(-e.X, -e.Y, 0)*By(0.9, 1.6); double most = By(4, 9); if (back.Len > most) back = back.Unit*most; V3 v = m.Speed(D.At.P) + back; v.Z = vz; Vel(v, Math.Atan2(m.At.X.Y, m.At.X.X), V3.Zero, m.Turn);
      }
    }
  }

  // ---------- automatic pilots, for the tests and the medals ----------
  // They move nothing but the cap: late, with a slight tremor, and the less they can, the slower and less exact they are. Skill 0: a careful beginner, 1: very good.
  abstract class Worker : Coach {
    protected readonly Place W; protected readonly Drone D; protected readonly Fc F; protected readonly double Skill; protected readonly double[] Want = new double[6]; protected readonly List<V3> Path = new List<V3>(); protected const double Deg = Math.PI/180; protected bool Lost { get; private set; } // Lost: somebody has just carried the drone somewhere else
    readonly Random rnd; readonly double[] hand = new double[6], tremor = new double[6]; readonly double[,] late = new double[250, 6]; readonly int delay; readonly double lag, shake; int at, step; V3 seen;
    protected Worker(Place w, Drone d, Fc f, double skill, int seed) { W = w; D = d; F = f; Skill = Math.Clamp(skill, 0, 1.1); rnd = new Random(seed*7919 + 5); delay = (int)By(170, 70); lag = By(0.09, 0.045); shake = By(0.035, 0.010); seen = d.At.P; }
    protected double By(double a, double b) { return a + (b - a)*Skill; } protected double Normal() { return World.Normal(rnd); } protected void Wander(ref double x, double tau, double size, double dt) { x += -x*dt/tau + size*Math.Sqrt(2*dt/tau)*Normal(); } // slow error of eye and hand
    protected double Head { get { return Fc.Yaw(D.At.R); } } protected abstract void Think(double dt);
    public override void Act(double dt) {
      Lost = (D.At.P - seen).Len > 0.5; seen = D.At.P; Array.Clear(Want, 0, 6); Think(dt);
      for (int i = 0; i < 6; i++) { double w = late[at, i]; late[at, i] = Math.Clamp(Want[i], -1, 1); tremor[i] += -tremor[i]*dt/0.12 + shake*Math.Sqrt(2*dt/0.12)*Normal(); hand[i] += (w - hand[i])*(1 - Math.Exp(-dt/lag)); F.Cap[i] = Math.Clamp(Math.Abs(hand[i]) < 0.004 ? 0 : hand[i] + tremor[i]*(0.3 + Math.Abs(hand[i])), -1, 1); } at = (at + 1)%delay;
    }
    protected void Lift() { Want[2] = By(0.32, 0.45); }
    protected void Go(V3 to, double yaw, double speed) { V3 w = to - D.At.P; double l = w.Len; Vel(w.Unit*Math.Min(speed, Math.Min(l*By(0.9, 1.4), Math.Sqrt(2*By(1.8, 4)*l))), yaw, V3.Zero, 0); }
    // a way to a point: up, straight across, down again, at the lowest height at which that is free; first: where it has to go before it may climb
    protected void Plan(V3 to, V3? first = null) {
      Path.Clear(); step = 0; V3 a = D.At.P; if (first is V3 o) { Path.Add(o); a = o; } if (Open(a, to)) { Path.Add(to); return; } double low = Math.Max(0, Math.Max(a.Z, to.Z)), top = 90;
      foreach (double h in new[] { 1.0, 3, 6, 9, 12, 16, 20, 24, 28, 34, 40, 48, 58, 70, 84 }) { double z = low + h; if (Open(a, new V3(a.X, a.Y, z)) && Open(new V3(a.X, a.Y, z), new V3(to.X, to.Y, z)) && Open(new V3(to.X, to.Y, z), to)) { top = z; break; } } Path.Add(new V3(a.X, a.Y, top)); Path.Add(new V3(to.X, to.Y, top)); Path.Add(to);
    }
    protected bool Open(V3 a, V3 b) { V3 d = b - a, p = d.Unit.Perp, q = d.Unit.Cross(p); int n = (int)(d.Len/0.5) + 1; for (int i = 0; i <= n; i++) for (int k = 0; k < 5; k++) { V3 c = V3.Lerp(a, b, i/(double)n) + (k == 1 ? p : k == 2 ? -p : k == 3 ? q : k == 4 ? -q : V3.Zero)*0.9; if ((c - a).Len < 1.3 || (c - b).Len < 1.3) continue; if (W.Clear(c) < 0.3) return false; foreach (var g in W.GreenAt(c)) if ((g.P - c).Len < g.R + 0.3) return false; } return true; }
    protected bool Follow(double? face = null) { // true: arrived at the end
      if (Path.Count == 0) return true; while (step < Path.Count - 1 && (Path[step] - D.At.P).Len < By(1.6, 2.6)) step++; V3 w = Path[step] - D.At.P; bool end = step == Path.Count - 1; double l = w.Len, flat = Math.Sqrt(w.X*w.X + w.Y*w.Y), slow = end ? 0 : By(1.5, 5), v = Math.Min(By(5, 15), Math.Sqrt(slow*slow + 2*By(1.8, 4.5)*Math.Max(0, l - (end ? 0 : 1)))); if (end) v = Math.Min(v, l*By(0.9, 1.4)); if (flat < 1.5 && w.Z < 0) v = Math.Min(v, By(2.5, 6)); // straight down not too fast, the drone would fall into its own wash
      Vel(w.Unit*v, flat > 4 ? Math.Atan2(w.Y, w.X) : face ?? Head, V3.Zero, 0); return end && l < 1.2;
    }
    // cap for a wanted speed (world), direction of the nose, extra acceleration (for bends) and turn rate (rad/s, left positive). The same thinking as in Lessons.Tutor
    protected void Vel(V3 v, double yaw, V3 ff, double turn) {
      double[] c = Want; double head = Head, e = Math.IEEERemainder(yaw - head, 2*Math.PI); Quat face = Quat.Axis(V3.UZ, head);
      if (F.Mode == Mode.Angle) { V3 h = face.Inv*v, s = face.Inv*D.V, a = face.Inv*ff; c[1] = h.X/F.MaxSpeed/(h.X < 0 ? 0.35 : 1); double ay = Math.Clamp((h.Y - s.Y)*1.6 + a.Y, -7, 7), lean = -Math.Atan(ay/Spec.G)/(F.MaxTilt*Deg); c[4] = Math.Abs(lean) < 0.03 ? 0 : lean; c[5] = Math.Clamp(-(Math.Clamp(e*1.9, -1.8, 1.8) + turn)/(240*Deg), -0.7, 0.7); c[2] = Lever(Spec.Mass/4*(Spec.G + Math.Clamp((v.Z - D.V.Z)*2.6, -4, 5))); return; }
      V3 acc = v - D.V, tilt = new V3(acc.X*1.7 + ff.X, acc.Y*1.7 + ff.Y, 0); double most = By(6, 9); if (tilt.Len > most) tilt = tilt.Unit*most; V3 force = tilt + new V3(D.V.X, D.V.Y, 0)*0.22 + V3.UZ*(Spec.G + Math.Clamp(acc.Z*2.6 + ff.Z, -5, 9));
      V3 z = face.Inv*force.Unit, roll = V3.UZ.Cross(z); double q = roll.Len; roll = q < 1e-9 ? V3.Zero : roll*(Math.Atan2(q, z.Z)/q); double push = Math.Max(0, force.Dot(D.Up))*Spec.Mass/4, k = F.MaxRate*Deg;
      V3 w = (D.At.R.Inv*face*Quat.Exp(roll)).Unit.Log*4.5 + D.At.R.Inv*V3.UZ*(Math.Clamp(e*1.6, -2, 2) + turn) - new V3(D.Om.X, D.Om.Y, 0)*0.12; if (w.Len > 7.5) w = w.Unit*7.5; c[4] = w.X/k; c[3] = w.Y/k; c[5] = -w.Z/(F.MaxYaw*Deg); c[2] = Lever(push);
    }
    double Lever(double push) { double t = (Spec.Duty(push, D.Volt) - Spec.IdleDuty)/(1 - Spec.IdleDuty); return t > F.Hover ? Fc.Unsoft((t - F.Hover)/(1 - F.Hover)) : (t - F.Hover)/F.Hover; } // lift of the cap for a wanted thrust per motor
  }
}
