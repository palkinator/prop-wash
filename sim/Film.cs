// A filmed flight: everything that is needed to see and hear it again from any side. The drone 100 times a second; what drives, flies and
// lies around 20 times a second and only when it has changed. All values are whole numbers in columns, in memory and in the file alike.
namespace Wash {
  using System; using System.Collections.Generic; using System.IO; using System.IO.Compression; using System.Text;

  // Rows of whole numbers, each with the tick it belongs to. A row that says the same as the last one is not kept.
  public class Track {
    public readonly int Wide; public int N; int[] data = new int[0], ticks = new int[0]; public Track(int wide) { Wide = wide; }
    public int Tick(int row) { return ticks[row]; } public int this[int row, int col] { get { return data[row*Wide + col]; } } public ReadOnlySpan<int> Row(int row) { return new ReadOnlySpan<int>(data, row*Wide, Wide); }
    public void Add(int tick, ReadOnlySpan<int> v, bool always = false) {
      if (!always && N > 0 && v.SequenceEqual(Row(N - 1))) return; if (N == ticks.Length) { int n = Math.Max(64, N*2); Array.Resize(ref ticks, n); Array.Resize(ref data, n*Wide); } ticks[N] = tick; v.CopyTo(new Span<int>(data, N*Wide, Wide)); N++; }
    int near; public int Find(int tick) { // last row at or before this tick, -1: none yet
      if (N == 0 || tick < ticks[0]) return -1; int k = Math.Clamp(near, 0, N - 1); if (ticks[k] <= tick) { for (int i = 0; i < 3; i++) { if (k == N - 1 || ticks[k + 1] > tick) return near = k; k++; } } int a = 0, b = N - 1; while (a < b) { int m = (a + b + 1)/2; if (ticks[m] <= tick) a = m; else b = m - 1; } return near = a; }
    public void Drop(int before) { // forgets what was before this tick and counts from there
      int k = Math.Max(0, Find(before)); Array.Copy(data, k*Wide, data, 0, (N - k)*Wide); Array.Copy(ticks, k, ticks, 0, N - k); N -= k; for (int i = 0; i < N; i++) ticks[i] = Math.Max(0, ticks[i] - before); near = 0; }

    // file: ticks as steps, then every column as the change of its change, in as few bytes as needed; what moves evenly becomes a row of zeros
    static void Put(Stream s, long v) { ulong u = (ulong)(v << 1 ^ v >> 63); while (u > 127) { s.WriteByte((byte)(u | 128)); u >>= 7; } s.WriteByte((byte)u); }
    static long Get(byte[] b, ref int at) { ulong u = 0; for (int shift = 0; shift < 64; shift += 7) { byte c = b[at++]; u |= (ulong)(c & 127) << shift; if (c < 128) return (long)(u >> 1) ^ -(long)(u & 1); } throw new InvalidDataException(); }
    public void Save(Stream s) { Put(s, N); int last = -1; for (int i = 0; i < N; i++) { Put(s, ticks[i] - last - 1); last = ticks[i]; } for (int c = 0; c < Wide; c++) { long a = 0, d = 0; for (int i = 0; i < N; i++) { long v = data[i*Wide + c]; Put(s, v - a - d); d = i == 0 ? 0 : v - a; a = v; } } }
    public static Track Load(int wide, byte[] b, ref int at) {
      long n = Get(b, ref at); if (n < 0 || n > b.Length) throw new InvalidDataException(); var t = new Track(wide) { N = (int)n, ticks = new int[n], data = new int[n*wide] }; long last = -1; for (int i = 0; i < n; i++) { last += Get(b, ref at) + 1; if (last < 0 || last > 100000000) throw new InvalidDataException(); t.ticks[i] = (int)last; }
      for (int c = 0; c < wide; c++) { long a = 0, d = 0; for (int i = 0; i < n; i++) { long v = Get(b, ref at) + a + d; d = i == 0 ? 0 : v - a; a = v; t.data[i*wide + c] = (int)v; } } return t; }
  }

  // Everything there is to see and hear at one moment of a film
  public class Moment {
    public Pose Drone = Pose.Identity; public V3 V; public readonly double[] Rpm = new double[4], Push = new double[4], Prop = new double[4], Cap = new double[6]; public bool Cut, Off, Crashed, Leaves, Landed, Flipping;
    public Mode Mode; public bool Hold; public double Volt, Cell, Charge, Amp, Used, Throttle, Hover, Signal = 1, Dirty, Air, CamUp = 25; public int Target = -1, Then = -1;
    public readonly List<Mover> Movers = new List<Mover>(); public readonly List<Other> Others = new List<Other>(); public readonly List<Thing> Things = new List<Thing>(); public readonly List<Mark> Marks = new List<Mark>(); public readonly byte[] Lamps = new byte[24];
  }

  public class Film {
    public const double Dt = 0.01; public const int Slow = 5, Longest = 66000, Drop_ = 6000; // seconds between pictures of the drone; every how many of them the rest is looked at; so many pictures are kept in free flight (ten to eleven minutes)
    public Where Where; public string Kind = "", Id = "", Title = "", Result = ""; public Mode Mode; public int Model, Paint; public double Fov = 120, WindSpeed, WindFrom; public DateTime Taken = DateTime.UtcNow; public string File = ""; public const int Saving = 1, Done = 2, Failed = 3; public volatile int State; public int Kept; /* State: of saving it; Kept: how many pictures the file has */ // Kind: "", lesson, race, game; Result: one line about how it went; File: where it is saved, or empty
    public int N { get { return fly.N; } } public double Length { get { return Math.Max(0, (N - 1)*Dt); } } public bool Endless; // Endless: free flight, the beginning is forgotten after some minutes
    const int FlyW = 31, StateW = 18, BodyW = 13; Track fly = new Track(FlyW), state = new Track(StateW); readonly List<Track>[] crowd = { new List<Track>(), new List<Track>(), new List<Track>(), new List<Track>() }; Track heard = new Track(2); readonly List<string> words = new List<string>(); // crowd: vehicles, other drones, things, marks
    int Word(string s) { int i = words.IndexOf(s ?? ""); if (i < 0) { i = words.Count; words.Add(s ?? ""); } return i; } string Said(int i) { return i >= 0 && i < words.Count ? words[i] : ""; }

    // ---------- filming ----------
    int wait; bool cut = true; public void Cut() { cut = true; } // the drone has been put somewhere else
    public bool Soon { get { return (wait <= 0 || cut) && N%Slow == 0; } } // the next step looks at the others too, so they have to be where they are now
    const double Q = 1 << 20; static int I(double v, double k) { v *= k; return double.IsFinite(v) ? (int)Math.Clamp(Math.Round(v), -1e9, 1e9) : 0; }
    static void Pose_(Span<int> o, Pose p, double k) { o[0] = I(p.P.X, k); o[1] = I(p.P.Y, k); o[2] = I(p.P.Z, k); o[3] = I(p.R.W, Q); o[4] = I(p.R.X, Q); o[5] = I(p.R.Y, Q); o[6] = I(p.R.Z, Q); }
    static Pose Pose_(ReadOnlySpan<int> o, double k) { return new Pose(new V3(o[0]/k, o[1]/k, o[2]/k), new Quat(o[3]/Q, o[4]/Q, o[5]/Q, o[6]/Q).Unit); }
    Quat turned = Quat.Identity;
    // once per millisecond, after everything has moved
    public void Step(Drone d, Fc f, double[] cap, Place place, Challenge task, List<Other> others, double signal, double camUp) {
      if (wait-- > 0 && !cut) return; wait = 9; if (Endless && N >= Longest) { fly.Drop(Drop_); state.Drop(Drop_/Slow); heard.Drop(Drop_); foreach (var l in crowd) foreach (var t in l) t.Drop(Drop_/Slow); Taken = Taken.AddSeconds(Drop_*Dt); } if (N >= Longest*3) return;
      Span<int> v = stackalloc int[FlyW]; var at = d.At; if (at.R.W*turned.W + at.R.X*turned.X + at.R.Y*turned.Y + at.R.Z*turned.Z < 0) at.R = new Quat(-at.R.W, -at.R.X, -at.R.Y, -at.R.Z); turned = at.R; Pose_(v, at, 1e4);
      for (int i = 0; i < 4; i++) { v[7 + i] = I(d.Rpm[i], 1); v[11 + i] = I(d.Push[i], 50); v[15 + i] = I(d.Prop[i], 100); } for (int i = 0; i < 6; i++) v[19 + i] = I(cap[i], 100); v[25] = (cut ? 1 : 0) | (f.Off ? 2 : 0) | (f.Crashed ? 4 : 0) | (d.InLeaves ? 8 : 0) | (f.Landed ? 16 : 0) | (f.Flipping ? 32 : 0); v[26] = I(d.V.X, 100); v[27] = I(d.V.Y, 100); v[28] = I(d.V.Z, 100); v[29] = I(d.Air.Len, 20); v[30] = I(d.Dirty, 50);
      int n = N; fly.Add(n, v, true); cut = false; if (n%Slow != 0) return; int tick = n/Slow;
      Span<int> s = stackalloc int[StateW]; s.Clear(); s[0] = (int)f.Mode | (f.Hold ? 4 : 0); s[1] = I(d.Volt, 100); s[2] = I(d.CellVolt, 200); s[3] = I(d.Charge, 1000); s[4] = I(d.Amp, 2); s[5] = I(d.UsedAh, 1000); s[6] = I(f.Level, 200); s[7] = I(f.Hover, 200); s[8] = I(signal, 100); s[9] = task == null ? -1 : task.Target; s[10] = task == null ? -1 : task.Then; s[11] = I(camUp, 1); if (place is City c) for (int i = 0; i < 24; i++) s[12 + i/6] |= c.Lamp(i) << i%6*4; state.Add(tick, s);
      Span<int> b = stackalloc int[BodyW]; int k = 0; foreach (var m in place.Movers) { b.Clear(); b[0] = Word(m.Kind); b[1] = m.Look; Pose_(b.Slice(2), m.At, 1e3); b[9] = I(m.Steer, 1000); b[10] = I(m.Roll, 100); b[11] = I(m.V.Dot(m.At.X), 100); b[12] = 1; Body(0, k++, tick, b); } Rest(0, k, tick);
      k = 0; foreach (var o in others) { if (o.Ghost) continue; b.Clear(); b[0] = Word(o.Name); b[1] = o.Colour; Pose_(b.Slice(2), o.At, 1e3); b[9] = o.Model; b[12] = 1; Body(1, k++, tick, b); } Rest(1, k, tick);
      k = 0; if (task is Game g) foreach (var t in g.Things) { b.Clear(); b[0] = Word(t.Kind); b[1] = t.Look; Pose_(b.Slice(2), t.At, 1e3); b[9] = I(t.Size, 1000); b[10] = I(t.Fill, 100); b[12] = t.Gone ? 0 : t.Next ? 3 : 1; Body(2, k++, tick, b); } Rest(2, k, tick);
      k = 0; if (task != null) foreach (var m in task.Marks) { b.Clear(); b[0] = (int)m.Kind; Pose_(b.Slice(2), m.At, 1e3); b[9] = I(m.Size, 1000); b[10] = I(m.Fill, 100); b[12] = m.Next ? 3 : 1; Body(3, k++, tick, b); } Rest(3, k, tick);
    }
    void Body(int kind, int i, int tick, Span<int> b) { while (crowd[kind].Count <= i) crowd[kind].Add(new Track(BodyW)); var t = crowd[kind][i]; if (t.N > 0) { var r = t.Row(t.N - 1); long dot = 0; for (int k = 5; k < 9; k++) dot += (long)r[k]*b[k]; if (dot < 0) for (int k = 5; k < 9; k++) b[k] = -b[k]; } t.Add(tick, b); }
    void Rest(int kind, int from, int tick) { Span<int> b = stackalloc int[BodyW]; for (int i = from; i < crowd[kind].Count; i++) { var t = crowd[kind][i]; if (t.N == 0 || t[t.N - 1, 12] == 0) continue; t.Row(t.N - 1).CopyTo(b); b[12] = 0; t.Add(tick, b); } }
    public void Hear(string name, double strength) { Span<int> v = stackalloc int[2]; v[0] = Word(name); v[1] = I(strength, 1000); if (N > 0) heard.Add(N - 1, v, true); }

    // ---------- looking at it ----------
    public Pose At(double t) { if (N == 0) return Pose.Identity; double k = Math.Clamp(t/Dt, 0, N - 1); int i = Math.Min((int)k, N - 1), j = Math.Min(i + 1, N - 1); var a = Pose_(fly.Row(i), 1e4); return j == i || (fly[j, 25] & 1) != 0 ? a : Pose.Lerp(a, Pose_(fly.Row(j), 1e4), k - i); }
    public bool Jump(int i) { return i > 0 && i < N && (fly[i, 25] & 1) != 0; } public bool Wreck(int i) { return i > 0 && i < N && (fly[i, 25] & 4) != 0 && (fly[i - 1, 25] & 4) == 0; }
    // first and last moment around t between which the drone has not been put somewhere else
    public void Piece(double t, double reach, out double from, out double to) { int k = Math.Clamp((int)(t/Dt), 0, Math.Max(0, N - 1)), a = k, b = k, most = (int)(reach/Dt); while (a > 0 && k - a < most && (fly[a, 25] & 1) == 0) a--; while (b < N - 1 && b - k < most && (fly[b + 1, 25] & 1) == 0) b++; from = a*Dt; to = b*Dt; }
    // the sounds between two moments
    public void Heard(double from, double to, Action<string, double> play) { int a = (int)Math.Floor(from/Dt), b = (int)Math.Floor(to/Dt); if (b <= a) return; for (int i = heard.Find(a) + 1; i < heard.N && heard.Tick(i) <= b; i++) play(Said(heard[i, 0]), heard[i, 1]/1000.0); }
    public IEnumerable<(double T, string Name)> Sounds() { for (int i = 0; i < heard.N; i++) yield return (heard.Tick(i)*Dt, Said(heard[i, 0])); }

    static int Lap(int[] a, int[] b, double k, int i) { return (int)Math.Round(a[i] + (b[i] - a[i])*k); }
    public void Look(double t, Moment m) {
      if (N == 0) return; double k = Math.Clamp(t/Dt, 0, N - 1); int i = Math.Min((int)k, N - 1), j = Math.Min(i + 1, N - 1); if (Jump(j)) j = i; double u = k - i; var a = fly.Row(i); var b = fly.Row(j); m.Drone = At(t); double mix(ReadOnlySpan<int> x, ReadOnlySpan<int> y, int c) { return x[c] + (y[c] - x[c])*u; }
      for (int c = 0; c < 4; c++) { m.Rpm[c] = mix(a, b, 7 + c); m.Push[c] = mix(a, b, 11 + c)/50; m.Prop[c] = a[15 + c]/100.0; } for (int c = 0; c < 6; c++) m.Cap[c] = mix(a, b, 19 + c)/100; int f = a[25]; m.Cut = (f & 1) != 0; m.Off = (f & 2) != 0; m.Crashed = (f & 4) != 0; m.Leaves = (f & 8) != 0; m.Landed = (f & 16) != 0; m.Flipping = (f & 32) != 0; m.V = new V3(mix(a, b, 26), mix(a, b, 27), mix(a, b, 28))/100; m.Air = mix(a, b, 29)/20; m.Dirty = mix(a, b, 30)/50;
      double slow = k/Slow; int tick = (int)slow; u = slow - tick; int s = state.Find(tick); if (s < 0) s = 0; if (state.N > 0) { var r = state.Row(s); m.Mode = (Mode)(r[0] & 3); m.Hold = (r[0] & 4) != 0; m.Volt = r[1]/100.0; m.Cell = r[2]/200.0; m.Charge = r[3]/1000.0; m.Amp = r[4]/2.0; m.Used = r[5]; m.Throttle = r[6]/200.0; m.Hover = r[7]/200.0; m.Signal = r[8]/100.0; m.Target = r[9]; m.Then = r[10]; m.CamUp = r[11]; for (int c = 0; c < 24; c++) m.Lamps[c] = (byte)(r[12 + c/6] >> c%6*4 & 15); }
      int n = 0; for (int q = 0; q < crowd[0].Count; q++) if (Now(crowd[0][q], tick, u, out var p, out var r, out double e)) { string kind = Said(r[0]); if (!Vehicles.Known(kind)) continue; if (m.Movers.Count <= n) m.Movers.Add(Vehicles.Make(kind, r[1])); else if (m.Movers[n].Kind != kind || m.Movers[n].Look != r[1]) m.Movers[n] = Vehicles.Make(kind, r[1]); var o = m.Movers[n++]; o.At = p; o.Steer = r[9]/1000.0; o.Roll = e/100; o.V = p.X*(r[11]/100.0); } if (m.Movers.Count > n) m.Movers.RemoveRange(n, m.Movers.Count - n);
      n = 0; for (int q = 0; q < crowd[1].Count; q++) if (Now(crowd[1][q], tick, u, out var p, out var r, out _)) { if (m.Others.Count <= n) m.Others.Add(new Other()); var o = m.Others[n++]; o.At = p; o.Name = Said(r[0]); o.Colour = r[1]; o.Model = r[9]; } if (m.Others.Count > n) m.Others.RemoveRange(n, m.Others.Count - n);
      for (int q = 0; q < crowd[2].Count; q++) { bool there = Now(crowd[2][q], tick, u, out var p, out var r, out _); if (m.Things.Count <= q) m.Things.Add(new Thing { Gone = true }); var o = m.Things[q]; o.Gone = !there; if (!there) continue; o.At = p; o.Kind = Said(r[0]); o.Look = r[1]; o.Size = r[9]/1000.0; o.Fill = r[10]/100.0; o.Next = (r[12] & 2) != 0; } if (m.Things.Count > crowd[2].Count) m.Things.RemoveRange(crowd[2].Count, m.Things.Count - crowd[2].Count);
      n = 0; for (int q = 0; q < crowd[3].Count; q++) if (Now(crowd[3][q], tick, u, out var p, out var r, out _)) { if (m.Marks.Count <= n) m.Marks.Add(new Mark()); var o = m.Marks[n++]; o.At = p; o.Kind = (MarkKind)r[0]; o.Size = r[9]/1000.0; o.Fill = r[10]/100.0; o.Next = (r[12] & 2) != 0; } if (m.Marks.Count > n) m.Marks.RemoveRange(n, m.Marks.Count - n);
    }
    // place and row of one of the crowd; it glides only between two rows that follow each other, and never when it has been put somewhere else. e: column 10 in between
    static bool Now(Track t, int tick, double u, out Pose p, out ReadOnlySpan<int> r, out double e) {
      int i = t.Find(tick); p = Pose.Identity; r = default; e = 0; if (i < 0 || t[i, 12] == 0) return false; r = t.Row(i); p = Pose_(r.Slice(2), 1e3); e = r[10]; if (i + 1 >= t.N || t.Tick(i + 1) != tick + 1) return true; var q = t.Row(i + 1); if (q[12] == 0 || q[0] != r[0] || q[1] != r[1]) return true; var z = Pose_(q.Slice(2), 1e3); if ((z.P - p.P).Len > 5) return true; p = Pose.Lerp(p, z, u); if (Math.Abs(q[10] - r[10]) < 1000) e += (q[10] - r[10])*u; return true; }

    // ---------- file: "PWF", version, head, the tracks packed, checksum ----------
    const byte Version = 1; const int Most = 64 << 20;
    static uint Sum(byte[] b, int n) { uint h = 2166136261; for (int i = 0; i < n; i++) h = (h ^ b[i])*16777619; return h; }
    void Head(BinaryWriter w) { w.Write(new[] { (byte)'P', (byte)'W', (byte)'F', Version }); w.Write((byte)Where); w.Write((byte)Mode); w.Write((byte)Model); w.Write((byte)Paint); w.Write((float)Fov); w.Write((float)WindSpeed); w.Write((float)WindFrom); w.Write(Taken.Ticks); w.Write(N); w.Write(Kind); w.Write(Id); w.Write(Title); w.Write(Result); }
    static Film Head(BinaryReader r) { var m = r.ReadBytes(4); if (m.Length < 4 || m[0] != 'P' || m[1] != 'W' || m[2] != 'F' || m[3] != Version) return null; var f = new Film { Where = (Where)Math.Min((int)r.ReadByte(), 1), Mode = (Mode)Math.Min((int)r.ReadByte(), 2), Model = r.ReadByte(), Paint = r.ReadByte(), Fov = Math.Clamp(r.ReadSingle(), 60, 160), WindSpeed = Math.Clamp(r.ReadSingle(), 0, 30), WindFrom = r.ReadSingle(), Taken = new DateTime(Math.Clamp(r.ReadInt64(), 0, DateTime.MaxValue.Ticks), DateTimeKind.Utc) }; f.count = r.ReadInt32(); f.Kind = r.ReadString(); f.Id = r.ReadString(); f.Title = r.ReadString(); f.Result = r.ReadString(); return f; }
    int count; public double Said_ { get { return Math.Max(0, ((N > 0 ? N : count) - 1)*Dt); } } // length as the head of a file says it
    // the numbers as bytes; packing and writing them can go on elsewhere while the film goes on
    public byte[] Bytes() { var s = new MemoryStream(); var w = new BinaryWriter(s, Encoding.UTF8, true); w.Write(words.Count); foreach (var t in words) w.Write(t); w.Flush(); fly.Save(s); state.Save(s); heard.Save(s); foreach (var l in crowd) { w.Write(l.Count); w.Flush(); foreach (var t in l) t.Save(s); } return s.ToArray(); }
    public byte[] Start() { var s = new MemoryStream(); var w = new BinaryWriter(s); Head(w); w.Flush(); return s.ToArray(); }
    public static void Write(string file, byte[] start, byte[] body) {
      var s = new MemoryStream(); s.Write(start); using (var z = new BrotliStream(s, CompressionLevel.Optimal, true)) z.Write(body); var b = s.ToArray(); string part = file + ".part"; using (var f = System.IO.File.Create(part)) { f.Write(b); f.Write(BitConverter.GetBytes(Sum(b, b.Length))); } System.IO.File.Move(part, file, true); }
    public static Film Peek(string file) { try { using var f = System.IO.File.OpenRead(file); using var r = new BinaryReader(f); var x = Head(r); if (x != null) x.File = file; return x; } catch (Exception) { return null; } } // only the head, for the list
    public static Film Load(string file) { // damaged: null
      try {
        if (new FileInfo(file).Length > Most) return null; var b = System.IO.File.ReadAllBytes(file); int n = b.Length - 4; if (n < 8 || Sum(b, n) != BitConverter.ToUInt32(b, n)) return null; var s = new MemoryStream(b, 0, n); var r = new BinaryReader(s); var f = Head(r); if (f == null) return null; f.File = file; var o = new MemoryStream(); using (var z = new BrotliStream(s, CompressionMode.Decompress)) { var part = new byte[1 << 16]; int k; while ((k = z.Read(part)) > 0) { o.Write(part, 0, k); if (o.Length > Most*4L) return null; } }
        var d = o.ToArray(); var q = new BinaryReader(new MemoryStream(d)); int w = q.ReadInt32(); if (w < 0 || w > 10000) return null; for (int i = 0; i < w; i++) f.words.Add(q.ReadString()); int at = (int)q.BaseStream.Position; f.fly = Track.Load(FlyW, d, ref at); f.state = Track.Load(StateW, d, ref at); f.heard = Track.Load(2, d, ref at);
        foreach (var l in f.crowd) { int c = BitConverter.ToInt32(d, at); at += 4; if (c < 0 || c > 5000) return null; for (int i = 0; i < c; i++) l.Add(Track.Load(BodyW, d, ref at)); } return at == d.Length && f.N > 1 ? f : null;
      } catch (Exception) { return null; }
    }
  }
}
