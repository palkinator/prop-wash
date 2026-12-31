// A race: countdown, laps through the gates of a course in their order, against recorded flights.
namespace Wash {
  using System; using System.Collections.Generic; using System.Globalization; using System.IO; using System.Text;

  // A recorded flight: pose of the drone at even steps of time from the start signal on, and the time of every gate passed.
  public class Flight {
    public const double Dt = 0.05; public string Name = "", Course = ""; public int Colour; public Mode Mode; public readonly List<Pose> Path = new List<Pose>(); public readonly List<double> Gates = new List<double>(), Laps = new List<double>(); public double Time; // Time: whole race; Laps: seconds of each lap; Path may go on after the finish
    public Pose At(double t) { int n = Path.Count; if (n == 0) return Pose.Identity; if (n == 1 || !(t > 0)) return Path[0]; double k = t/Dt; if (k >= n - 1) return Path[n-1]; int i = (int)k; return Pose.Lerp(Path[i], Path[i+1], k - i); }

    // ---------- file: "WF", version, number of flights, the flights, checksum. Places in millimetres (3 bytes each), attitude in 4 bytes, times in 0.1 ms ----------
    const byte Version = 1; const int Most = 32 << 20;
    static uint Sum(byte[] b, int n) { uint h = 2166136261; for (int i = 0; i < n; i++) h = (h ^ b[i])*16777619; return h; }
    static void Text(BinaryWriter w, string s) { var b = Encoding.UTF8.GetBytes(s ?? ""); int n = Math.Min(b.Length, 60); w.Write((byte)n); w.Write(b, 0, n); }
    static uint Tick(double t) { return double.IsFinite(t) ? (uint)Math.Clamp(Math.Round(t*1e4), 0, 4e9) : 0; }
    static void Mm(BinaryWriter w, double v) { int i = double.IsFinite(v) ? (int)Math.Clamp(Math.Round(v*1000), -8388000, 8388000) : 0; w.Write((byte)i); w.Write((byte)(i >> 8)); w.Write((byte)(i >> 16)); }
    static uint Pack(Quat r) { // the three smaller parts with 10 bits each and which one is missing
      double[] q = { r.W, r.X, r.Y, r.Z }; int m = 0; for (int i = 1; i < 4; i++) if (Math.Abs(q[i]) > Math.Abs(q[m])) m = i; uint u = (uint)m; double s = q[m] < 0 ? -1 : 1; for (int i = 0; i < 4; i++) if (i != m) u = u << 10 | (uint)Math.Clamp(Math.Round((double.IsFinite(q[i]) ? q[i]*s : 0)*Math.Sqrt(2)*511) + 511, 0, 1022); return u; }
    static Quat Unpack(uint u) { int m = (int)(u >> 30); double[] q = new double[4]; double sum = 0; for (int i = 3, shift = 0; i >= 0; i--) if (i != m) { q[i] = ((int)(u >> shift & 1023) - 511)/(511*Math.Sqrt(2)); sum += q[i]*q[i]; shift += 10; } q[m] = Math.Sqrt(Math.Max(0, 1 - sum)); return new Quat(q[0], q[1], q[2], q[3]).Unit; }
    public static void Save(Stream s, List<Flight> all) {
      var mem = new MemoryStream(); var w = new BinaryWriter(mem); w.Write((byte)'W'); w.Write((byte)'F'); w.Write(Version); w.Write((ushort)Math.Min(all.Count, 65535));
      for (int k = 0; k < all.Count && k < 65535; k++) { var f = all[k]; Text(w, f.Course); Text(w, f.Name); w.Write((byte)f.Colour); w.Write((byte)f.Mode); w.Write(Tick(f.Time)); int g = Math.Min(f.Gates.Count, 65535), l = Math.Min(f.Laps.Count, 255), n = Math.Min(f.Path.Count, 1000000); w.Write((ushort)g); w.Write((byte)l); w.Write(n); for (int i = 0; i < g; i++) w.Write(Tick(f.Gates[i])); for (int i = 0; i < l; i++) w.Write(Tick(f.Laps[i])); for (int i = 0; i < n; i++) { Pose p = f.Path[i]; Mm(w, p.P.X); Mm(w, p.P.Y); Mm(w, p.P.Z); w.Write(Pack(p.R)); } }
      w.Flush(); byte[] b = mem.GetBuffer(); int len = (int)mem.Length; s.Write(b, 0, len); s.Write(BitConverter.GetBytes(Sum(b, len)), 0, 4);
    }
    public static List<Flight> Load(Stream s) { // damaged file: empty list
      try { var mem = new MemoryStream(); var part = new byte[65536]; int n; while ((n = s.Read(part, 0, part.Length)) > 0) { mem.Write(part, 0, n); if (mem.Length > Most) return new List<Flight>(); } return Read(mem.ToArray(), null); } catch (Exception) { return new List<Flight>(); } }
    // only: just the flights of this course, null all
    public static List<Flight> Read(byte[] b, string only) {
      var none = new List<Flight>(); if (b == null || b.Length < 9 || b.Length > Most || b[0] != 'W' || b[1] != 'F' || b[2] != Version || Sum(b, b.Length - 4) != BitConverter.ToUInt32(b, b.Length - 4)) return none; int at = 3, end = b.Length - 4; var all = new List<Flight>();
      try {
        int count = BitConverter.ToUInt16(b, at); at += 2; Func<string> text = () => { int n = b[at++]; if (at + n > end) throw new InvalidDataException(); at += n; return Encoding.UTF8.GetString(b, at - n, n); }; Func<double> tick = () => { at += 4; return BitConverter.ToUInt32(b, at - 4)/1e4; }; Func<double> mm = () => { at += 3; return (b[at-3] | b[at-2] << 8 | (sbyte)b[at-1] << 16)/1000.0; };
        for (int k = 0; k < count; k++) {
          if (at >= end) return none; var f = new Flight { Course = text(), Name = text() }; if (at + 13 > end) return none; f.Colour = b[at++]; int mode = b[at++]; if (mode > 1) return none; f.Mode = (Mode)mode; f.Time = tick(); int g = BitConverter.ToUInt16(b, at), l = b[at+2], n = BitConverter.ToInt32(b, at + 3); at += 7; if (n < 0 || at + 4L*(g + l) + 13L*n > end) return none;
          if (only != null && f.Course != only) { at += 4*(g + l) + 13*n; continue; } f.Path.Capacity = n; for (int i = 0; i < g; i++) f.Gates.Add(tick()); for (int i = 0; i < l; i++) f.Laps.Add(tick()); for (int i = 0; i < n; i++) { V3 p = new V3(mm(), mm(), mm()); at += 4; f.Path.Add(new Pose(p, Unpack(BitConverter.ToUInt32(b, at - 4)))); } all.Add(f);
        }
        return at == end ? all : none;
      } catch (Exception) { return none; }
    }
  }

  public class CourseInfo { public string Id, Name, Text; public Where Where; public int Laps, Level; public double Length, Gold, Silver, Bronze; public Func<Course> Make;
    public double Slow = 1; public double Goal(int medal, Mode m) { double g = m == Mode.Angle ? Math.Round(Gold*Slow) : Gold; return medal == 3 ? g : medal == 2 ? m == Mode.Angle && Slow > 1 ? Math.Round(Math.Sqrt(g*Bronze)) : Silver : Bronze; } // time for a medal; Slow: where Angle can't be as quick as Acro, by how much its gold is longer
  } // Level 1 easy .. 5; Length of a lap in metres; times for the whole race in seconds

  public class Race : Challenge {
    public readonly CourseInfo Info; public readonly List<Flight> Rivals; public readonly Flight Best;           // Best: the player's own best race here in this way of steering, or null
    public int Lap = 1, Laps = 3, Done, Of, Place = 1, Misses; public double LapTime, LastLap = double.NaN, BestLap = double.NaN, Gap = double.NaN, ToBest = double.NaN; // Done of Of gates in the whole race; Gap: seconds behind (+) or ahead (-) of the rival next to the player at the last gate; ToBest: the same against Best
    public string GapName = ""; public readonly Flight Mine = new Flight { Name = "You" };                      // Mine: this race, being recorded; complete when Passed
    public double Limit { get { return Info.Bronze*4; } }                                                       // after this many seconds the race is over
    readonly Pose[] inv; readonly double[] reach; readonly int[] seen; bool astray;                             // gates turned round, once; their size; how many gates each rival has done by now; astray: the wanted gate has been missed and not been faced again
    public Race(CourseInfo info, Mode mode, List<Flight> rivals, Flight best) {
      Info = info; Mode = mode; Course = info.Make(); Id = info.Id; Title = info.Name; Laps = info.Laps; Of = Course.Order.Count*Laps; Start = Course.Start; Yaw = Course.Yaw; Count = 3; Stage = Stage.Count; Goal = "Get ready"; Aim();
      Rivals = new List<Flight>(); if (rivals != null) foreach (var r in rivals) if (r != null && r.Gates.Count == Of) Rivals.Add(r); Best = best != null && best.Gates.Count == Of ? best : null; seen = new int[Rivals.Count]; Mine.Mode = mode; Mine.Course = Id;
      int n = Course.Gates.Count; inv = new Pose[n]; reach = new double[n]; for (int i = 0; i < n; i++) { var g = Course.Gates[i]; inv[i] = g.At.Inv; double r = (g.Round ? g.W/2 : Math.Sqrt(g.W*g.W + g.H*g.H)/2) + 5; reach[i] = r*r; }
    }
    void Aim() { int n = Course.Order.Count; Target = Done < Of ? Course.Order[Done%n] : -1; Then = Done + 1 < Of ? Course.Order[(Done + 1)%n] : -1; Progress = Done/(double)Of; }
    static string S(double v, string f = "0.0") { return v.ToString(f, CultureInfo.InvariantCulture); }
    static string Clock(double t) { int m = (int)(t/60); return m > 0 ? m + ":" + S(t - 60*m, "00.0") : S(t) + " s"; }

    public override void Step(Drone d, Fc f, V3 before, double dt) {
      if (Stage == Stage.Count) { int c = (int)Math.Ceiling(Count); Count -= dt; if (Count <= 0) { Count = 0; Stage = Stage.Fly; Goal = ""; News.Enqueue("go"); Mine.Path.Add(d.At); } else if ((int)Math.Ceiling(Count) != c) News.Enqueue("count"); return; }
      if (Stage != Stage.Fly) return; Time += dt; LapTime += dt; if (Time >= Mine.Path.Count*Flight.Dt - 1e-9) Mine.Path.Add(d.At); V3 now = d.At.P;
      for (int i = 0; i < inv.Length; i++) {
        if (!((Course.Gates[i].At.P - now).Len2 < reach[i])) continue; int way = Course.Gates[i].Pass(before, now);
        if (i == Target) { if (way == 1) { Through(d); if (Stage != Stage.Fly) return; break; } double x0 = (inv[i]*before).X, x1 = (inv[i]*now).X; if (way == -1) Miss(true); else if (x0 < 0 && x1 >= 0) Miss(false); else if (x1 < -1.5) astray = false; }
        else if (way != 0 && !Same(i, Target) && (Done == 0 || !Same(i, Course.Order[(Done - 1)%Course.Order.Count]))) { astray = false; Miss(false); } // turning back through the last one is allowed
      }
      Standing(); if (Time > Limit) { Stage = Stage.Done; Passed = false; Stars = 0; Goal = ""; Target = Then = -1; Result = "Time is up after " + Clock(Time) + ", " + Done + " of " + Of + " gates done"; News.Enqueue("fail"); }
    }
    bool Same(int i, int j) { return i == j || (Course.Gates[i].At.P - Course.Gates[j].At.P).Len2 < 1; } // one opening may be two gates, there and back
    void Miss(bool wrongWay) { string n = Course.Gates[Target].Name; if (astray && !wrongWay) return; if (!astray) { Misses++; News.Enqueue("miss"); } astray = true; Goal = wrongWay ? "Gate " + n + " from the other side" : "Back to gate " + n; }
    void Through(Drone d) {
      int n = Course.Order.Count; Done++; astray = false; Goal = ""; Mine.Gates.Add(Time); News.Enqueue("gate"); Gap = double.NaN; GapName = ""; foreach (var r in Rivals) { double g = Time - r.Gates[Done-1]; if (!(Math.Abs(Gap) <= Math.Abs(g))) { Gap = g; GapName = r.Name; } } if (Best != null) ToBest = Time - Best.Gates[Done-1];
      if (Done%n == 0) { LastLap = LapTime; if (!(BestLap <= LapTime)) BestLap = LapTime; Mine.Laps.Add(LapTime); LapTime = 0; if (Done < Of) Lap++; News.Enqueue("lap"); } Aim(); if (Done < Of) return;
      Stage = Stage.Done; Passed = true; Mine.Time = Time; Mine.Path.Add(new Pose(d.At.P + d.V*(Mine.Path.Count*Flight.Dt - Time), d.At.R)); /* the last pose belongs to the next even step of time, not to the finish */ Standing(); Stars = Time <= Info.Goal(3, Mode) ? 3 : Time <= Info.Goal(2, Mode) ? 2 : Time <= Info.Goal(1, Mode) ? 1 : 0; News.Enqueue("done");
      Result = Clock(Time) + ", best lap " + Clock(BestLap) + (Rivals.Count > 0 ? ", place " + Place + " of " + (Rivals.Count + 1) : "") + (Misses == 0 ? ", no gate missed" : Misses == 1 ? ", 1 gate missed" : ", " + Misses + " gates missed");
    }
    // more gates done is ahead; with the same number the one who did the last of them earlier
    void Standing() { int p = 1; for (int i = 0; i < seen.Length; i++) { var g = Rivals[i].Gates; while (seen[i] < g.Count && g[seen[i]] <= Time) seen[i]++; if (seen[i] > Done || seen[i] == Done && Done > 0 && g[Done-1] < Mine.Gates[Done-1]) p++; } Place = p; }

    // after a crash: just behind the gate passed last, or above the start, facing the next one
    public override void Back(Drone d, out V3 at, out double yaw) {
      astray = false; int n = Course.Order.Count; Gate last = Done > 0 ? Course.Gates[Course.Order[(Done - 1)%n]] : null; V3 p = last == null ? new V3(Start.X, Start.Y, Course.H(Start.X, Start.Y) + 2) : last.At.P; bool found = last == null && Free(d.W, p);
      if (last != null) { bool flat = Math.Abs(last.At.X.Z) < 0.7; foreach (double far in new[] { 2.0, 2.5, 1.5, 3.0, 3.5, 1.2, 4.0, 5.0 }) { foreach (double side in new[] { 0, 0.7, -0.7, 1.4, -1.4 }) { V3 q = last.At*new V3(far, side, 0); double g = Course.H(q.X, q.Y); if (flat) q.Z = Math.Max(q.Z, g + 1.2); else if (q.Z < g + 0.9) continue; if (Free(d.W, q)) { p = q; found = true; break; } } if (found) break; } }
      for (double r = 0; !found && r < 12; r += 0.5) for (int k = 0; k < 12 && !found; k++) { V3 q = p + new V3(r*Math.Cos(k*Math.PI/6), r*Math.Sin(k*Math.PI/6), r*0.5); q.Z = Math.Max(q.Z, Course.H(q.X, q.Y) + 1.2); if (Free(d.W, q)) { p = q; found = true; } }
      yaw = Yaw; if (Target >= 0) { V3 to = Course.Gates[Target].At.P - p; if (to.X*to.X + to.Y*to.Y > 0.25) yaw = Math.Atan2(to.Y, to.X); } at = new V3(p.X, p.Y, p.Z - Course.H(p.X, p.Y));
    }
    static bool Free(World w, V3 p) { if (w.Clear(p) < 0.47 || w.Clear(p - V3.UZ*0.4) < 0.46) return false; foreach (var g in w.GreenAt(p)) if ((g.P - p).Len < g.R + 0.32) return false; return true; } // as strict as Main.Lift, so that it stays where it is
  }
}
