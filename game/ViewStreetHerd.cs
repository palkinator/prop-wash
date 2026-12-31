// How the many things of the streets and the games are drawn: a Cast is a shape made once, a Herd draws it many times in one call.
namespace Wash {
  using System; using System.Collections.Generic; using Godot;

  public partial class View {
    // materials of street.gdshader that mean something else than in Mesh.cs
    const Mat Lack = Mat.Carbon, Swing = Mat.Straw, Plate = Mat.Tin, Signal = Mat.Roll;

    sealed class Cast { // a shape as one surface, made on any thread
      readonly Vector3[] p, n; readonly Color[] c; readonly Vector2[] t, o; readonly int[] ix; ArrayMesh mesh; public int Tris { get { return ix.Length/3; } }
      public Cast(Shapes3 s) { var v = s.G.V; int m = s.G.Count; p = new Vector3[m]; n = new Vector3[m]; c = new Color[m]; t = new Vector2[m]; o = new Vector2[m]; for (int i = 0; i < m; i++) { int k = i*Geo.Stride; p[i] = new Vector3(v[k], v[k + 2], -v[k + 1]); n[i] = new Vector3(v[k + 3], v[k + 5], -v[k + 4]); c[i] = new Color(v[k + 6], v[k + 7], v[k + 8], v[k + 9]); t[i] = new Vector2(v[k + 11], v[k + 12]); o[i] = new Vector2(v[k + 10], v[k + 13]); }
        ix = s.G.I.ToArray(); for (int i = 0; i + 2 < ix.Length; i += 3) (ix[i + 1], ix[i + 2]) = (ix[i + 2], ix[i + 1]); }
      public ArrayMesh Up() { if (mesh != null) return mesh; var a = new Godot.Collections.Array(); a.Resize((int)Mesh.ArrayType.Max); a[(int)Mesh.ArrayType.Vertex] = p; a[(int)Mesh.ArrayType.Normal] = n; a[(int)Mesh.ArrayType.Color] = c; a[(int)Mesh.ArrayType.TexUV] = t; a[(int)Mesh.ArrayType.TexUV2] = o; a[(int)Mesh.ArrayType.Index] = ix; mesh = new ArrayMesh(); mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, a); return mesh; }
    }
    static Cast Shape(Action<Shapes3> draw) { var s = new Shapes3(); draw(s); return new Cast(s); }

    // Many of one kind. Rows: 16 numbers for each, twelve of the position, four for the shader. Every now and then it is sorted anew what is near, far or out of sight.
    sealed class Herd {
      const int W = 16; public float[] Rows = new float[16*W]; public int N; public readonly double Near, End; public double Size = 2; readonly MultiMesh near, far; readonly MultiMeshInstance3D nodeN, nodeF; float[] nb, fb; int shownN = -1, shownF = -1; public Action<Herd> State;
      public Herd(Node3D root, Cast a, Cast b, Material look, double close, double end, bool shadow = true, bool only = false) { Near = close; End = end; (near, nodeN) = Set(root, a, look, shadow); if (only) nodeN.CastShadow = GeometryInstance3D.ShadowCastingSetting.ShadowsOnly; if (b != null) (far, nodeF) = Set(root, b, look, false); }
      static (MultiMesh, MultiMeshInstance3D) Set(Node3D root, Cast c, Material look, bool shadow) { var m = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseCustomData = true, Mesh = c.Up(), InstanceCount = 0 }; var i = new MultiMeshInstance3D { Multimesh = m, MaterialOverride = look, CustomAabb = new Aabb(new Vector3(-900, -20, -900), new Vector3(1800, 400, 1800)), CastShadow = shadow ? GeometryInstance3D.ShadowCastingSetting.On : GeometryInstance3D.ShadowCastingSetting.Off, Visible = false }; root.AddChild(i); return (m, i); }
      public void Clear() { N = 0; }
      public void Add(Pose p, double scale, double x, double y, double z, double w) { if ((N + 1)*W > Rows.Length) Array.Resize(ref Rows, Rows.Length*2); Set(Rows, N++*W, p, scale, scale, scale, (float)x, (float)y, (float)z, (float)w); }
      public void Add(Pose p, V3 scale, double x, double y, double z, double w) { if ((N + 1)*W > Rows.Length) Array.Resize(ref Rows, Rows.Length*2); Set(Rows, N++*W, p, scale.X, scale.Y, scale.Z, (float)x, (float)y, (float)z, (float)w); }
      static void Set(float[] b, int o, Pose p, double sx, double sy, double sz, float x, float y, float z, float w) {
        double q0 = p.R.W, q1 = p.R.X, q2 = p.R.Y, q3 = p.R.Z; double ax = 1 - 2*(q2*q2 + q3*q3), ay = 2*(q1*q2 + q0*q3), az = 2*(q1*q3 - q0*q2), bx = 2*(q1*q2 - q0*q3), by = 1 - 2*(q1*q1 + q3*q3), bz = 2*(q2*q3 + q0*q1), cx = 2*(q1*q3 + q0*q2), cy = 2*(q2*q3 - q0*q1), cz = 1 - 2*(q1*q1 + q2*q2); // where x, y, z of the thing point to
        b[o] = (float)(ax*sx); b[o + 1] = (float)(cx*sz); b[o + 2] = (float)(-bx*sy); b[o + 3] = (float)p.P.X; b[o + 4] = (float)(az*sx); b[o + 5] = (float)(cz*sz); b[o + 6] = (float)(-bz*sy); b[o + 7] = (float)p.P.Z; b[o + 8] = (float)(-ay*sx); b[o + 9] = (float)(-cy*sz); b[o + 10] = (float)(by*sy); b[o + 11] = (float)-p.P.Y; b[o + 12] = x; b[o + 13] = y; b[o + 14] = z; b[o + 15] = w; }
      public void Sort(Vector3 eye, Vector3 ahead, double zoom) { // zoom: how many times the picture is enlarged
        State?.Invoke(this); int a = 0, f = 0; if (nb == null || nb.Length != Rows.Length) { nb = new float[Rows.Length]; near.InstanceCount = Rows.Length/W; if (far != null) { fb = new float[Rows.Length]; far.InstanceCount = Rows.Length/W; } shownN = shownF = -1; }
        double n2 = Near*Near*zoom*zoom, e2 = End*End*zoom*zoom, back = -Size - 3; for (int i = 0; i < N; i++) { int o = i*W; double x = Rows[o + 3] - eye.X, y = Rows[o + 7] - eye.Y, z = Rows[o + 11] - eye.Z, d = x*x + y*y + z*z; if (d > e2 || d > 2500 && x*ahead.X + y*ahead.Y + z*ahead.Z < back) continue; // behind the camera only what may throw a shadow into the picture
          if (d < n2 || far == null) Array.Copy(Rows, o, nb, a++*W, W); else Array.Copy(Rows, o, fb, f++*W, W); }
        if (a > 0) near.Buffer = nb; if (a != shownN) { near.VisibleInstanceCount = shownN = a; nodeN.Visible = a > 0; } if (far != null) { if (f > 0) far.Buffer = fb; if (f != shownF) { far.VisibleInstanceCount = shownF = f; nodeF.Visible = f > 0; } }
      }
    }
    // colours of bodies by number: silver, dark grey, black, white, dark blue, red, green, beige, blue, brown, light blue; vans 11 yellow, 12 blue; truck 13; then the balloons from 16: red, yellow, blue, green, orange, violet, pink, light blue, white, and 25 gold
    static readonly V3[] Paints = { new V3(0.70, 0.71, 0.72), new V3(0.36, 0.37, 0.39), new V3(0.15, 0.15, 0.16), new V3(0.88, 0.88, 0.86), new V3(0.13, 0.20, 0.36), new V3(0.60, 0.10, 0.09), new V3(0.17, 0.31, 0.24), new V3(0.70, 0.63, 0.50), new V3(0.20, 0.38, 0.60), new V3(0.33, 0.22, 0.16), new V3(0.52, 0.66, 0.74), new V3(0.86, 0.66, 0.12), new V3(0.22, 0.36, 0.58), new V3(0.80, 0.36, 0.10), new V3(0.5, 0.5, 0.5), new V3(0.5, 0.5, 0.5),
      new V3(0.95, 0.10, 0.10), new V3(1.00, 0.82, 0.08), new V3(0.10, 0.36, 0.95), new V3(0.12, 0.72, 0.22), new V3(1.00, 0.46, 0.05), new V3(0.58, 0.18, 0.80), new V3(1.00, 0.42, 0.66), new V3(0.25, 0.75, 0.95), new V3(0.96, 0.96, 0.96), new V3(1.00, 0.76, 0.22) };
    static ShaderMaterial streetLook; static ShaderMaterial StreetLook() { if (streetLook != null) return streetLook; noiseTex ??= Pic(Grain.N, Image.Format.Rgba8, Grain.Pic, true); streetLook = Shaded("street"); streetLook.SetShaderParameter("noise", noiseTex); var b = new Vector3[32]; for (int i = 0; i < b.Length; i++) { V3 c = i < Paints.Length ? Paints[i] : new V3(0.8, 0.8, 0.8); b[i] = new Vector3((float)(c.X*c.X), (float)(c.Y*c.Y), (float)(c.Z*c.Z)); } streetLook.SetShaderParameter("body", b); return streetLook; }
    // does the sun reach this place, or is a house in the way
    static readonly (V3 Lo, V3 Hi)[] Mill = { (new V3(City.WX0, City.WY0, 0), new V3(City.WX1, City.WY1, City.Eave)), (new V3(160, -146, 0), new V3(186, -130, 15)) }; // the foundry is not in Blocks
    static bool Shades(V3 p, V3 d, V3 lo, V3 hi) { double t0 = 0, t1 = 400; for (int a = 0; a < 3 && t0 < t1; a++) { double u = (lo[a] - p[a])/d[a], v = (hi[a] - p[a])/d[a]; if (u > v) (u, v) = (v, u); t0 = Math.Max(t0, u); t1 = Math.Min(t1, v); } return t0 < t1; }
    bool Sunny(V3 p) { V3 d = SunDir; foreach (var b in ((City)M).Blocks) if (Shades(p, d, b.Lo, b.Top == Top.Gable ? b.Hi + V3.UZ*((b.Ridge - b.Hi.Z)*0.55) : b.Hi)) return false; foreach (var (lo, hi) in Mill) if (Shades(p, d, lo, hi)) return false; return true; }
  }
}
