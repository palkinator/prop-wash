// What a course puts into the place: gates, hoops, flags, poles. Built from M.Course on another thread whenever another course is set up (Place.Load); every solid beam of the list is drawn at its place, so that picture and collision agree.
namespace Wash {
  using System; using System.Collections.Generic; using System.Threading.Tasks; using Godot;

  public partial class View {
    class Art { public Course Of; public readonly List<List<Geo.Part>> Parts = new List<List<Geo.Part>>(); public readonly List<(Pose At, List<Geo.Part> Cloth)> Sails = new List<(Pose, List<Geo.Part>)>(); public List<Geo.Part> Feet; }
    Art first; Task<Art> making; Course wanted; Node3D stage; ShaderMaterial clothMat, footMat; byte[] shadeKeep; Art waiting; int laid;
    static readonly V3 White = new V3(0.90, 0.90, 0.88), Dark = new V3(0.09, 0.09, 0.10), Steel = new V3(0.62, 0.64, 0.66);

    // ---------- building ----------
    Art MakeCourse(Course c, int threads) {
      var art = new Art { Of = c }; var items = new List<(V3 At, Action<Shapes3> Draw)>(); var used = new HashSet<int>(); var feet = new Shapes3(); Action<V3, Action<Shapes3>> add = (p, a) => items.Add((p, a)); var beams = c.Beams;
      foreach (var gate in c.Gates) { var g = gate; Pose inv = g.At.Inv; double tall = g.H/2 + 0.28; bool bare = false;
        if (g.Look == Look.Ring) { // the short pieces around the opening become one padded hoop
          var ring = new List<int>(); double R0 = g.W/2, sum = 0, len = 0, thick = 0; for (int i = 0; i < beams.Count; i++) { var b = beams[i]; if (!b.Round || used.Contains(i)) continue; V3 p = inv*b.At.P, d = inv.R*b.At.Z; double r = Math.Sqrt(p.Y*p.Y + p.Z*p.Z); if (Math.Abs(p.X) > 0.15 || r < R0*0.85 || r > R0 + 0.45 || Math.Abs(d.X) > 0.2 || Math.Abs(new V3(0, p.Y, p.Z).Unit.Dot(d)) > 0.25 || b.Half.Z > R0*0.8) continue; ring.Add(i); double end = Math.Sqrt(r*r + b.Half.Z*b.Half.Z); sum += (r + 2*end)/3; len += 2*b.Half.Z; thick += b.Half.X; }
          if (ring.Count >= 6 && len > 1.7*Math.PI*R0) { double R = sum/ring.Count, r = thick/ring.Count; var inks = ring.ConvertAll(i => (inv*beams[i].At.P, beams[i].Ink)); foreach (int i in ring) used.Add(i); tall = R + r; add(g.At.P, s => HoopOf(s, g, R, r, inks)); } }
        if (g.Look == Look.Flag) { bare = true; FlagOf(art, g, beams, used); }
        if (g.Look == Look.Frame || g.Look == Look.Ring) add(g.At.P, s => NumberOf(s, g, tall, c)); }
      for (int i = 0; i < beams.Count; i++) if (!used.Contains(i)) { var b = beams[i]; add(b.At.P, s => Piece(s, b)); Pennant(art, b, beams); }
      for (int i = 0; i < beams.Count; i++) Foot(feet, beams[i]); art.Feet = feet.G.Count > 0 ? feet.G.Parts() : null;
      // neighbours share a mesh: few calls, and what is out of the picture is left out
      var cells = new Dictionary<(int, int), List<(V3 At, Action<Shapes3> Draw)>>(); foreach (var it in items) { var k = ((int)Math.Floor(it.At.X/60 + 0.5), (int)Math.Floor(it.At.Y/60 + 0.5)); if (!cells.TryGetValue(k, out var l)) cells[k] = l = new List<(V3, Action<Shapes3>)>(); l.Add(it); }
      var all = new List<List<(V3 At, Action<Shapes3> Draw)>>(cells.Values); var made = new List<Geo.Part>[all.Count]; bool built = beams.FindAll(b => (b.On == Stuff.Wood || b.On == Stuff.Straw) && !b.Round).Count > 3;
      Parallel.For(0, all.Count, new ParallelOptions { MaxDegreeOfParallelism = threads }, i => { var s = new Shapes3(); var from = new List<int>(); foreach (var it in all[i]) { from.Add(s.G.Count); it.Draw(s); } from.Add(s.G.Count); if (town) Shade(s.G); else if (built) Shelter(s.G, beams.FindAll(b => (b.At.P - all[i][0].At).Len < 90)); for (int k = 0; k + 1 < from.Count; k++) Dapple(s.G, from[k], from[k + 1], all[i][k].At); made[i] = s.G.Parts(); });
      art.Parts.AddRange(made); return art;
    }
    // shade of trees and buildings on things further away than the shadow map reaches, and less sky in the wood
    void Dapple(Geo g, int from, int to, V3 at) {
      if (shadeKeep == null) return; /* the city has its own light, see Shade */ double ground = M.Ground(at.X, at.Y), r = Math.Sqrt(at.X*at.X + at.Y*at.Y), a = Math.Atan2(at.Y, at.X), rim = 118 + 20*Math.Sin(a*2 + 0.7) + 12*Math.Sin(a*5 + 2); float sky = (float)(1 - 0.38*Grain.St(rim - 4, rim + 24, r)); const int m = ShadeN;
      var v = g.V; for (int i = from; i < to; i++) { int o = i*Geo.Stride; double k = Math.Max(0, v[o + 2] - ground)/SunDir.Z, x = (v[o] - SunDir.X*k)*m/FieldM + m/2 - 0.5, y = -(v[o + 1] - SunDir.Y*k)*m/FieldM + m/2 - 0.5; int ix = (int)x, iy = (int)y; if (ix < 0 || iy < 0 || ix > m - 2 || iy > m - 2) continue; float fx = (float)(x - ix), fy = (float)(y - iy); int e = iy*m + ix;
        float sun = ((shadeKeep[e]*(1 - fx) + shadeKeep[e + 1]*fx)*(1 - fy) + (shadeKeep[e + m]*(1 - fx) + shadeKeep[e + m + 1]*fx)*fy)/255f; v[o + 13] *= sky; v[o + 14] *= sun; }
    }

    // ---------- pieces ----------
    static int Longest(V3 h) { return h.X > h.Y && h.X > h.Z ? 0 : h.Y > h.Z ? 1 : 2; }
    static V3 Axis3(int i) { V3 v = V3.Zero; v[i] = 1; return v; }
    void Piece(Shapes3 s, Beam b) {
      V3 h = b.Half; int a = Longest(h), u = (a + 1)%3, v = (a + 2)%3; double l = h[a];
      switch (b.On) {
        case Stuff.Fabric:
          if (b.Round) { s.Ink(b.Ink, Mat.Cloth); s.In(b.At, () => { double r = h.X, e = Math.Min(0.03, 0.5*h.Z); s.Lathe(14, false, 0, -h.Z, r*0.75, -h.Z, r, -h.Z + e, r, h.Z - e, r*0.75, h.Z, 0, h.Z); }); return; }
          if (Math.Min(h[u], h[v]) < 0.03 || Math.Max(h[u], h[v]) > 0.45*l && l > 0.3) { s.Ink(b.Ink, Mat.Cloth); s.Grain = a; s.In(b.At, () => s.Box(V3.Zero, h, 0.45*Math.Min(0.03, Math.Min(h.X, Math.Min(h.Y, h.Z))))); s.Grain = 0; return; }
          SleeveOf(s, b, a); return;
        case Stuff.Metal:
          if (!b.Round) { s.Ink(b.Ink, Mat.Metal); s.In(b.At, () => s.Box(V3.Zero, h, 0.004)); return; }
          PoleOf(s, b); return;
        case Stuff.Rubber:
          if (b.Round && h.X > 0.18) { int n = Math.Max(1, (int)Math.Round(h.Z*2/0.21)); double w = h.Z/n, r = h.X; for (int i = 0; i < n; i++) { s.Ink(b.Ink, Mat.Rubber); s.In(b.At*new Pose(0, 0, -h.Z + (2*i + 1)*w), () => s.Lathe(28, false, r*0.58, -w*0.80, r*0.66, -w*0.97, r*0.88, -w*0.97, r*0.97, -w*0.72, r, -w*0.45, r, w*0.45, r*0.97, w*0.72, r*0.88, w*0.97, r*0.66, w*0.97, r*0.58, w*0.80, r*0.62, 0, r*0.58, -w*0.80)); } return; }
          s.Ink(b.Ink, Mat.Rubber); s.In(b.At, () => { if (b.Round) s.Drum(h.X, -h.Z, h.Z, 0.01, 16); else s.Box(V3.Zero, h, 0.02); }); return;
        case Stuff.Straw:
          if (b.Round) { s.In(b.At, () => { double r = h.X; s.Ink(StrawInk*0.97, Mat.Straw); s.Lathe(32, false, r - 0.04, -h.Z, r, -h.Z + 0.05, r, h.Z - 0.05, r - 0.04, h.Z); s.Ink(StrawInk, Mat.Roll); s.Lathe(32, false, 0, -h.Z, r - 0.04, -h.Z); s.Lathe(32, false, r - 0.04, h.Z, 0, h.Z); }); return; }
          Timber(s, b); return;
        case Stuff.Wood:
          if (b.Round) { s.Ink(b.Ink, Mat.Wood); s.Grain = 0; s.In(b.At, () => s.Lathe(14, false, 0, -h.Z, h.X*0.90, -h.Z, h.X, -h.Z + 0.012, h.X, h.Z - 0.012, h.X*0.90, h.Z, 0, h.Z)); return; }
          s.Grain = a; if (Math.Min(h[u], h[v]) < 0.05 && Math.Max(h[u], h[v]) > 0.2) { int wide = h[u] > h[v] ? u : v, n = Math.Max(1, (int)Math.Round(h[wide]*2/0.18)); double w = h[wide]/n; for (int i = 0; i < n; i++) { V3 c = Axis3(wide)*(-h[wide] + (2*i + 1)*w), q = h; q[wide] = w - 0.002; s.Ink(b.Ink*(0.86 + 0.26*s.Rnd.NextDouble()), Mat.Wood); s.In(b.At, () => s.Box(c, q, 0.004)); } }
          else { s.Ink(b.Ink*(0.92 + 0.16*s.Rnd.NextDouble()), Mat.Wood); s.In(b.At, () => s.Box(V3.Zero, h, 0.010)); } s.Grain = 0; return;
        default: s.Ink(b.Ink, Mat.Paint); s.In(b.At, () => { if (b.Round) s.Drum(h.X, -h.Z, h.Z, 0.008, 16); else s.Box(V3.Zero, h, 0.012); }); return;
      }
    }
    // foam bar in a sleeve of fabric, with bands near its ends
    static void SleeveOf(Shapes3 s, Beam b, int a) {
      int u = (a + 1)%3, v = (a + 2)%3; double l = b.Half[a], hu = b.Half[u], hv = b.Half[v], round = Math.Min(0.034, 0.7*Math.Min(hu, hv)); Pose p = b.At*Turned(V3.Zero, Axis3(u), Axis3(v)); int g = s.Grain; s.Grain = 2; s.Ink(b.Ink, Mat.Cloth); s.In(p, () => s.Prism(-l, l, 0.014, Rounded(hu, hv, round, 3)));
      bool pale = b.Ink.X > 0.7 && b.Ink.Y > 0.7; V3 mark = pale ? new V3(0.55, 0.56, 0.56) : White; if (l > 0.6) for (int k = -1; k <= 1; k += 2) { double end = l > 1.2 ? 0.42 : 0.22; Band(s, p, k*(l - end), 0.065, hu, hv, round, mark); Band(s, p, k*(l - end + 0.12), 0.014, hu, hv, round, Dark); } s.Grain = g;
    }
    static void Band(Shapes3 s, Pose p, double at, double half, double hu, double hv, double round, V3 ink) { // only the outside, slightly thicker than the sleeve
      s.Ink(ink, Mat.Cloth); const double t = 0.0018; var o = Rounded(hu + t, hv + t, round, 3); int n = o.Length/2; s.In(p, () => { for (int i = 0; i < n; i++) { int j = (i + 1)%n; V3 q = new V3(o[2*i], o[2*i + 1], 0), w = new V3(o[2*j], o[2*j + 1], 0); if ((w - q).Len < 1e-6) continue; V3 z = V3.UZ, nq = Corner(q, hu + t, hv + t, round), nw = Corner(w, hu + t, hv + t, round); s.Quad(q + z*(at - half), w + z*(at - half), w + z*(at + half), q + z*(at + half), nq, nw, nw, nq); } });
    }
    static V3 Corner(V3 p, double hx, double hy, double r) { V3 c = new V3(Math.Clamp(p.X, -(hx - r), hx - r), Math.Clamp(p.Y, -(hy - r), hy - r), 0); return (p - c).Unit; }
    // metal pole; where it goes into the ground it has a plate with two pegs, at the top end a collar
    void PoleOf(Shapes3 s, Beam b) {
      V3 d = b.At.Z*b.Half.Z; if (d.Z < 0) d = -d; V3 lo = b.At.P - d, hi = b.At.P + d, n = d.Unit; double r = b.Half.X, ground = M.Ground(lo.X, lo.Y); bool stands = lo.Z < ground + 0.02 && n.Z > 0.3; bool pale = b.Ink.X > 0.8; s.Ink(b.Ink, pale ? Mat.Paint : Mat.Metal); s.Rod(lo, hi, r, r > 0.03 ? 14 : 10); s.Ink(Dark, Mat.Rubber);
      if (!stands || b.Half.Z*2 < 0.2) return; V3 f = lo + n*((ground - lo.Z)/n.Z); double yaw = Math.Atan2(n.Y, n.X); s.In(new Pose(f, Quat.Axis(V3.UZ, n.Z > 0.999 ? b.At.P.X + b.At.P.Y : yaw)), () => { s.Ink(Steel*0.8, Mat.Metal); s.Box(new V3(0, 0, 0.004), new V3(r + 0.065, r + 0.035, 0.006), 0.001); for (int k = -1; k <= 1; k += 2) s.Bolt(new V3(k*(r + 0.045), 0, 0.010), V3.UZ, 0.009); }); s.Ink(Dark, Mat.Rubber); s.In(new Pose(f, Quat.LookZ(n, n.Perp)), () => s.Drum(r + 0.008, 0.012, 0.055, 0.004, 12)); s.In(new Pose(hi, Quat.LookZ(n, n.Perp)), () => s.Drum(r + 0.005, -0.045, 0.004, 0.003, 12));
    }
    // soft dark spot where something stands on the ground
    void Foot(Shapes3 s, Beam b) {
      V3 h = b.Half, x = b.At.X*h.X, y = b.At.Y*h.Y, z = b.At.Z*h.Z; double low = b.At.P.Z - (Math.Abs(x.Z) + Math.Abs(y.Z) + Math.Abs(z.Z)), flat = Math.Abs(b.At.Z.Z); V3 c = b.At.P; if (b.Round && flat > 0.3) { V3 d = z.Z < 0 ? z : -z; c = b.At.P + d; low = c.Z; } double g = M.Ground(c.X, c.Y); if (low > g + 0.06) return;
      double hx, hy; Pose p; if (b.Round && flat > 0.3) { hx = hy = h.X*2 + 0.16; p = new Pose(new V3(c.X, c.Y, 0), Quat.Identity); } else { V3 e = h.X > h.Y ? b.At.X : b.At.Y; double yaw = Math.Atan2(e.Y, e.X); V3 ex = new V3(Math.Cos(yaw), Math.Sin(yaw), 0), ey = new V3(-ex.Y, ex.X, 0); hx = Math.Abs(x.Dot(ex)) + Math.Abs(y.Dot(ex)) + Math.Abs(z.Dot(ex)) + 0.25; hy = Math.Abs(x.Dot(ey)) + Math.Abs(y.Dot(ey)) + Math.Abs(z.Dot(ey)) + 0.25; p = new Pose(new V3(c.X, c.Y, 0), Quat.Axis(V3.UZ, yaw)); }
      s.Ink(0, 0, 0); int from = s.G.Count, n = Math.Max(1, (int)(Math.Max(hx, hy)/0.8)); for (int i = 0; i < n; i++) for (int j = 0; j < n; j++) { var q = new V3[4]; for (int k = 0; k < 4; k++) { double u = (i + (k == 1 || k == 2 ? 1 : 0))*2.0/n - 1, v = (j + (k > 1 ? 1 : 0))*2.0/n - 1; V3 w = p*new V3(u*hx, v*hy, 0); w.Z = M.Ground(w.X, w.Y) + 0.012; q[k] = w; } int o = s.G.Count; s.Poly(V3.UZ, q); for (int k = 0; k < 4 && o + k < s.G.Count; k++) { s.G.V[(o + k)*Geo.Stride + 11] = (float)((i + (k == 1 || k == 2 ? 1 : 0))*2.0/n - 1); s.G.V[(o + k)*Geo.Stride + 12] = (float)((j + (k > 1 ? 1 : 0))*2.0/n - 1); } }
    }

    // ---------- gates ----------
    static void HoopOf(Shapes3 s, Gate g, double R, double r, List<(V3 At, V3 Ink)> inks) { // colours as in the pieces it replaces
      s.In(g.At*Turned(V3.Zero, V3.UY, V3.UZ), () => { // here x is to the left, y up, z the way through
        int n = inks.Count; var a = new List<(double, V3)>(); foreach (var q in inks) a.Add((Math.Atan2(q.At.Z, q.At.Y), q.Ink)); a.Sort((p, q) => p.Item1.CompareTo(q.Item1)); double step = 2*Math.PI/n; for (int i = 0; i < n; i++) { s.Ink(a[i].Item2, Mat.Cloth); s.TorusArc(R, r, a[i].Item1 - step/2, a[i].Item1 + step/2, Math.Max(2, 48/n), 12); }
        s.Ink(Dark, Mat.Cloth); for (int i = 0; i < n; i++) if ((a[i].Item2 - a[(i + 1)%n].Item2).Len > 0.1) { double t = a[i].Item1 + step/2, w = 0.014/R; s.TorusArc(R, r + 0.002, t - w, t + w, 1, 12); } });
    }
    // The number on a panel above the gate, to be read by the one who comes the right way; the back is plain. Where another opening lies above, it goes on the bar.
    static void NumberOf(Shapes3 s, Gate g, double tall, Course c) {
      const double hw = 0.38, hh = 0.24; if (g.Name == "") return; V3 ink = g.Colour == 0 ? new V3(0.86, 0.33, 0.06) : new V3(0.10, 0.34, 0.60); V3 mid = g.At*new V3(0, 0, tall + hh + 0.03); bool room = Math.Abs(g.At.X.Z) < 0.5; foreach (var o in c.Gates) { if (o == g) continue; V3 q = o.At.Inv*mid; if (Math.Abs(q.X) < 0.6 && Math.Abs(q.Y) < o.W/2 + 0.4 && Math.Abs(q.Z) < o.H/2 + 0.4) room = false; }
      s.In(g.At, () => { if (room) { s.Ink(Steel, Mat.Metal); for (int k = -1; k <= 1; k += 2) s.Rod(new V3(0, k*0.30, tall - (g.Round ? 0.10 : 0.02)), new V3(0, k*0.30, tall + 0.03 + 2*hh), 0.009, 8); s.Grain = 1; s.Ink(White, Mat.Cloth); s.Box(new V3(-0.010, 0, tall + 0.03 + hh), new V3(0.004, hw, hh), 0.002); s.Ink(ink, Mat.Cloth); s.Box(new V3(0.0105, 0, tall + 0.03 + hh), new V3(0.004, hw, hh), 0.002); s.Ink(ink, Mat.Cloth); foreach (int k in new[] { -1, 1 }) s.Box(new V3(-0.0135, 0, tall + 0.03 + hh + k*(hh - 0.022)), new V3(0.002, hw, 0.022), 0.001); s.Grain = 0; Digits(s, g.Name, 0.33, 2*hw - 0.08, new V3(-0.0165, 0, tall + 0.03 + hh)); }
        else { double z = g.H/2 + 0.14, x = -0.0520; s.Ink(White, Mat.Cloth); s.Poly(-V3.UX, new V3(x, -0.24, z - 0.118), new V3(x, 0.24, z - 0.118), new V3(x, 0.24, z + 0.118), new V3(x, -0.24, z + 0.118)); Digits(s, g.Name, 0.19, 0.44, new V3(x - 0.0012, 0, z)); } });
    }
    static void Digits(Shapes3 s, string name, double h, double most, V3 at) { const double fat = 0.105; double w = Shapes3.TextWidth(name, h) + h*fat*2; if (w > most) h *= most/w; s.Ink(Dark, Mat.Cloth); s.Text(name, h, Turned(at, -V3.UY, V3.UZ), 0, fat); } // facing the one who comes: -x

    // Feather flag. The thin pieces of fabric beside the pole say how wide the sail is; without them it gets the usual shape, away from the opening.
    void FlagOf(Art art, Gate g, List<Beam> beams, HashSet<int> used) {
      int pole = -1; double best = 9e9; for (int i = 0; i < beams.Count; i++) { var b = beams[i]; if (!b.Round || b.Half.Z < 1.0 || Math.Abs(b.At.Z.Z) < 0.9) continue; V3 q = g.At.Inv*b.At.P; double d = Math.Abs(q.X)*3 + Math.Abs(Math.Abs(q.Y) - g.W/2); if (d < best) { best = d; pole = i; } } if (pole < 0 || best > 2.5) return; var p = beams[pole]; double side = (g.At.Inv*p.At.P).Y < 0 ? -1 : 1, top = p.At.P.Z + p.Half.Z; V3 foot = new V3(p.At.P.X, p.At.P.Y, M.Ground(p.At.P.X, p.At.P.Y)); 
      var cut = new List<(double Z, double H, double W, V3 Ink)>(); for (int i = 0; i < beams.Count; i++) { var b = beams[i]; if (b.Round || b.On != Stuff.Fabric || b.Half.X > 0.03 || used.Contains(i)) continue; V3 q = g.At.Inv*b.At.P - g.At.Inv*new V3(foot.X, foot.Y, g.At.P.Z); if (Math.Abs(q.X) > 0.1 || q.Y*side < 0 || Math.Abs(q.Y) > 1.2) continue; used.Add(i); cut.Add((b.At.P.Z - foot.Z, b.Half.Z, Math.Abs(q.Y) + b.Half.Y, b.Ink)); }
      double high = top - foot.Z; if (cut.Count == 0) { V3 ink = g.Colour == 0 ? new V3(0.86, 0.33, 0.06) : new V3(0.10, 0.34, 0.60); double[] w = { 0.60, 0.70, 0.66, 0.46 }; double lo = 0.26*high, h = (high*0.92 - lo)/8; for (int i = 0; i < 4; i++) cut.Add((lo + (2*i + 1)*h, h, w[i]*high/3.7, i%2 == 0 ? ink : White)); }
      cut.Sort((a, b) => a.Z.CompareTo(b.Z)); int n = cut.Count; double z0 = cut[0].Z - cut[0].H, last = cut[n - 1].Z, z1 = Math.Min(high - 0.03, cut[n - 1].Z + cut[n - 1].H + 0.22); Func<double, double> wide = z => { double w = cut[0].W; for (int i = 0; i + 1 < n; i++) if (z > cut[i].Z) w = cut[i].W + (cut[i + 1].W - cut[i].W)*Grain.St(cut[i].Z, cut[i + 1].Z, z); if (z > last) w = cut[n - 1].W*Math.Sqrt(Math.Max(0, 1 - Math.Pow((z - last)/(z1 - last), 2.2))); if (z < z0 + 0.12) w *= 0.9 + 0.1*(z - z0)/0.12; return Math.Max(w, 0.05); };
      var s = new Shapes3(); s.Grain = 0; const int nu = 8, nv = 40; V3 y = -V3.UY; for (int j = 0; j < nv; j++) { double a0 = z0 + (z1 - z0)*j/nv, a1 = z0 + (z1 - z0)*(j + 1)/nv, m = (a0 + a1)/2, w0 = wide(a0), w1 = wide(a1); int part = 0; for (int i = 0; i < n; i++) if (m > cut[i].Z - cut[i].H) part = i; s.Ink(cut[part].Ink, Mat.Cloth); for (int i = 0; i < nu; i++) { double u0 = i/(double)nu, u1 = (i + 1.0)/nu; s.Quad(new V3(w0*u0, 0, a0), new V3(w0*u1, 0, a0), new V3(w1*u1, 0, a1), new V3(w1*u0, 0, a1), y, y, y, y); } }
      V3 ex = g.At.Y*side, flat = new V3(ex.X, ex.Y, 0).Unit; var at = new Pose(foot, Quat.LookZ(V3.UZ, flat)); double front = -g.At.X.Dot(at.Y) > 0 ? 1 : -1; int white = -1; for (int i = 0; i < n; i++) if (cut[i].Ink.X > 0.7 && cut[i].Ink.Y > 0.7 && (white < 0 || cut[i].W > cut[white].W)) white = i; if (white < 0) white = n/2;
      int from = s.G.Count; V3 no = V3.UY*front; double tall = Math.Min(0.40, cut[white].H*1.35), size = tall*Math.Min(1, (cut[white].W - 0.12)/(Shapes3.TextWidth(g.Name, tall) + tall*0.21)); s.Ink(cut[white].Ink.X > 0.7 ? Dark : White, Mat.Cloth); if (g.Name != "") s.Text(g.Name, size, Turned(new V3(cut[white].W*0.5, 0, cut[white].Z) + no*0.006, V3.UZ.Cross(no), V3.UZ), 0, 0.105); for (int i = from; i < s.G.Count; i++) { int o = i*Geo.Stride; s.G.V[o + 11] = s.G.V[o]; s.G.V[o + 12] = s.G.V[o + 2]; } // moves with the cloth
      art.Sails.Add((at, s.G.Parts()));
    }

    // a turning mark of the school: a tall pole with a padded piece at its top carries a pennant there
    void Pennant(Art art, Beam b, List<Beam> beams) {
      V3 h = b.Half; if (b.On != Stuff.Fabric || b.Round || h.Z < 0.25 || Math.Max(h.X, h.Y) > 0.07 || b.At.Z.Z < 0.99) return; bool pole = false; foreach (var p in beams) if (p.Round && p.On == Stuff.Metal && p.Half.Z > 1.2 && Math.Abs(p.At.Z.Z) > 0.99 && new V3(p.At.P.X - b.At.P.X, p.At.P.Y - b.At.P.Y, 0).Len < 0.05) { double top = p.At.P.Z + p.Half.Z; pole |= Math.Abs(top - b.At.P.Z) < h.Z + 0.15; } if (!pole) return;
      V3 c = b.At.P; double ground = M.Ground(c.X, c.Y), up = c.Z - ground; var s = new Shapes3(); V3 y = -V3.UY; const int nu = 12; for (int i = 0; i < nu; i++) { double u0 = i/(double)nu, u1 = (i + 1.0)/nu, x0 = 0.03 + 1.05*u0, x1 = 0.03 + 1.05*u1, z0 = (h.Z - 0.02)*(1 - 0.72*u0), z1 = (h.Z - 0.02)*(1 - 0.72*u1); s.Ink(i > 3 && i < 7 ? White : b.Ink, Mat.Cloth); s.Quad(new V3(x0, 0, up - z0), new V3(x1, 0, up - z1), new V3(x1, 0, up + z1), new V3(x0, 0, up + z0), y, y, y, y); }
      art.Sails.Add((new Pose(new V3(c.X, c.Y, ground), Quat.Axis(V3.UZ, 0.7)), s.G.Parts()));
    }

    // ---------- on the stage ----------
    void BuildCourse() {
      clothMat = Variant("things", "CLOTH\n#define MAT 4"); clothMat.SetShaderParameter("noise", noiseTex); footMat = Shaded("contact"); Lay(first); first = null; while (waiting != null) LayNext();
    }
    void Lay(Art a) { if (stage != null) stage.QueueFree(); stage = new Node3D { Name = "Course" }; AddChild(stage); waiting = a; laid = 0; wanted = a.Of; }
    // one mesh per picture, so that a new course does not make the picture stop
    void LayNext() {
      var a = waiting; if (laid < a.Parts.Count) { stage.AddChild(new MeshInstance3D { Mesh = Geo.Upload(a.Parts[laid], Skin) }); laid++; return; } int k = laid - a.Parts.Count;
      if (k < a.Sails.Count) { for (int i = 0; i < 4 && k < a.Sails.Count; i++, k++, laid++) { var m = Geo.Upload(a.Sails[k].Cloth, q => clothMat); m.CustomAabb = new Aabb(new Vector3(-0.3f, 0, -0.5f), new Vector3(1.8f, 7, 1)); stage.AddChild(new MeshInstance3D { Mesh = m, Transform = G(a.Sails[k].At) }); } return; }
      if (a.Feet != null) stage.AddChild(new MeshInstance3D { Mesh = Geo.Upload(a.Feet, q => footMat), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off }); waiting = null;
    }
    void ShowCourse() {
      if (M.Course != wanted) { wanted = M.Course; waiting = null; if (stage != null) stage.Visible = false; var c = wanted; making = Task.Run(() => MakeCourse(c, 4)); }
      if (making != null && making.IsCompleted) { var a = making.Result; making = null; if (a.Of == wanted) Lay(a); } if (waiting != null) LayNext();
    }
  }
}
