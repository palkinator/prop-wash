// Automatic racing pilot: a smooth line through all gates that are left, the speed on it from its curvature, and a hand that is late and trembles a little.
// It moves nothing but the cap (Fc.Cap). It records the opponents, tests the courses and flies races in the tests of the program.
//   Acro    turn rates and throttle, tilts as far as the turn needs
//   Angle   forward slide for the speed, lean for the turn, twist keeps the nose along the way
namespace Wash {
  using System; using System.Collections.Generic;

  public class Racer : Coach {
    readonly Place m; readonly Drone d; readonly Fc f; readonly Race r; readonly Random rnd; readonly double[] hand = new double[6], tremor = new double[6], sum = new double[6]; readonly Queue<double[]> late = new Queue<double[]>(); readonly Queue<double[]> old = new Queue<double[]>();
    public readonly double Skill; public double Delay, Lag, Shake; public V3 Home; public bool Rests { get; private set; } public int Plans { get; private set; } public string Why = ""; // Home: where it lands after the race; Rests: it has landed there; Plans: how often it had to think of a new way
    readonly double top, side, push, stop, jerk, room, wait; double clock, still, yawWant, turnRate, care = 1, calm; V3 lastP, accel, lastV; Quat lastR = Quat.Identity; V3 swing; bool fresh = true, homing;
    readonly bool town;   // in the city the way between two gates is looked for on a grid when a wall is in between; on the meadow the line is drawn as ever, so that the old opponents can be recorded again and come out the same
    // the line: points, direction, curvature, speed; mark: index in it of every gate still to come
    V3[] p = new V3[0], t, k; double[] v, w; readonly List<int> mark = new List<int>(); int at, first; V3 trim;
    public IReadOnlyList<V3> Line { get { return p; } }

    // skill 0: careful beginner, about 6 m/s; 1: very good, up to 19 m/s (Angle 15)
    public Racer(Place m, Drone d, Fc f, Race r, double skill, int seed) {
      this.m = m; town = m.Where == Where.City; this.d = d; this.f = f; this.r = r; Skill = skill = Math.Clamp(skill, -0.12, 1.2); rnd = new Random(seed*7919 + 17); Func<double, double, double> by = (a, b) => a + (b - a)*skill; bool angle = f.Mode == Mode.Angle;
      Delay = by(0.15, 0.09); Lag = by(0.07, 0.045); Shake = by(0.030, 0.012); top = by(6.2, angle ? 15 : 19); side = by(4.5, angle ? 9.5 : 21); push = by(2.5, angle ? 7 : 12); stop = by(2.5, angle ? 6 : 10); jerk = by(12, angle ? 32 : 110); room = by(0.95, 0.62); wait = by(0.42, 0.20) + 0.12*rnd.NextDouble(); Home = d.At.P; lastP = d.At.P; yawWant = Fc.Yaw(d.At.R);
    }

    // ---------- the line ----------
    struct Way { public V3 P, Dir; public Gate G; } // Dir zero: free
    static Way At(V3 p, V3 dir = default(V3)) { return new Way { P = p, Dir = dir }; }
    V3 Up(V3 a) { return new V3(a.X, a.Y, r.Course.H(a.X, a.Y) + a.Z); }
    double Near(V3 q, double far, out V3 n) { // distance to the next solid thing or leaves, up to about a metre and a half
      double best = far; n = V3.Zero; for (int i = 0; i < 5; i++) { V3 c = q + new V3(i == 1 ? 1 : i == 2 ? -1 : 0, i == 3 ? 1 : i == 4 ? -1 : 0, 0); V3 e; foreach (var s in m.SolidsAt(c)) { if (q.X < s.Lo.X - far || q.X > s.Hi.X + far || q.Y < s.Lo.Y - far || q.Y > s.Hi.Y + far || q.Z < s.Lo.Z - far || q.Z > s.Hi.Z + far) continue; double a = s.Dist(q, out e); if (a < best) { best = a; n = e; } } foreach (var g in m.GreenAt(c)) { V3 o = q - g.P; double a = o.Len - g.R; if (a < best) { best = a; n = o.Unit; } } } return best;
    }
    double Open(V3 a, V3 b) { double c = 9; V3 n; int s = (int)((b - a).Len/0.4) + 1; for (int i = 0; i <= s; i++) { V3 q = V3.Lerp(a, b, i/(double)s); c = Math.Min(c, Math.Min(Near(q, 1.4, out n), q.Z - r.Course.H(q.X, q.Y))); } return c; }
    void Plan() {
      Plans++; var way = new List<Way>(); V3 here = d.At.P; double speed = d.V.Len; mark.Clear(); at = 0; first = r.Done; trim = V3.Zero; fresh = true; bool low = f.Landed || d.Ground < 0.4; way.Add(At(here, low ? V3.Zero : speed > 1.5 ? d.V.Unit : V3.Zero));
      if (homing) { V3 away = speed > 1 ? new V3(d.V.X, d.V.Y, 0).Unit : d.At.X, home = new V3(Home.X, Home.Y, 0), turn = here + away*9 + V3.UZ*2.5; if ((home - new V3(here.X, here.Y, 0)).Len > 14) way.Add(At(turn)); if (town && way.Count > 1 && Open(turn, turn) < 0.8) way.RemoveAt(1); V3 over = Up(home + V3.UZ*3); for (int i = 0; i < 12 && Open(over, over) < 0.6; i++) over.Z += 0.5; way.Add(At(over)); way.Add(At(Up(home + V3.UZ*0.05), -V3.UZ)); if (town) Around(way, way.Count - 2); Draw(way); return; }
      V3 off; if (town && !low && Near(here, 0.6, out off) < 0.35) way.Add(At(here + off*0.8)); // pressed against a wall or a ceiling: first away from it
      var c = r.Course; int n = c.Order.Count; if (low) { V3 nose = new V3(d.At.X.X, d.At.X.Y, 0).Unit; way.Add(At(town && d.Ground > 0.4 ? here + nose*1.2 + V3.UZ : Up(new V3(here.X, here.Y, 1.0) + nose*1.2))); }
      for (int i = r.Done; i < r.Of; i++) {
        var g = c.Gates[c.Order[i%n]]; if (i == r.Done) { V3 q = g.At.Inv*here; if (i > 0 && !astray(q, g) || i == 0) { V3[] via; if (c.Via.TryGetValue(i == 0 ? -1 : (i - 1)%n, out via) && (Plans < 2 || Fits(here, i))) foreach (var a in via) way.Add(At(Up(a))); } else Round(way, g, here); }
        else { V3[] via; if (c.Via.TryGetValue((i - 1)%n, out via)) foreach (var a in via) way.Add(At(Up(a))); }
        double slack = 0.32*(1 - Math.Clamp(Skill, 0, 1)); way.Add(new Way { P = g.At*new V3(0, (rnd.NextDouble() - 0.5)*slack*g.W/2.2, (rnd.NextDouble() - 0.5)*slack), Dir = g.At.X, G = g });
      }
      var z = c.Gates[c.Order[n-1]]; V3 end = z.At*new V3(12, 0, 0); end.Z = Math.Max(end.Z, r.Course.H(end.X, end.Y) + 2.5); for (double l = 10; town && l > 1 && Open(z.At.P, end) < 0.8; l -= 2) end = z.At*new V3(l, 0, 0); way.Add(At(end)); if (town) Around(way, way.Count - 1); Draw(way);
    }
    static bool astray(V3 q, Gate g) { return q.X > -2.5 && Math.Sqrt(q.Y*q.Y + q.Z*q.Z) < 14; } // no longer enough way in front of the gate
    bool Fits(V3 here, int i) { var c = r.Course; int n = c.Order.Count; var last = c.Gates[c.Order[(i + n - 1)%n]]; return (last.At.P - here).Len < 6; } // the points on the way only help from the last gate on
    // back in front of a gate, around its frame, whichever way is free
    void Round(List<Way> way, Gate g, V3 here) {
      if (town) { V3 to = g.At*new V3(-2, 0, 0); double most = -1; foreach (double far in new[] { 6.0, 4.5, 3.0, 8.0 }) { V3 b = g.At*new V3(-far, 0, 0); double free = Math.Min(1, Open(b, g.At.P)); if (free > most + 0.05) { most = free; to = b; } } way.Add(At(to, g.At.X)); return; } // the grid finds the way there
      double best = -1e9; V3 a0 = V3.Zero, b0 = V3.Zero; double y = g.W/2 + 1.8, z = g.H/2 + 1.8; foreach (double far in new[] { 7.0, 5.0, 3.5 }) foreach (var o in new[] { new V3(0, 0, z), new V3(0, y, 0.3), new V3(0, -y, 0.3), new V3(0, y, z), new V3(0, -y, z), new V3(0, 0, z + 2.6) }) { V3 a = g.At*(o + new V3(-0.5, 0, 0)), b = g.At*new V3(-far, o.Y*0.3, 0.2); b.Z = Math.Max(b.Z, r.Course.H(b.X, b.Y) + 1.0); a.Z = Math.Max(a.Z, r.Course.H(a.X, a.Y) + 1.0); double score = Math.Min(1.1, Math.Min(Open(here, a), Math.Min(Open(a, b), Open(b, g.At.P))))*20 - (a - here).Len - (b - a).Len*0.5 + far*0.6; if (score > best) { best = score; a0 = a; b0 = b; } }
      V3 q = g.At.Inv*here; if (q.X > 0.3) way.Add(At(a0)); way.Add(At(b0));
    }
    // ---------- the way round walls, roofs and bridges: the shortest one on a grid of one metre that keeps its distance, then only its corners ----------
    const double Tight = 0.62; readonly Dictionary<long, double> free = new Dictionary<long, double>();
    void Around(List<Way> way, int last) { // last: the points up to this one
      for (int i = last; i > 0; i--) { Way a = way[i-1], b = way[i]; V3 p = a.P + a.Dir*(a.G != null ? 1.5 : 0), q = b.P - b.Dir*(b.G != null ? 1.5 : 0); if (Open(p, q) >= Tight) continue; var mid = Seek(p, q); if (mid != null) for (int j = mid.Count - 1; j >= 0; j--) way.Insert(i, At(mid[j])); }
    }
    double Room(V3 q) { long key = ((long)(int)Math.Round(q.X*2) + 4096) << 40 | ((long)(int)Math.Round(q.Y*2) + 4096) << 20 | (long)((int)Math.Round(q.Z*2) + 4096); double c; if (free.TryGetValue(key, out c)) return c; V3 n; return free[key] = Math.Min(Near(q, 2.0, out n), (q.Z - r.Course.H(q.X, q.Y))*1.2); }
    List<V3> Seek(V3 a, V3 b) {
      free.Clear(); var open = new PriorityQueue<(int X, int Y, int Z), double>(); var cost = new Dictionary<(int, int, int), double>(); var from = new Dictionary<(int, int, int), (int, int, int)>(); Func<(int X, int Y, int Z), V3> at = c => a + new V3(c.X, c.Y, c.Z); (int, int, int) zero = (0, 0, 0), best = zero; cost[zero] = 0; open.Enqueue(zero, (b - a).Len); double near = 1e9; bool there = false;
      for (int n = 0; n < 250000 && open.Count > 0; n++) {
        var c = open.Dequeue(); V3 q = at(c); double left = (b - q).Len, here = cost[c]; if (left < near) { near = left; best = c; } if (left < 1.8 && Open(q, b) >= Math.Min(Tight, Open(b, b))) { best = c; there = true; break; }
        for (int x = -1; x <= 1; x++) for (int y = -1; y <= 1; y++) for (int z = -1; z <= 1; z++) { if (x == 0 && y == 0 && z == 0) continue; var e = (c.X + x, c.Y + y, c.Z + z); V3 o = at(e); double wide = Room(o); if (wide < Tight + 0.15 && (o - a).Len > 2) continue; if (wide < 0.2) continue; double l = Math.Sqrt(x*x + y*y + z*z*1.6), sum = here + l*(1 + 0.8*Math.Max(0, 2.0 - wide)), old; if (cost.TryGetValue(e, out old) && old <= sum) continue; cost[e] = sum; from[e] = c; open.Enqueue(e, sum + (b - o).Len); }
      }
      if (!there) { Lost++; return null; } var all = new List<V3> { b }; for (var c = best; ; c = from[c]) { all.Add(at(c)); if (c == zero) break; } all.Reverse(); var res = new List<V3>(); int i = 0; while (i < all.Count - 1) { int j = all.Count - 1; while (j > i + 1 && Open(all[i], all[j]) < Tight + 0.1) j--; i = j; if (i < all.Count - 1) res.Add(all[i]); } return res;
    }
    public int Lost { get; private set; } // how often no way was found

    void Draw(List<Way> way) {
      int n = way.Count; var dir = new V3[n]; for (int i = 0; i < n; i++) { V3 a = i > 0 ? (way[i].P - way[i-1].P) : V3.Zero, b = i < n - 1 ? way[i+1].P - way[i].P : V3.Zero; dir[i] = way[i].Dir.Len > 0.5 ? way[i].Dir : a.Len < 0.01 ? b.Unit : b.Len < 0.01 ? a.Unit : (a.Unit*b.Len + b.Unit*a.Len).Unit; if (dir[i].Len < 0.5) dir[i] = d.At.X; }
      var pts = new List<V3> { way[0].P }; var hold = new List<int> { 0 }; const double step = 0.4;
      for (int i = 0; i + 1 < n; i++) { // a curve from point to point, long enough to turn in
        V3 a = way[i].P, b = way[i+1].P, c = b - a; double l = c.Len, turn = l < 0.05 ? 0 : Math.Acos(Math.Clamp(dir[i].Dot(c)/l, -1, 1)) + Math.Acos(Math.Clamp(dir[i+1].Dot(c)/l, -1, 1)), len = l + (2.2 + 1.6*Math.Clamp(Skill, 0, 1))*Math.Max(0, turn - 0.6); int s = Math.Max(3, (int)Math.Round(len/step));
        for (int j = 1; j <= s; j++) { double u = j/(double)s, u2 = u*u, u3 = u2*u; pts.Add(a*(2*u3 - 3*u2 + 1) + dir[i]*(len*(u3 - 2*u2 + u)) + b*(-2*u3 + 3*u2) + dir[i+1]*(len*(u3 - u2))); } hold.Add(pts.Count - 1); }
      p = pts.ToArray(); int e = p.Length; var kind = new int[e]; for (int i = 0; i < n; i++) if (way[i].G == null) kind[hold[i]] = i == 0 || i == n - 1 ? 2 : 1; else mark.Add(hold[i]); if (homing) for (int i = hold[n-2]; i < e; i++) kind[i] = 2;
      for (int it = 0; it < 360; it++) { // draw it smooth like a bent rod, away from everything solid, through the openings
        for (int i = 2; i < e - 2; i++) if (kind[i] == 0) p[i] += ((p[i-1] + p[i+1])*4 - p[i-2] - p[i+2] - p[i]*6)*(1/6.0*0.85); else if (kind[i] == 1) p[i] += ((p[i-1] + p[i+1])*4 - p[i-2] - p[i+2] - p[i]*6)*(1/6.0*0.35);
        if (it%6 == 0) for (int i = 2; i < e - 1; i++) { if (kind[i] == 2) continue; V3 nn; double q = Near(p[i], room, out nn); if (q < room) p[i] += nn*Math.Min(0.3, (room - q)*0.5); double g = r.Course.H(p[i].X, p[i].Y) + 0.55 + 0.35*room; if (p[i].Z < g && i > 6) p[i].Z = g; }
        for (int j = 0; j < n; j++) { var g = way[j].G; if (g == null) continue; double my = Math.Max(0.12, g.W/2 - room), mz = Math.Max(0.12, g.H/2 - room); for (int o = -2; o <= 2; o++) { int i = hold[j] + o; if (i < 2 || i > e - 2) continue; V3 q = g.At.Inv*p[i]; if (o == 0) q.X = 0; if (g.Round) { double l = Math.Sqrt(q.Y*q.Y + q.Z*q.Z); if (l > my) { q.Y *= my/l; q.Z *= my/l; } } else { q.Y = Math.Clamp(q.Y, -my, my); q.Z = Math.Clamp(q.Z, -mz, mz); } p[i] = g.At*q; } }
      }
      Pace();
    }
    // how fast each point can be flown: thrust, tilt and quickness of the hand set the limit in the bends, then the ways to speed up and to slow down
    void Pace() {
      int e = p.Length; t = new V3[e]; k = new V3[e]; v = new double[e]; w = new double[e]; var ds = new double[e]; for (int i = 0; i + 1 < e; i++) ds[i] = Math.Max(0.02, (p[i+1] - p[i]).Len);
      for (int i = 0; i < e; i++) { int a = Math.Max(0, i - 1), b = Math.Min(e - 1, i + 1); t[i] = (p[b] - p[a]).Unit; if (t[i].Len < 0.5) t[i] = i > 0 ? t[i-1] : d.At.X; } for (int i = 1; i + 1 < e; i++) k[i] = (t[i+1] - t[i-1])/(ds[i-1] + ds[i]); for (int s = 0; s < 3; s++) { V3 last = k[0]; for (int i = 1; i + 1 < e; i++) { V3 now = k[i]; k[i] = last*0.25 + now*0.5 + k[i+1]*0.25; last = now; } }
      bool angle = f.Mode == Mode.Angle; double most = angle ? Math.Min(top, f.MaxSpeed*0.96) : top, tilt = angle ? Math.Tan(Math.Min(48, f.MaxTilt - 6)*Math.PI/180) : 3.2;
      for (int i = 0; i < e; i++) { double s = most, c = k[i].Len, dk = i > 1 && i + 2 < e ? (k[i+1] - k[i-1]).Len/(ds[i-1] + ds[i]) : 0; if (c > 1e-6) s = Math.Min(s, Math.Sqrt(side/c)); if (dk > 1e-6) s = Math.Min(s, Math.Pow(jerk/dk, 1/3.0)); if (t[i].Z < -0.3) s = Math.Min(s, 3.0 + (angle ? 2 : 6)*Math.Clamp(Skill, 0, 1) + (angle ? 3 : 4)*(1 + t[i].Z)); for (int q = 0; q < 40; q++) { V3 F = k[i]*(s*s) + V3.UZ*Spec.G; double h = Math.Sqrt(F.X*F.X + F.Y*F.Y); if (F.Z > (angle ? 5.5 : 2.0) && h < tilt*F.Z) break; s *= 0.95; } if (mark.Count > 0 && i < mark[0] + 4) s *= care; v[i] = Math.Max(1.2, s); } // after a miss slower up to the gate
      if (homing) for (int i = e - 1; i >= 0; i--) { double left = (p[e-1] - p[i]).Len; v[i] = Math.Min(v[i], t[i].Z < -0.8 && left < 3.2 ? 0.55 + 0.35*left : Math.Sqrt(1.2 + 3*Math.Max(0, left - 3))); }
      v[0] = Math.Max(1.5, Math.Min(d.V.Len + 1, most)); for (int i = 0; i + 1 < e; i++) { double a = push*Math.Sqrt(Math.Max(0.08, 1 - Math.Pow(v[i]*v[i]*k[i].Len/side, 2))); v[i+1] = Math.Min(v[i+1], Math.Sqrt(v[i]*v[i] + 2*a*ds[i])); } for (int i = e - 2; i >= 0; i--) { double a = stop*Math.Sqrt(Math.Max(0.08, 1 - Math.Pow(v[i+1]*v[i+1]*k[i+1].Len/side, 2))); v[i] = Math.Min(v[i], Math.Sqrt(v[i+1]*v[i+1] + 2*a*ds[i])); }
      for (int i = 0; i + 1 < e; i++) w[i] = (v[i+1]*v[i+1] - v[i]*v[i])/(2*ds[i]);
    }

    // ---------- the hand ----------
    public override void Act(double dt) {
      var c = new double[6]; clock = r.Stage == Stage.Count ? 0 : clock + dt; bool jump = (d.At.P - lastP).Len > 0.4; lastP = d.At.P; if (jump) { late.Clear(); Array.Clear(sum, 0, 6); Array.Clear(hand, 0, 6); lastV = d.V; accel = V3.Zero; }
      accel += ((d.V - lastV)/dt - accel)*Math.Min(1, dt/0.03); lastV = d.V;
      if (r.Stage != Stage.Count && clock > wait && !f.Off) {
        if (r.Stage == Stage.Done && !homing) { homing = true; Plan(); }
        if (!Rests) { if (p.Length == 0 || jump) Plan(); Fly(c, dt); }
      }
      for (int i = 0; i < 6; i++) c[i] = Math.Clamp(c[i], -1, 1); late.Enqueue(c); for (int i = 0; i < 6; i++) sum[i] += c[i]; double[] want = c; while (late.Count > Math.Max(1, Delay/dt)) { want = late.Dequeue(); for (int i = 0; i < 6; i++) sum[i] -= want[i]; }
      for (int i = 0; i < 6; i++) { tremor[i] += -tremor[i]*dt/0.12 + Shake*Math.Sqrt(2*dt/0.12)*World.Normal(rnd); hand[i] += (want[i] - hand[i])*(1 - Math.Exp(-dt/Lag)); bool idle = r.Stage == Stage.Count || Rests || clock <= wait; f.Cap[i] = idle ? 0 : Math.Clamp(hand[i] + tremor[i]*(0.4 + Math.Abs(hand[i])), -1, 1); }
    }
    void Fly(double[] c, double dt) {
      bool angle = f.Mode == Mode.Angle; const double deg = Math.PI/180; double tau = Delay + Lag + (angle ? 0.11 : 0.05); V3 q = d.At.P + d.V*tau + accel*(0.35*tau*tau), u = d.V + accel*(0.6*tau); // where it will be when the hand has moved
      if (f.Landed) { if (homing && at > p.Length/2) { Rests = true; return; } c[2] = 0.45; if (d.Ground > 0.3 && !town) c[2] = 0; return; /* in the city it may stand on a roof */ }
      double best = 1e9; int from = at; for (int i = from; i < Math.Min(p.Length, from + 14); i++) { double l = (p[i] - q).Len2; if (l < best) { best = l; at = i; } } V3 off = p[at] - q; off -= t[at]*off.Dot(t[at]);
      int gone = r.Done - first; if (gone > 0) care = 1; bool lost = !homing && r.Stage == Stage.Fly && gone >= 0 && gone < mark.Count && (d.At.P - p[mark[gone]]).Dot(t[mark[gone]]) > 0.5 && at > mark[gone] + 2 && (d.At.P - p[mark[gone]]).Len > 0.8; still = d.V.Len < 0.4 ? still + dt : 0;
      calm -= dt; if (lost || off.Len > 3.5 && calm < 0 || still > 1.5 || !homing && at >= p.Length - 2) { still = 0; if (homing && at >= p.Length - 2) { } else { Why = lost ? "gate missed" : off.Len > 3.5 ? "off the line by " + off.Len.ToString("0.0") : "stands still"; care = Math.Max(0.35, care*0.65); Plan(); off = V3.Zero; calm = 0.7; } }
      if (homing && at >= p.Length - 3 && d.Ground < 0.20) { c[2] = -0.7; return; } // the last hand's breadth
      V3 dir = t[at]; double run = u.Len, vv = Math.Min(run*run, v[at]*v[at]*1.3); int next = Math.Min(p.Length - 1, at + 1 + (int)(run*0.10/0.4)); V3 a = k[at]*vv + dir*w[at], ev = dir*v[at] - u; double kp = angle ? 4.0 : 6.0, kd = angle ? 2.8 : 3.6; if (off.Len > 1.5) off = off.Unit*1.5;
      trim += off*(dt*1.2); if (trim.Len > 1.5) trim = trim.Unit*1.5; a += off*kp + ev*kd + trim + u*(0.12 + 0.012*run); double cap = side*1.35 + 3; V3 flat = new V3(a.X, a.Y, 0); if (flat.Len > cap) flat = flat.Unit*cap; V3 F = new V3(flat.X, flat.Y, Math.Clamp(a.Z, -Spec.G + 1.5, 3*Spec.G) + Spec.G); double lim = angle ? Math.Tan((f.MaxTilt - 4)*deg) : 4.5; if (flat.Len > lim*F.Z) { flat = flat.Unit*(lim*F.Z); F = new V3(flat.X, flat.Y, F.Z); }
      // the nose along the way, a little ahead
      V3 look = t[Math.Min(p.Length - 1, at + 2 + (int)(run*0.22/0.4))]; if (look.X*look.X + look.Y*look.Y > 0.12) { double wish = Math.Atan2(look.Y, look.X), e0 = Math.IEEERemainder(wish - yawWant, 2*Math.PI), rate = Math.Clamp(e0*7, -(angle ? 3.4 : 5.0), angle ? 3.4 : 5.0); turnRate += (rate - turnRate)*Math.Min(1, dt/0.06); } else turnRate *= 1 - Math.Min(1, dt/0.06); yawWant += turnRate*dt;
      double yaw = Fc.Yaw(d.At.R); if (fresh) { yawWant += Math.IEEERemainder(yaw - yawWant, 2*Math.PI); }
      if (angle) {
        yaw += -(sum[5]*dt + hand[5]*Lag)*240*deg; double e = Math.IEEERemainder(yawWant - yaw, 2*Math.PI); Quat face = Quat.Axis(V3.UZ, yaw); V3 go = face.Inv*(dir*v[at] + off*1.6 + dir*(w[at]*0.30)), h = face.Inv*F; c[5] = -(e*3.5 + turnRate)/(240*deg); c[1] = go.X/(f.MaxSpeed*(go.X < 0 ? 0.35 : 1)); c[4] = Math.Atan2(-h.Y, F.Z)/(f.MaxTilt*deg);
c[2] = Lift(Math.Max(0.4, F.Z)*Spec.Mass/4); fresh = false; return;
      }
      { Quat face = Quat.Axis(V3.UZ, yawWant); V3 z = face.Inv*F.Unit, lean = V3.UZ.Cross(z); double s = lean.Len; lean = s < 1e-9 ? V3.Zero : lean*(Math.Atan2(s, z.Z)/s); Quat want = (face*Quat.Exp(lean)).Unit; double kr = f.MaxRate*deg, ky = f.MaxYaw*deg;
        if (fresh) { lastR = want; swing = V3.Zero; fresh = false; } V3 move = (lastR.Inv*want).Unit.Log/dt; if (move.Len > 14) move = move.Unit*14; swing += (move - swing)*Math.Min(1, dt/0.05); lastR = want;
        V3 due = new V3((sum[4]*dt + hand[4]*Lag)*kr, (sum[3]*dt + hand[3]*Lag)*kr, -(sum[5]*dt + hand[5]*Lag)*ky); Quat then = (d.At.R*Quat.Exp(due)).Unit; V3 err = (then.Inv*want).Unit.Log, o = err*(5.5 + 2.5*Math.Clamp(Skill, 0, 1)) + swing*0.8; if (o.Len > 9) o = o.Unit*9;
        c[4] = o.X/kr; c[3] = o.Y/kr; c[5] = -o.Z/ky; c[2] = Lift(Math.Max(0.2, F.Dot(then*V3.UZ))*Spec.Mass/4); }
    }
    // where the cap has to be lifted to for this thrust of one motor
    double Lift(double force) { double x = (Spec.Duty(force, d.Volt) - Spec.IdleDuty)/(1 - Spec.IdleDuty); return f.Hold ? (x - f.Level)*5 : x > f.Hover ? Fc.Unsoft((x - f.Hover)/(1 - f.Hover)) : (x - f.Hover)/f.Hover; }
  }
}
