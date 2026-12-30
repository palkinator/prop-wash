// Mesh builder, taken over from Orbital Rigger and given texture coordinates. Everything is drawn in the local frame 'At'; triangles come out counter-clockwise seen from outside.
namespace Wash {
  using System; using System.Collections.Generic; using Godot;

  public enum Mat { Paint, Metal, Carbon, Wood, Cloth, Straw, Tin, Rubber, Glass, Glow, Roll }
  public class Geo {
    public const int Stride = 15; // position 3, normal 3, colour 4 (sRGB; the fourth is a random number per piece), material, u, v (metres, u along the grain), open to the sky 0..1, to the sun 0..1
    public readonly List<float> V = new List<float>(); public readonly List<int> I = new List<int>(); public int Count { get { return V.Count/Stride; } }

    // one surface per material. Rig axes (x, y, z) become Godot axes (x, z, -y), and Godot's front faces are clockwise. Arrays can be made on any thread, the mesh is made by Upload.
    public class Part { public Mat Mat; public Vector3[] P, N; public Color[] C; public Vector2[] T, O; public int[] I; }
    public List<Part> Parts() {
      var all = new List<Part>(); int n = Count; var map = new int[n]; var idx = new List<int>(); var src = new List<int>();
      foreach (Mat mat in Enum.GetValues(typeof(Mat))) {
        Array.Fill(map, -1); idx.Clear(); src.Clear();
        for (int t = 0; t + 2 < I.Count; t += 3) { if ((int)(V[I[t]*Stride + 10] + 0.5f) != (int)mat) continue; for (int k = 0; k < 3; k++) { int v = I[t + (k == 0 ? 0 : 3 - k)]; if (map[v] < 0) { map[v] = src.Count; src.Add(v); } idx.Add(map[v]); } }
        if (idx.Count == 0) continue; int m = src.Count; var p = new Part { Mat = mat, P = new Vector3[m], N = new Vector3[m], C = new Color[m], T = new Vector2[m], O = new Vector2[m], I = idx.ToArray() };
        for (int i = 0; i < m; i++) { int o = src[i]*Stride; p.P[i] = new Vector3(V[o], V[o + 2], -V[o + 1]); p.N[i] = new Vector3(V[o + 3], V[o + 5], -V[o + 4]); p.C[i] = new Color(V[o + 6], V[o + 7], V[o + 8], V[o + 9]); p.T[i] = new Vector2(V[o + 11], V[o + 12]); p.O[i] = new Vector2(V[o + 13], V[o + 14]); }
        all.Add(p);
      }
      return all;
    }
    public static ArrayMesh Upload(List<Part> parts, Func<Mat, Material> look) {
      var mesh = new ArrayMesh(); foreach (var p in parts) {
        var a = new Godot.Collections.Array(); a.Resize((int)Mesh.ArrayType.Max); a[(int)Mesh.ArrayType.Vertex] = p.P; a[(int)Mesh.ArrayType.Normal] = p.N; a[(int)Mesh.ArrayType.Color] = p.C; a[(int)Mesh.ArrayType.TexUV] = p.T; a[(int)Mesh.ArrayType.TexUV2] = p.O; a[(int)Mesh.ArrayType.Index] = p.I;
        mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, a); mesh.SurfaceSetMaterial(mesh.GetSurfaceCount() - 1, look(p.Mat)); }
      return mesh;
    }
  }

  public class Shapes3 {
    public readonly Geo G = new Geo(); public Pose At = Pose.Identity; public int Grain; // axis of the current local frame the grain runs along
    float r = 0.8f, g = 0.8f, b = 0.8f, w, m; double turn = -1, face; const double Tau = 2*Math.PI; public readonly Random Rnd = new Random(4); float su, sv;
    public int Tris { get { return G.I.Count/3; } }

    public Shapes3 Ink(V3 colour, Mat mat = Mat.Paint) { r = (float)colour.X; g = (float)colour.Y; b = (float)colour.Z; m = (int)mat; return Next(); }
    public Shapes3 Ink(double x, double y, double z, Mat mat = Mat.Paint) { return Ink(new V3(x, y, z), mat); }
    public Shapes3 Next() { w = (float)Rnd.NextDouble(); su = (float)Rnd.NextDouble()*7; sv = (float)Rnd.NextDouble()*7; return this; } // the next piece gets another cut of the texture
    public void In(Pose p, Action draw) { Pose old = At; At = old*p; draw(); At = old; }
    // orientation with Z along z and Y as close as possible to up: for things that stand upright on a wall
    public static Quat Aim(V3 z, V3 up) { return Quat.LookZ(z, up.Cross(z)); }

    // ---------- raw faces ----------
    int Add(V3 p, V3 n) {
      double u, t; if (turn > 0) { u = p.Z; double k = Math.Max(1, Math.Round(Tau*turn/0.5))*0.5; t = Math.Atan2(p.Y, p.X); if (t - face > Math.PI) t -= Tau; else if (face - t > Math.PI) t += Tau; t *= k/Tau; if (Math.Abs(n.Z) > 0.8) { u = p.X; t = p.Y; } }
      else { int c = Grain, d = (c + 1)%3, e = (c + 2)%3; double ac = Math.Abs(n[c]), ad = Math.Abs(n[d]), ae = Math.Abs(n[e]); if (ac > ad && ac > ae) { u = p[d]; t = p[e]; } else { u = p[c]; t = ad > ae ? p[e] : p[d]; } }
      p = At*p; n = (At.R*n).Unit; var v = G.V; int i = G.Count;
      v.Add((float)p.X); v.Add((float)p.Y); v.Add((float)p.Z); v.Add((float)n.X); v.Add((float)n.Y); v.Add((float)n.Z); v.Add(r); v.Add(g); v.Add(b); v.Add(w); v.Add(m); v.Add((float)u + (m == 2 || m == 4 || m == 10 ? 0 : su)); v.Add((float)t + (m == 2 || m == 4 || m == 10 || turn > 0 ? 0 : sv)); v.Add(1); v.Add(1); return i;
    }
    public void Tri(V3 a, V3 b2, V3 c, V3 na, V3 nb, V3 nc) { V3 s = (b2 - a).Cross(c - a); if (s.Len < 1e-14) return; int k = G.Count; Add(a, na); Add(b2, nb); Add(c, nc); bool flip = s.Dot(na + nb + nc) < 0; G.I.Add(k); G.I.Add(k + (flip ? 2 : 1)); G.I.Add(k + (flip ? 1 : 2)); }

    // flat convex polygon; the corner order may be either way round, n says which side is outside
    public void Poly(V3 n, params V3[] p) {
      V3 s = V3.Zero; for (int i = 1; i + 1 < p.Length; i++) s += (p[i] - p[0]).Cross(p[i+1] - p[0]); if (s.Len < 1e-10) return;
      int k = G.Count; foreach (var q in p) Add(q, n); bool flip = s.Dot(n) < 0;
      for (int i = 1; i + 1 < p.Length; i++) { if ((p[i] - p[0]).Cross(p[i+1] - p[0]).Len < 1e-12) continue; G.I.Add(k); G.I.Add(k + (flip ? i + 1 : i)); G.I.Add(k + (flip ? i : i + 1)); }
    }
    // smooth quad a b c d (in ring order) with a normal per corner
    public void Quad(V3 a, V3 b, V3 c, V3 d, V3 na, V3 nb, V3 nc, V3 nd) {
      V3 u = (b - a).Cross(c - a), w = (c - a).Cross(d - a), n = na + nb + nc + nd; bool t1 = u.Len > 1e-12, t2 = w.Len > 1e-12; if (!t1 && !t2) return;
      int k = G.Count; Add(a, na); Add(b, nb); Add(c, nc); Add(d, nd); bool flip = (u + w).Dot(n) < 0;
      if (t1) { G.I.Add(k); G.I.Add(k + (flip ? 2 : 1)); G.I.Add(k + (flip ? 1 : 2)); }
      if (t2) { G.I.Add(k); G.I.Add(k + (flip ? 3 : 2)); G.I.Add(k + (flip ? 2 : 3)); }
    }
    // free-form sheet f(u, v), u and v in 0..1; 'outside' is any direction on the outer side, given at the point itself
    public void Sheet(Func<double, double, V3> f, int nu, int nv, Func<V3, V3> outside) {
      var p = new V3[nu + 1, nv + 1]; var n = new V3[nu + 1, nv + 1]; const double e = 1e-4;
      for (int i = 0; i <= nu; i++) for (int j = 0; j <= nv; j++) {
        double u = i/(double)nu, v = j/(double)nv; p[i, j] = f(u, v);
        V3 du = f(Math.Min(1, u + e), v) - f(Math.Max(0, u - e), v), dv = f(u, Math.Min(1, v + e)) - f(u, Math.Max(0, v - e)), q = du.Cross(dv).Unit;
        V3 o = outside(p[i, j]); n[i, j] = q.Len < 0.5 ? o.Unit : q.Dot(o) < 0 ? -q : q;
      }
      for (int i = 0; i < nu; i++) for (int j = 0; j < nv; j++) Quad(p[i, j], p[i+1, j], p[i+1, j+1], p[i, j+1], n[i, j], n[i+1, j], n[i+1, j+1], n[i, j+1]);
    }

    // ---------- solids ----------
    // box with bevelled edges; bevel 0 gives a plain 12-triangle box
    public void Box(V3 c, V3 h, double bevel = 0.006) {
      double e = Math.Min(bevel, 0.45*Math.Min(h.X, Math.Min(h.Y, h.Z)));
      for (int a = 0; a < 3; a++) for (int s = -1; s <= 1; s += 2) { // six faces
        int u = (a + 1)%3, v = (a + 2)%3; V3 n = V3.Zero; n[a] = s; var q = new V3[4];
        for (int k = 0; k < 4; k++) { V3 p = c; p[a] += s*h[a]; p[u] += (k == 0 || k == 3 ? -1 : 1)*(h[u] - e); p[v] += (k < 2 ? -1 : 1)*(h[v] - e); q[k] = p; } Poly(n, q);
      }
      if (e <= 0) return;
      for (int a = 0; a < 3; a++) for (int su = -1; su <= 1; su += 2) for (int sv = -1; sv <= 1; sv += 2) { // twelve edges, running along axis a
        int u = (a + 1)%3, v = (a + 2)%3; V3 n = V3.Zero; n[u] = su; n[v] = sv; var q = new V3[4];
        for (int k = 0; k < 4; k++) { V3 p = c; p[a] += (k == 0 || k == 3 ? -1 : 1)*(h[a] - e); p[u] += su*(h[u] - (k < 2 ? 0 : e)); p[v] += sv*(h[v] - (k < 2 ? e : 0)); q[k] = p; } Poly(n.Unit, q);
      }
      for (int k = 0; k < 8; k++) { V3 s = new V3((k & 1)*2 - 1, (k & 2) - 1, (k & 4)/2 - 1), p = c + new V3(s.X*(h.X - e), s.Y*(h.Y - e), s.Z*(h.Z - e)); Poly(s.Unit, p + V3.UX*(s.X*e), p + V3.UY*(s.Y*e), p + V3.UZ*(s.Z*e)); }
    }
    public void Box(Pose p, V3 h, double bevel = 0.006) { In(p, () => Box(V3.Zero, h, bevel)); }

    // Turned part about local Z. Profile: r,z pairs, walked with the material on the left (up along an outer wall, down along a bore).
    // Start and end on the axis, or on the same point, to get a closed solid. flat: n-sided prism whose first corner is at pi/n, like Shape.Frustum.
    public void Lathe(int seg, bool flat, params double[] rz) { Arc(seg, flat, 0, Tau, rz); }
    public void Arc(int seg, bool flat, double a0, double a1, params double[] rz) {
      double most = 0; for (int i = 0; i < rz.Length; i += 2) most = Math.Max(most, rz[i]); turn = most; int n = rz.Length/2 - 1; var nr = new double[n]; var nz = new double[n]; bool loop = rz[0] == rz[2*n] && rz[1] == rz[2*n + 1] && rz[0] > 0;
      for (int i = 0; i < n; i++) { double dr = rz[2*i + 2] - rz[2*i], dz = rz[2*i + 3] - rz[2*i + 1], l = Math.Max(1e-12, Math.Sqrt(dr*dr + dz*dz)); nr[i] = dz/l; nz[i] = -dr/l; }
      double off = flat && a1 - a0 > 6 ? Math.PI/seg : 0;
      for (int i = 0; i < n; i++) {
        double r0 = rz[2*i], z0 = rz[2*i + 1], r1 = rz[2*i + 2], z1 = rz[2*i + 3]; if (Math.Abs(r0 - r1) + Math.Abs(z0 - z1) < 1e-9) continue;
        double ar = nr[i], az = nz[i], br = ar, bz = az; // blend normals across shallow kinks, keep edges above 40 degrees sharp
        int p = i > 0 ? i - 1 : loop ? n - 1 : -1, q = i + 1 < n ? i + 1 : loop ? 0 : -1;
        if (!flat && p >= 0 && nr[p]*ar + nz[p]*az > 0.766) { ar += nr[p]; az += nz[p]; } if (!flat && q >= 0 && nr[q]*br + nz[q]*bz > 0.766) { br += nr[q]; bz += nz[q]; }
        for (int k = 0; k < seg; k++) {
          double t0 = a0 + off + (a1 - a0)*k/seg, t1 = a0 + off + (a1 - a0)*(k + 1)/seg, m0 = flat ? (t0 + t1)/2 : t0, m1 = flat ? m0 : t1; face = Math.IEEERemainder((t0 + t1)/2, Tau);
          Quad(Cyl(r0, t0, z0), Cyl(r0, t1, z0), Cyl(r1, t1, z1), Cyl(r1, t0, z1), Cyl(ar, m0, az), Cyl(ar, m1, az), Cyl(br, m1, bz), Cyl(br, m0, bz));
        }
      }
      turn = -1;
    }
    public static V3 Cyl(double rad, double ang, double z) { return new V3(rad*Math.Cos(ang), rad*Math.Sin(ang), z); }
    // solid disc or drum from z0 to z1 with bevelled rims
    public void Drum(double rad, double z0, double z1, double bevel = 0.005, int seg = 24) { double e = Math.Min(bevel, 0.45*(z1 - z0)); if (e <= 0) Lathe(seg, false, 0, z0, rad, z0, rad, z1, 0, z1); else Lathe(seg, false, 0, z0, rad - e, z0, rad, z0 + e, rad, z1 - e, rad - e, z1, 0, z1); }
    // flat ring with a hole
    public void Ring(double ri, double ro, double z0, double z1, double bevel = 0.004, int seg = 32) { double e = Math.Min(bevel, 0.4*Math.Min(ro - ri, z1 - z0)); Lathe(seg, false, ri, z0, ro - e, z0, ro, z0 + e, ro, z1 - e, ro - e, z1, ri + e, z1, ri, z1 - e, ri, z0); }
    public void Torus(double R, double rad, double z, int seg = 32, int tube = 10) { var p = new double[2*tube + 2]; for (int i = 0; i <= tube; i++) { double a = Tau*(i%tube)/tube; p[2*i] = R + rad*Math.Cos(a); p[2*i + 1] = z + rad*Math.Sin(a); } Lathe(seg, false, p); }
    public void TorusArc(double R, double rad, double a0, double a1, int seg = 8, int tube = 12) { var p = new double[2*tube + 2]; for (int i = 0; i <= tube; i++) { double a = Tau*(i%tube)/tube; p[2*i] = R + rad*Math.Cos(a); p[2*i + 1] = rad*Math.Sin(a); } Arc(seg, false, a0, a1, p); }
    public void Ball(V3 c, double rad, int seg = 16, double squash = 1) { int h = seg/2; var p = new double[2*h + 2]; for (int i = 0; i <= h; i++) { double a = -Math.PI/2 + Math.PI*i/h; p[2*i] = i == 0 || i == h ? 0 : rad*Math.Cos(a); p[2*i + 1] = rad*squash*Math.Sin(a); } In(new Pose(c, Quat.Identity), () => Lathe(seg, false, p)); }
    // round bar between two points
    public void Rod(V3 a, V3 b2, double rad, int seg = 10) { double l = (b2 - a).Len; if (l < 1e-6) return; In(new Pose(a, Quat.LookZ(b2 - a, (b2 - a).Perp)), () => Lathe(seg, false, 0, 0, rad, 0, rad, l, 0, l)); }
    // square bar between two points, one pair of faces turned towards 'side'
    public void Bar(V3 a, V3 b2, double half, V3 side, double bevel = 0.003) { double l = (b2 - a).Len; Box(new Pose((a + b2)*0.5, Quat.LookZ(b2 - a, side)), new V3(half, half, l/2), bevel); }

    // straight extrusion of a convex outline (x,y pairs, either way round) from z0 to z1, bevelled top and bottom, rounded sides stay smooth
    public void Prism(double z0, double z1, double bevel, params double[] xy) {
      int n = xy.Length/2; var p = new V3[n]; double area = 0; for (int i = 0; i < n; i++) p[i] = new V3(xy[2*i], xy[2*i + 1], 0); for (int i = 0; i < n; i++) area += p[i].Cross(p[(i + 1)%n]).Z; if (area < 0) Array.Reverse(p);
      var e = new V3[n]; for (int i = 0; i < n; i++) { V3 d = (p[(i + 1)%n] - p[i]).Unit; e[i] = new V3(d.Y, -d.X, 0); } // outward normal of edge i
      var q = new V3[n]; for (int i = 0; i < n; i++) { V3 s = e[(i + n - 1)%n] + e[i]; q[i] = p[i] - s*(bevel*2/s.Len2); }
      V3 lo = V3.UZ*z0, hi = V3.UZ*z1, up = V3.UZ*bevel; var top = new V3[n]; var bot = new V3[n]; for (int i = 0; i < n; i++) { top[i] = q[i] + hi; bot[i] = q[i] + lo; } Poly(V3.UZ, top); Poly(-V3.UZ, bot);
      for (int i = 0; i < n; i++) { int j = (i + 1)%n; V3 na = e[i], nb = e[i]; if (e[(i + n - 1)%n].Dot(e[i]) > 0.766) na = (na + e[(i + n - 1)%n]).Unit; if (e[j].Dot(e[i]) > 0.766) nb = (nb + e[j]).Unit;
        Quad(p[i] + lo + up, p[j] + lo + up, p[j] + hi - up, p[i] + hi - up, na, nb, nb, na);
        if (bevel > 0) { Quad(p[i] + hi - up, p[j] + hi - up, q[j] + hi, q[i] + hi, na + V3.UZ, nb + V3.UZ, nb + V3.UZ, na + V3.UZ); Quad(p[i] + lo + up, p[j] + lo + up, q[j] + lo, q[i] + lo, na - V3.UZ, nb - V3.UZ, nb - V3.UZ, na - V3.UZ); } }
    }

    // ---------- pipes, rails, cables ----------
    // round pipe along a path whose corners are rounded with radius 'bend'
    public void Pipe(double rad, double bend, int seg, params V3[] path) {
      var p = new List<V3> { path[0] };
      for (int i = 1; i + 1 < path.Length; i++) { V3 a = path[i-1] - path[i], c = path[i+1] - path[i]; double d = Math.Min(bend, 0.48*Math.Min(a.Len, c.Len)); V3 s = path[i] + a.Unit*d, t = path[i] + c.Unit*d; for (int k = 0; k <= 4; k++) { double u = k/4.0; p.Add(V3.Lerp(V3.Lerp(s, path[i], u), V3.Lerp(path[i], t, u), u)); } }
      p.Add(path[path.Length - 1]); for (int i = p.Count - 1; i > 0; i--) if ((p[i] - p[i-1]).Len < 1e-6) p.RemoveAt(i);
      int n = p.Count; V3 side = (p[1] - p[0]).Perp; V3[] ring = null, norm = null;
      for (int i = 0; i < n; i++) {
        V3 t = ((i + 1 < n ? p[i+1] - p[i] : V3.Zero).Unit + (i > 0 ? p[i] - p[i-1] : V3.Zero).Unit).Unit; side = (side - t*side.Dot(t)).Unit; V3 up = t.Cross(side); var r2 = new V3[seg]; var n2 = new V3[seg];
        for (int k = 0; k < seg; k++) { double a = Tau*k/seg; n2[k] = side*Math.Cos(a) + up*Math.Sin(a); r2[k] = p[i] + n2[k]*rad; }
        if (i == 0) Poly(-t, r2); else for (int k = 0; k < seg; k++) { int l = (k + 1)%seg; Quad(ring[k], ring[l], r2[l], r2[k], norm[k], norm[l], n2[l], n2[k]); }
        if (i == n - 1) Poly(t, r2); ring = r2; norm = n2;
      }
    }
    public void Bolt(V3 p, V3 n, double rad = 0.010) { In(new Pose(p, Quat.LookZ(n, n.Perp)), () => Lathe(6, true, rad*1.0, 0, rad, rad*0.8, 0, rad*0.8)); }
    public void BoltRing(double R, int count, double z, double rad = 0.010, double phase = 0) { for (int i = 0; i < count; i++) Bolt(Cyl(R, phase + Tau*i/count, z), V3.UZ, rad); }

    // ---------- lettering: strokes on the XY plane of p, centred, facing +Z ----------
    static readonly Dictionary<char, string> Font = new Dictionary<char, string> {
      {'A',"000416364440 0343"},{'B',"00063645443303 3342413000"},{'C',"4536160501103041"},{'D',"00063645413000"},{'E',"46060040 0333"},{'F',"460600 0333"},{'G',"45361605011030414323"},{'H',"0006 4046 0343"},{'I',"2026"},{'J',"4641301001"},{'K',"0006 460340"},{'L',"060040"},{'M',"0006234640"},
      {'N',"00064046"},{'O',"100105163645413010"},{'P',"00063645443303"},{'Q',"100105163645413010 2240"},{'R',"00063645443303 2340"},{'S',"453616050413334241301001"},{'T',"0646 2026"},{'U',"060110304146"},{'V',"062046"},{'W',"0610233046"},{'X',"0046 0640"},{'Y',"062346 2320"},{'Z',"06460040"},
      {'0',"100105163645413010 1135"},{'1',"152620 1030"},{'2',"05163645440040"},{'3',"05163645443313 334241301001"},{'4',"30360242"},{'5',"460603334241301001"},{'6',"4536160501103041423303"},{'7',"064610"},{'8',"13040516364544331302011030414233"},{'9',"01103041453616050413 1343"},{'-',"1333"},{'/',"0046"} };
    public static double TextWidth(string s, double h) { return (s.Length*5.6 - 1.6)*h/6; }
    // round > 0: bent around a cylinder of that radius whose axis is parallel to Y, so that letters lie on a curved wall
    public void Text(string s, double h, Pose p, double round = 0, double fat = 0.075) {
      double k = h/6, w = h*fat, x = -TextWidth(s, h)/2;
      In(p, () => { foreach (char c in s.ToUpperInvariant()) { string f; if (Font.TryGetValue(c, out f)) foreach (string line in f.Split(' ')) for (int i = 0; i + 3 < line.Length; i += 2) {
            V3 a = new V3(x + (line[i] - '0')*k, (line[i+1] - '0' - 3)*k, 0), e = new V3(x + (line[i+2] - '0')*k, (line[i+3] - '0' - 3)*k, 0), d = (e - a).Unit*w, n = new V3(-d.Y, d.X, 0); a -= d*0.8; e += d*0.8; if (round <= 0) Poly(V3.UZ, a - n, e - n, e + n, a + n); else { Func<V3, V3> bend = q => new V3(round*Math.Sin(q.X/round), q.Y, round*Math.Cos(q.X/round) - round); double m = (a.X + e.X)/2/round; Poly(new V3(Math.Sin(m), 0, Math.Cos(m)), bend(a - n), bend(e - n), bend(e + n), bend(a + n)); } }
          x += 5.6*k; } });
    }
  }
}
