// What always stands on the meadow: shed, tower, bales, flags, landing mat, the pilot's table; the gates are in ViewCourse.cs. Built from the lists of Meadow, so that picture and collision agree.
namespace Wash {
  using System; using System.Collections.Generic; using System.Threading.Tasks; using Godot;

  public partial class View {
    readonly List<List<Geo.Part>> things = new List<List<Geo.Part>>(); List<Geo.Part> flagCloth; readonly List<Node3D> sails = new List<Node3D>(); readonly List<double> sailYaw = new List<double>();
    static readonly Dictionary<Mat, ShaderMaterial> looks = new Dictionary<Mat, ShaderMaterial>();
    static Material Skin(Mat m) { ShaderMaterial s; if (!looks.TryGetValue(m, out s)) { s = Variant("things", "MAT " + (int)m); s.SetShaderParameter("noise", noiseTex); looks[m] = s; } return s; }
    static Pose Turned(V3 p, V3 x, V3 y) { return new Pose(p, Quat.FromM(M3.Cols(x, y, x.Cross(y)))); }
    static readonly V3 StrawInk = new V3(0.70, 0.60, 0.36);

    void MakeThings() {
      var jobs = new List<Action<Shapes3>>(); var near = new List<List<Beam>>(); Action<List<Beam>, Action<Shapes3>> add = (b, a) => { near.Add(b); jobs.Add(a); };
      foreach (V3 c in new[] { Meadow.Shed, Meadow.Tower }) { var b = M.Beams.FindAll(x => new V3(x.At.P.X - c.X, x.At.P.Y - c.Y, 0).Len < 12); add(b, s => { s.Rnd.NextDouble(); foreach (var x in b) Timber(s, x); }); }
      add(null, s => { foreach (var p in F.Bales) BaleOf(s, p); }); add(null, s => { MatOf(s, Meadow.Pad); Camp(s); foreach (var f in F.Flags) { s.Ink(0.80, 0.81, 0.82, Mat.Metal); s.Rod(f.P - V3.UZ*0.1, f.P + V3.UZ*3.6, 0.022, 10); s.Ink(0.15, 0.15, 0.16, Mat.Rubber); s.Rod(f.P - V3.UZ*0.02, f.P + V3.UZ*0.35, 0.026, 10); s.Ball(f.P + V3.UZ*3.6, 0.028, 10); } });
      var made = new List<Geo.Part>[jobs.Count]; Parallel.For(0, jobs.Count, i => { var s = new Shapes3(); jobs[i](s); if (near[i] != null) Shelter(s.G, near[i]); made[i] = s.G.Parts(); }); things.AddRange(made);
      var c2 = new Shapes3(); Sail(c2); flagCloth = c2.G.Parts(); MakeDrone();
    }

    // how much sky and sun each corner sees past the beams: without it the inside of the shed would be as bright as the meadow
    static void Shelter(Geo g, List<Beam> beams) {
      const int D = 22; var dirs = new V3[D]; for (int i = 0; i < D; i++) { double z = 1 - (2*i + 1.0)/D, a = i*2.39996, r = Math.Sqrt(1 - z*z); dirs[i] = new V3(r*Math.Cos(a), r*Math.Sin(a), z); } var inv = beams.ConvertAll(b => b.At.Inv).ToArray(); var half = beams.ConvertAll(b => b.Half).ToArray();
      Func<V3, V3, bool> free = (p, d) => { for (int k = 0; k < inv.Length; k++) { V3 o = inv[k]*p, e = inv[k].R*d, h = half[k]; double t0 = 0, t1 = 30; for (int a = 0; a < 3 && t0 <= t1; a++) { double v = Math.Abs(e[a]) < 1e-9 ? 1e-9 : e[a], u = (-h[a] - o[a])/v, w = (h[a] - o[a])/v; t0 = Math.Max(t0, Math.Min(u, w)); t1 = Math.Min(t1, Math.Max(u, w)); } if (t0 <= t1 && t1 > 0.03) return false; } return true; };
      var all = g.V; var res = new float[g.Count*2]; Parallel.For(0, g.Count, i => { int o = i*Geo.Stride; V3 n = new V3(all[o + 3], all[o + 4], all[o + 5]), p = new V3(all[o], all[o + 1], all[o + 2]) + n*0.035; double sum = 0, seen = 0; foreach (V3 d in dirs) { double w = d.Dot(n); if (w < 0.08) continue; sum += w; if (free(p, d)) seen += w; } res[2*i] = (float)(0.12 + 0.88*seen/Math.Max(sum, 1e-6)); res[2*i + 1] = free(p + n*0.02, SunDir) ? 1 : 0; });
      for (int i = 0; i < g.Count; i++) { all[i*Geo.Stride + 13] = res[2*i]; all[i*Geo.Stride + 14] = res[2*i + 1]; }
    }

    static double[] Rounded(double hx, double hy, double r, int n = 4) { var o = new List<double>(); for (int c = 0; c < 4; c++) for (int k = 0; k <= n; k++) { double a = (c + k/(double)n)*Math.PI/2; o.Add((c == 0 || c == 3 ? 1 : -1)*(hx - r) + r*Math.Cos(a)); o.Add((c < 2 ? 1 : -1)*(hy - r) + r*Math.Sin(a)); } return o.ToArray(); }

    // ---------- shed and tower ----------
    static void Timber(Shapes3 s, Beam b) {
      V3 h = b.Half; Func<double> any = () => s.Rnd.NextDouble();
      if (b.Round) { s.Ink(b.Ink, Mat.Wood); s.In(b.At, () => s.Lathe(12, false, 0, -h.Z, h.X*0.94, -h.Z, h.X, -h.Z + 0.03, h.X*0.97, 0, h.X, h.Z - 0.03, h.X*0.94, h.Z, 0, h.Z)); return; }
      s.In(b.At, () => {
        if (b.On == Stuff.Metal) { Tin(s, b); return; }
        if (b.On == Stuff.Straw) { s.Ink(StrawInk*(0.92 + 0.12*any()), Mat.Straw); s.Grain = 0; s.Box(V3.Zero, h - new V3(0.01, 0.01, 0.01), 0.045); s.Ink(0.13, 0.23, 0.42, Mat.Rubber); for (int k = -1; k <= 1; k += 2) s.Box(new V3(k*0.24, 0, 0), new V3(0.004, h.Y - 0.004, h.Z - 0.004), 0.002);
          Fuzz(s, 160, () => { int a = s.Rnd.Next(3); V3 p = new V3(any()*2 - 1, any()*2 - 1, any()*2 - 1), n = V3.Zero; double g = p[a] < 0 ? -1 : 1; p[a] = g; n[a] = g; return (new V3(p.X*(h.X - 0.02), p.Y*(h.Y - 0.02), p.Z*(h.Z - 0.02)), n); }); return; }
        if (h.Y > 2.19 && h.Z < 0.08 && h.X < 2.21) { // floor of the tower: boards on joists
          int n = 27; double w = 2*h.Y/n; s.Grain = 0; for (int i = 0; i < n; i++) { s.Ink(b.Ink*(0.88 + 0.2*any()), Mat.Wood); s.Box(new V3(0.012*(any() - 0.5), -h.Y + (i + 0.5)*w, h.Z - 0.021), new V3(h.X - 0.012, w/2 - 0.005, 0.020), 0.003); } s.Grain = 1; for (int i = -2; i <= 2; i++) { s.Ink(b.Ink*0.8, Mat.Wood); s.Box(new V3(i*1.02, 0, -0.014), new V3(0.04, h.Y - 0.02, 0.055), 0.004); } return; }
        if (h.Y > 1.4 && h.Y < 1.6 && h.Z < 0.06) { // roof of the tower: boards down the slope, joints covered by battens
          int n = 26; double w = 2*h.X/n; s.Grain = 1; for (int i = 0; i < n; i++) { s.Ink(b.Ink*(0.85 + 0.25*any()), Mat.Wood); s.Box(new V3(-h.X + (i + 0.5)*w, 0.02*(any() - 0.5), 0.005), new V3(w/2 - 0.001, h.Y - 0.01, 0.014), 0.002); if (i > 0) { s.Ink(b.Ink*(0.8 + 0.2*any()), Mat.Wood); s.Box(new V3(-h.X + i*w, 0, 0.031), new V3(0.022, h.Y - 0.01, 0.012), 0.002); } } s.Grain = 0; for (int i = -1; i <= 1; i++) { s.Ink(b.Ink*0.7, Mat.Wood); s.Box(new V3(0, i*1.1, -0.030), new V3(h.X - 0.1, 0.035, 0.020), 0.003); } return; }
        if (h.X > 5 && h.Y < 0.05) { // wall: boards of 4 m, joints on the posts
          s.Grain = 0; for (int i = -1; i <= 1; i++) { s.Ink(b.Ink*(0.80 + 0.35*any()), Mat.Wood); double e = h.X/3; s.Box(new Pose(new V3(i*2*e, 0.004*(any() - 0.5), 0.004*(any() - 0.5)), Quat.Axis(V3.UY, 0.003*(any() - 0.5))), new V3(e - 0.004, h.Y - 0.006, h.Z - 0.004), 0.004); s.Ink(0.25, 0.22, 0.20, Mat.Metal); for (int k = 0; k < 4; k++) s.Bolt(new V3(i*2*e + (k < 2 ? -1 : 1)*(e - 0.06), h.Y - 0.007, (k%2*2 - 1)*0.10), V3.UY, 0.006); } return; }
        s.Ink(b.Ink*(0.9 + 0.2*any()), Mat.Wood); s.Grain = h.X > h.Y && h.X > h.Z ? 0 : h.Y > h.Z ? 1 : 2; s.Box(V3.Zero, h, 0.010);
      }); s.Grain = 0;
    }
    static void Tin(Shapes3 s, Beam b) { // corrugated sheets on purlins
      V3 h = b.Half; const double wave = 0.120, deep = 0.017; int n = (int)(2*h.X/wave)*6; const int rows = 5; s.Grain = 1; Func<int, double> z = i => 0.030 + deep*Math.Cos(i*Math.PI/3), dz = i => -deep*2*Math.PI/wave*Math.Sin(i*Math.PI/3);
      for (int i = 0; i < n; i++) { if (i%42 == 0) s.Ink(b.Ink*(0.88 + 0.26*s.Rnd.NextDouble()), Mat.Tin); double x0 = -h.X + 2*h.X*i/n, x1 = -h.X + 2*h.X*(i + 1)/n; V3 na = new V3(-dz(i), 0, 1).Unit, nb = new V3(-dz(i + 1), 0, 1).Unit;
        for (int j = 0; j < rows; j++) { double y0 = -h.Y + 2*h.Y*j/rows, y1 = -h.Y + 2*h.Y*(j + 1)/rows; for (int k = 0; k < 2; k++) { double t = k == 0 ? 0 : -0.002, g = k == 0 ? 1 : -1; s.Quad(new V3(x0, y0, z(i) + t), new V3(x1, y0, z(i + 1) + t), new V3(x1, y1, z(i + 1) + t), new V3(x0, y1, z(i) + t), na*g, nb*g, nb*g, na*g); } } }
      s.Grain = 0; for (int i = 0; i < 4; i++) for (int k = -1; k <= 1; k++) { s.Ink(0.35, 0.28, 0.20, Mat.Wood); s.Box(new V3(k*h.X*0.655, -h.Y + 0.22 + i*(2*h.Y - 0.44)/3, -0.022), new V3(h.X*0.325, 0.045, 0.032), 0.004); }
    }

    // ---------- straw ----------
    static void Fuzz(Shapes3 s, int count, Func<(V3, V3)> spot) { for (int i = 0; i < count; i++) { var (p, n) = spot(); s.Ink(StrawInk*(0.75 + 0.55*s.Rnd.NextDouble()), Mat.Straw); V3 any = new V3(s.Rnd.NextDouble() - 0.5, s.Rnd.NextDouble() - 0.5, s.Rnd.NextDouble() - 0.5), d = (n*(0.2 + 0.5*s.Rnd.NextDouble()) + any*1.6).Unit, w = d.Cross(n + any).Unit*0.0022, up = d.Cross(w).Unit; double l = 0.04 + 0.09*s.Rnd.NextDouble(); V3 e = p + d*l; s.Quad(p - w, p + w, e + w, e - w, up, up, up, up); s.Quad(p - w, p + w, e + w, e - w, -up, -up, -up, -up); } }
    static void BaleOf(Shapes3 s, Pose at) {
      const double R = Meadow.BaleR, W = Meadow.BaleW; double ph = s.Rnd.NextDouble()*6; Pose p = at*Turned(V3.Zero, V3.UX, -V3.UZ); Func<double, double> lump = a => 1 + 0.010*Math.Sin(3*a + ph) + 0.008*Math.Sin(7*a + 2*ph) + 0.005*Math.Sin(13*a);
      s.In(p, () => { int from = s.G.Count; s.Ink(StrawInk*0.97, Mat.Straw); s.Lathe(48, false, R - 0.05, -W + 0.004, R - 0.012, -W + 0.03, R, -W + 0.10, R - 0.004, -0.2, R, 0.15, R, W - 0.10, R - 0.012, W - 0.03, R - 0.05, W - 0.004); s.Ink(StrawInk, Mat.Roll); s.Lathe(48, false, 0, -W - 0.012, R*0.5, -W - 0.008, R - 0.05, -W + 0.004); s.Lathe(48, false, R - 0.05, W - 0.004, R*0.5, W + 0.008, 0, W + 0.012);
        var v = s.G.V; for (int i = from; i < s.G.Count; i++) { int o = i*Geo.Stride; V3 q = s.At.Inv*new V3(v[o], v[o + 1], v[o + 2]); double k = lump(Math.Atan2(q.Y, q.X)); q = s.At*new V3(q.X*k, q.Y*k, q.Z); v[o] = (float)q.X; v[o + 1] = (float)q.Y; v[o + 2] = (float)q.Z; if (q.Z < at.P.Z - R*0.55) { v[o + 13] = 0.45f; } } // darker at the foot
        Fuzz(s, 380, () => { double a = s.Rnd.NextDouble()*6.283; bool end = s.Rnd.NextDouble() < 0.4; int g = s.Rnd.Next(2)*2 - 1; double r = end ? R*Math.Sqrt(s.Rnd.NextDouble())*0.97 : R*lump(a)*0.995; return (Shapes3.Cyl(r, a, end ? g*(W + 0.002) : (s.Rnd.NextDouble()*2 - 1)*(W - 0.03)), end ? V3.UZ*g : Shapes3.Cyl(1, a, 0)); }); });
    }

    // ---------- landing mat, flags, the pilot's place ----------
    static void MatOf(Shapes3 s, V3 pad) {
      V3 orange = new V3(0.88, 0.36, 0.07), white = new V3(0.92, 0.92, 0.90); s.In(new Pose(pad, Quat.Identity), () => { s.Ink(orange, Mat.Cloth); s.Lathe(64, false, 0.60, 0.0002, 0.598, 0.0016, 0.45, 0.0018, 0, 0.0018); s.Ink(0.10, 0.10, 0.11, Mat.Cloth); s.Lathe(64, false, 0.602, 0.0004, 0.601, 0.0032, 0.586, 0.0032, 0.585, 0.0012); s.Ink(white, Mat.Cloth); s.Lathe(64, false, 0.50, 0.0022, 0.50, 0.0026, 0.445, 0.0026, 0.445, 0.0022);
        foreach (int k in new[] { -1, 1 }) s.Poly(V3.UZ, new V3(-0.24, k*0.17 - 0.042, 0.0026), new V3(0.24, k*0.17 - 0.042, 0.0026), new V3(0.24, k*0.17 + 0.042, 0.0026), new V3(-0.24, k*0.17 + 0.042, 0.0026)); s.Poly(V3.UZ, new V3(-0.042, -0.128, 0.0026), new V3(0.042, -0.128, 0.0026), new V3(0.042, 0.128, 0.0026), new V3(-0.042, 0.128, 0.0026));
        s.Poly(V3.UZ, new V3(0.30, -0.06, 0.0027), new V3(0.30, 0.06, 0.0027), new V3(0.39, 0, 0.0027)); // towards the first gate
        for (int i = 0; i < 6; i++) { double a = i*Math.PI/3 + 0.5; s.Ink(0.75, 0.76, 0.78, Mat.Metal); s.In(new Pose(Shapes3.Cyl(0.572, a, 0), Quat.Identity), () => s.Ring(0.006, 0.012, 0.001, 0.005, 0.001, 12)); } });
    }
    static double SailWide(double t) { return 0.66*Math.Min(1, 0.72 + 0.4*t)*Math.Sqrt(Math.Max(0, 1 - Math.Pow(Math.Max(0, (t - 0.62)/0.38), 2.4))); } // t: 0 foot .. 1 tip
    static void Sail(Shapes3 s) { const int nu = 9, nv = 36; double lo = 0.95, hi = 3.56; V3 a = new V3(0.88, 0.36, 0.07), b = new V3(0.92, 0.92, 0.90), c = new V3(0.10, 0.32, 0.56);
      for (int j = 0; j < nv; j++) for (int i = 0; i < nu; i++) { double t0 = j/(double)nv, t1 = (j + 1.0)/nv, w0 = SailWide(t0), w1 = SailWide(t1), u0 = i/(double)nu, u1 = (i + 1.0)/nu, z0 = lo + (hi - lo)*t0, z1 = lo + (hi - lo)*t1; s.Ink(j < 14 ? a : j < 17 ? b : j < 29 ? c : j < 31 ? b : a, Mat.Cloth); s.Grain = 0; s.Quad(new V3(0.02 + w0*u0, 0, z0), new V3(0.02 + w0*u1, 0, z0), new V3(0.02 + w1*u1, 0, z1), new V3(0.02 + w1*u0, 0, z1), -V3.UY, -V3.UY, -V3.UY, -V3.UY); } }

    // folding table with batteries, a camp chair, a bag; for the collisions they are in Meadow.Camp, somewhat simpler
    void Camp(Shapes3 s) {
      V3 black = new V3(0.10, 0.10, 0.11), alu = new V3(0.75, 0.76, 0.78), green = new V3(0.22, 0.27, 0.20); Action<V3, V3, double> tube = (p, q, r) => s.Rod(p, q, r, 10);
      s.In(new Pose(F.Table, Quat.Axis(V3.UZ, Meadow.TableYaw)), () => {
        s.Ink(0.55, 0.52, 0.47); s.Box(new V3(0, 0, 0.700), new V3(0.27, 0.42, 0.012), 0.004); s.Ink(alu, Mat.Metal); s.Box(new V3(0, 0, 0.684), new V3(0.265, 0.415, 0.008), 0.003); for (int k = -1; k <= 1; k += 2) { tube(new V3(-0.23, k*0.36, 0.0), new V3(0.22, k*0.36, 0.68), 0.010); tube(new V3(0.23, k*0.345, 0.0), new V3(-0.22, k*0.345, 0.68), 0.010); } tube(new V3(-0.22, -0.36, 0.03), new V3(-0.22, 0.36, 0.03), 0.008); tube(new V3(0.22, -0.345, 0.03), new V3(0.22, 0.345, 0.03), 0.008);
        for (int i = 0; i < 3; i++) { s.In(new Pose(new V3(0.10 - 0.035*i, -0.22 + 0.055*i, 0.712 + 0.0215), Quat.Axis(V3.UZ, 0.15*i - 0.1)), () => { s.Ink(0.12, 0.12, 0.13, Mat.Rubber); s.Box(V3.Zero, new V3(0.038, 0.0185, 0.021), 0.004); s.Ink(0.86, 0.36, 0.07, Mat.Rubber); s.Box(V3.Zero, new V3(0.018, 0.0187, 0.0212), 0.004); s.Ink(0.80, 0.65, 0.10); s.Box(new V3(-0.062, 0.01, -0.012), new V3(0.008, 0.008, 0.0045), 0.001); s.Ink(0.6, 0.05, 0.04, Mat.Rubber); s.Pipe(0.0018, 0.01, 6, new V3(-0.037, 0.006, 0.010), new V3(-0.055, 0.006, 0.004), new V3(-0.056, 0.007, -0.012)); }); }
        s.In(new Pose(new V3(-0.02, 0.16, 0.712), Quat.Axis(V3.UZ, 0.5)), () => { s.Ink(black, Mat.Rubber); s.Box(new V3(0, 0, 0.028), new V3(0.10, 0.075, 0.028), 0.012); s.Ink(0.18, 0.19, 0.20); s.Box(new V3(0.0, 0, 0.057), new V3(0.05, 0.04, 0.002), 0.001); s.Ink(0.05, 0.10, 0.11, Mat.Glass); s.Box(new V3(-0.045, 0, 0.0585), new V3(0.02, 0.03, 0.0015), 0.0005); }); // charger
        s.Ink(0.30, 0.42, 0.55, Mat.Glass); s.In(new Pose(-0.17, -0.30, 0.712), () => { s.Lathe(20, false, 0, 0, 0.030, 0, 0.033, 0.006, 0.033, 0.15, 0.026, 0.175, 0.014, 0.19, 0.014, 0.20, 0, 0.20); s.Ink(0.85, 0.85, 0.85); s.Drum(0.016, 0.196, 0.214, 0.002, 16); });
      });
      s.In(new Pose(F.Chair, Quat.Axis(V3.UZ, Meadow.ChairYaw)), () => { // camp chair, looking along +x
        s.Ink(0.30, 0.31, 0.33, Mat.Metal); foreach (int k in new[] { -1, 1 }) { double y = k*0.27; tube(new V3(0.24, y, 0.01), new V3(-0.20, y*0.96, 0.46), 0.009); tube(new V3(-0.24, y, 0.01), new V3(0.22, y*0.96, 0.44), 0.009); tube(new V3(-0.18, y*0.97, 0.40), new V3(-0.36, y*0.93, 0.93), 0.009); tube(new V3(0.22, y, 0.02), new V3(0.22, y, 0.62), 0.009); s.Ink(green*0.8, Mat.Cloth); s.Box(new V3(-0.03, y, 0.625), new V3(0.27, 0.030, 0.006), 0.004); s.Ink(0.30, 0.31, 0.33, Mat.Metal); } tube(new V3(0.24, -0.27, 0.02), new V3(-0.24, 0.27, 0.02), 0.008); tube(new V3(-0.24, -0.27, 0.02), new V3(0.24, 0.27, 0.02), 0.008);
        s.Ink(green, Mat.Cloth); foreach (int g in new[] { 1, -1 }) { V3 o = V3.UZ*g; s.Sheet((u, v) => new V3(-0.21 + 0.44*u, (v - 0.5)*0.53, 0.445 - 0.055*Math.Sin(Math.PI*v)*Math.Sin(Math.PI*(0.15 + 0.7*u)) + 0.0015*g), 8, 10, q => o); V3 f = new V3(1, 0, 0.35)*g; s.Sheet((u, v) => new V3(-0.195 - 0.155*u - 0.045*Math.Sin(Math.PI*v) + 0.0015*g, (v - 0.5)*0.51, 0.44 + 0.47*u), 6, 10, q => f); }
      });
      s.In(new Pose(F.Bag, Quat.Axis(V3.UZ, Meadow.BagYaw)), () => { // rucksack
        s.Grain = 2; s.Ink(0.15, 0.17, 0.20, Mat.Cloth); s.In(new Pose(V3.Zero, Quat.Axis(V3.UY, -0.10)), () => { s.Prism(0.0, 0.46, 0.045, Rounded(0.10, 0.15, 0.06, 5)); s.In(new Pose(0.105, 0, 0.04), () => s.Prism(0, 0.24, 0.02, Rounded(0.04, 0.115, 0.03, 5))); s.Ink(0.86, 0.36, 0.07, Mat.Cloth); s.Box(new V3(0.146, 0, 0.24), new V3(0.002, 0.09, 0.004), 0.001); s.Ink(black, Mat.Rubber); s.Pipe(0.009, 0.03, 8, new V3(-0.06, -0.05, 0.45), new V3(-0.06, -0.05, 0.51), new V3(-0.06, 0.05, 0.51), new V3(-0.06, 0.05, 0.45)); foreach (int k in new[] { -1, 1 }) s.Pipe(0.012, 0.05, 8, new V3(-0.09, k*0.08, 0.42), new V3(-0.16, k*0.09, 0.36), new V3(-0.15, k*0.10, 0.14), new V3(-0.09, k*0.11, 0.06)); }); s.Grain = 0; });
    }

    void BuildThings() {
      foreach (var t in things) AddChild(new MeshInstance3D { Mesh = Geo.Upload(t, Skin) }); things.Clear();
      var cloth = Variant("things", "CLOTH\n#define MAT 4"); cloth.SetShaderParameter("noise", noiseTex); var mesh = Geo.Upload(flagCloth, m => cloth); mesh.CustomAabb = new Aabb(new Vector3(-0.8f, 0.8f, -0.8f), new Vector3(1.8f, 3, 1.6f)); foreach (var f in F.Flags) { var n = new MeshInstance3D { Mesh = mesh, Position = G(f.P) }; AddChild(n); sails.Add(n); sailYaw.Add(0.4); }
    }
    void ShowThings(ViewState s, double dt) { // the flags turn with the wind
      double w = Math.Sqrt(s.Wind.X*s.Wind.X + s.Wind.Y*s.Wind.Y), to = Math.Atan2(s.Wind.Y, s.Wind.X); for (int i = 0; i < sails.Count; i++) { if (w > 0.3) sailYaw[i] += Math.IEEERemainder(to + 0.10*Math.Sin(clock*0.7 + i*2) - sailYaw[i], 2*Math.PI)*Math.Min(1, dt*w*0.5); sails[i].Rotation = new Vector3(0, (float)sailYaw[i], 0); }
    }
  }
}
