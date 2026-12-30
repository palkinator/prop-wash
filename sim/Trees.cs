// Trees grow here once, from a seed. The picture and the collisions use the same trunk, branches and clumps of leaves.
namespace Wash {
  using System; using System.Collections.Generic;

  public struct Limb { public V3 A, B; public double Ra, Rb; }        // tapering piece of wood
  public class Tree { public readonly List<Limb> Wood = new List<Limb>(); public readonly List<Leaves> Clumps = new List<Leaves>(); public double Height; public int Kind; public V3 Tint; } // Kind: 0 broadleaf, 1 conifer, 2 bush

  public static class Trees {
    public static readonly Tree[] All = { Broad(1, 15, 0.30, 0.95, new V3(0.20, 0.30, 0.09)), Broad(2, 12, 0.22, 0.75, new V3(0.25, 0.35, 0.10)), Broad(3, 17, 0.36, 1.10, new V3(0.17, 0.27, 0.08)), Broad(4, 9, 0.15, 0.62, new V3(0.30, 0.37, 0.12)), Conifer(5, 18, 0.24, new V3(0.09, 0.17, 0.08)), Conifer(6, 13, 0.18, new V3(0.11, 0.20, 0.09)), Bush(7, new V3(0.22, 0.30, 0.10)), Bush(8, new V3(0.27, 0.32, 0.12)) };

    static V3 Dir(double az, double up) { return new V3(Math.Cos(az)*Math.Cos(up), Math.Sin(az)*Math.Cos(up), Math.Sin(up)); }
    static Tree Broad(int seed, double h, double rad, double wide, V3 tint) {
      var r = new Random(seed); var t = new Tree { Height = h, Tint = tint }; double fork = h*0.30; V3 p = V3.Zero, d = V3.UZ; double ra = rad; const int n = 7;
      for (int i = 0; i < n; i++) { // trunk, leaning a little here and there
        d = (d + new V3(r.NextDouble() - 0.5, r.NextDouble() - 0.5, 0)*0.22 + V3.UZ*0.15).Unit; V3 q = p + d*(h*0.80/n); double rb = rad*(1 - 0.80*(i + 1)/n); t.Wood.Add(new Limb { A = p, B = q, Ra = i == 0 ? rad*1.35 : ra, Rb = rb });
        if (q.Z > fork) for (int k = 0; k < 3; k++) Branch(t, r, q, Dir(i*2.4 + k*2.1 + r.NextDouble()*0.7, 0.35 + 0.5*i/n + 0.25*r.NextDouble()), h*0.30*wide*(1.15 - 0.55*i/n), rb*0.62, 0, h);
        p = q; ra = rb; }
      Clump(t, r, p + V3.UZ*h*0.04, h*0.10); return t;
    }
    static void Branch(Tree t, Random r, V3 a, V3 d, double len, double rad, int level, double h) {
      V3 p = a; int n = level == 0 ? 3 : 2; double ra = rad; for (int i = 0; i < n; i++) {
        d = (d + new V3(r.NextDouble() - 0.5, r.NextDouble() - 0.5, r.NextDouble() - 0.35)*0.45).Unit; V3 q = p + d*(len/n); double rb = Math.Max(0.012, ra*0.68); t.Wood.Add(new Limb { A = p, B = q, Ra = ra, Rb = rb });
        if (level < 1 && i > 0) for (int k = 0; k < 2; k++) { V3 s = (d + d.Perp*(k == 0 ? 0.9 : -0.9) + new V3(r.NextDouble() - 0.5, r.NextDouble() - 0.5, r.NextDouble())*0.6).Unit; Branch(t, r, q, s, len*0.50, rb*0.7, level + 1, h); }
        p = q; ra = rb; }
      Clump(t, r, p, h*(level == 0 ? 0.085 : 0.070)*(0.85 + 0.4*r.NextDouble()));
    }
    static void Clump(Tree t, Random r, V3 p, double rad) { t.Clumps.Add(new Leaves { P = p, R = rad, Thick = 1 }); }
    static Tree Conifer(int seed, double h, double rad, V3 tint) {
      var r = new Random(seed); var t = new Tree { Height = h, Kind = 1, Tint = tint }; t.Wood.Add(new Limb { A = V3.Zero, B = V3.UZ*h*0.5, Ra = rad*1.2, Rb = rad*0.62 }); t.Wood.Add(new Limb { A = V3.UZ*h*0.5, B = V3.UZ*h, Ra = rad*0.62, Rb = 0.02 });
      for (double z = h*0.13; z < h*0.97; z += h*0.055) { double w = h*0.20*Math.Pow(1 - z/h, 0.8) + 0.15; int n = w > 1.6 ? 6 : 5; double a0 = r.NextDouble()*6; for (int k = 0; k < n; k++) { V3 e = V3.UZ*(z - w*0.28) + Dir(a0 + k*2*Math.PI/n + r.NextDouble()*0.4, 0)*(w*(0.85 + 0.3*r.NextDouble())); t.Wood.Add(new Limb { A = V3.UZ*z, B = e, Ra = 0.030, Rb = 0.012 }); t.Clumps.Add(new Leaves { P = V3.Lerp(V3.UZ*z, e, 0.62), R = w*0.45, Thick = 0.8 }); } }
      t.Clumps.Add(new Leaves { P = V3.UZ*h*0.97, R = 0.35, Thick = 0.6 }); return t;
    }
    static Tree Bush(int seed, V3 tint) { var r = new Random(seed); var t = new Tree { Height = 1.8, Kind = 2, Tint = tint }; for (int i = 0; i < 7; i++) { V3 e = Dir(i*0.9 + r.NextDouble()*0.5, 0.5 + 0.7*r.NextDouble())*(0.8 + 0.5*r.NextDouble()); t.Wood.Add(new Limb { A = V3.Zero, B = e, Ra = 0.022, Rb = 0.010 }); Clump(t, r, e, 0.42 + 0.2*r.NextDouble()); } return t; }
  }
}
