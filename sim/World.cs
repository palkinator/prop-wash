// What the drone can hit or fly into: the ground, solid things and leaves. Also the wind. No Godot here, see Core.cs.
namespace Wash {
  using System; using System.Collections.Generic;

  public enum Stuff { Grass, Wood, Metal, Fabric, Straw, Rubber, Stone }
  public struct Touch { public V3 N; public double D; public Stuff On; } // N: away from the surface, D: distance, negative inside

  public class Solid { // capsule from A to B, or a box
    public bool IsBox, Glass; /* Glass: lets the light of the sky through */ public V3 A, B, Half; public double R; public Pose At; public Stuff On; public V3 Lo, Hi;
    public static Solid Rod(V3 a, V3 b, double r, Stuff on) { V3 e = new V3(r, r, r); return new Solid { A = a, B = b, R = r, On = on, Lo = V3.Min(a, b) - e, Hi = V3.Max(a, b) + e }; }
    public static Solid Box(Pose at, V3 half, Stuff on) {
      V3 x = at.X*half.X, y = at.Y*half.Y, z = at.Z*half.Z, e = new V3(Math.Abs(x.X) + Math.Abs(y.X) + Math.Abs(z.X), Math.Abs(x.Y) + Math.Abs(y.Y) + Math.Abs(z.Y), Math.Abs(x.Z) + Math.Abs(y.Z) + Math.Abs(z.Z));
      return new Solid { IsBox = true, At = at, Half = half, On = on, Lo = at.P - e, Hi = at.P + e };
    }
    public double Dist(V3 p, out V3 n) {
      if (!IsBox) { V3 d = B - A, q = p - A; double l = d.Len2, t = l < 1e-12 ? 0 : Math.Clamp(q.Dot(d)/l, 0, 1); V3 g = q - d*t; double m = g.Len; n = m < 1e-9 ? d.Perp : g/m; return m - R; }
      V3 c = At.Inv*p, h = Half, o = new V3(Math.Max(Math.Abs(c.X) - h.X, 0), Math.Max(Math.Abs(c.Y) - h.Y, 0), Math.Max(Math.Abs(c.Z) - h.Z, 0)); double far = o.Len;
      if (far > 1e-9) { n = At.R*(new V3(o.X*Math.Sign(c.X), o.Y*Math.Sign(c.Y), o.Z*Math.Sign(c.Z))/far); return far; }
      double ix = h.X - Math.Abs(c.X), iy = h.Y - Math.Abs(c.Y), iz = h.Z - Math.Abs(c.Z); // inside: the nearest face
      if (ix <= iy && ix <= iz) { n = At.X*(c.X < 0 ? -1 : 1); return -ix; } if (iy <= iz) { n = At.Y*(c.Y < 0 ? -1 : 1); return -iy; } n = At.Z*(c.Z < 0 ? -1 : 1); return -iz;
    }
  }
  public struct Leaves { public V3 P; public double R, Thick; } // ball of twigs and leaves: slows the drone down and tangles the props

  public class World {
    public readonly List<Mover> Movers = new List<Mover>(); // what drives around right now
    public readonly List<Solid> Solids = new List<Solid>(); public readonly List<Leaves> Green = new List<Leaves>();
    public virtual double Ground(double x, double y) { return 0; }
    public V3 GroundN(double x, double y) { const double e = 0.05; return new V3(Ground(x - e, y) - Ground(x + e, y), Ground(x, y - e) - Ground(x, y + e), 2*e).Unit; }

    // ---------- finding what is near: a grid of 6 m squares ----------
    const double Cell = 6; readonly Dictionary<long, List<Solid>> solid = new Dictionary<long, List<Solid>>(); readonly Dictionary<long, List<Leaves>> green = new Dictionary<long, List<Leaves>>();
    static readonly List<Solid> none = new List<Solid>(); static readonly List<Leaves> bare = new List<Leaves>();
    static int C(double v) { return (int)Math.Floor(v/Cell); } static long Key(int x, int y) { return ((long)x << 32) ^ (uint)y; }
    public void Index() { // call once after everything has been added; things reach half a metre into the neighbouring squares
      const double m = 0.5; solid.Clear(); green.Clear();
      foreach (var s in Solids) for (int x = C(s.Lo.X - m); x <= C(s.Hi.X + m); x++) for (int y = C(s.Lo.Y - m); y <= C(s.Hi.Y + m); y++) { List<Solid> l; if (!solid.TryGetValue(Key(x, y), out l)) solid[Key(x, y)] = l = new List<Solid>(); l.Add(s); }
      foreach (var g in Green) for (int x = C(g.P.X - g.R - m); x <= C(g.P.X + g.R + m); x++) for (int y = C(g.P.Y - g.R - m); y <= C(g.P.Y + g.R + m); y++) { List<Leaves> l; if (!green.TryGetValue(Key(x, y), out l)) green[Key(x, y)] = l = new List<Leaves>(); l.Add(g); }
    }
    // things that come and go with a course; Solids itself stays as it was built
    public void Put(List<Solid> more) { const double m = 0.5; foreach (var s in more) for (int x = C(s.Lo.X - m); x <= C(s.Hi.X + m); x++) for (int y = C(s.Lo.Y - m); y <= C(s.Hi.Y + m); y++) { List<Solid> l; if (!solid.TryGetValue(Key(x, y), out l)) solid[Key(x, y)] = l = new List<Solid>(); l.Add(s); } }
    public void Take(List<Solid> gone) { const double m = 0.5; foreach (var s in gone) for (int x = C(s.Lo.X - m); x <= C(s.Hi.X + m); x++) for (int y = C(s.Lo.Y - m); y <= C(s.Hi.Y + m); y++) { List<Solid> l; if (solid.TryGetValue(Key(x, y), out l)) l.Remove(s); } }
    public List<Solid> SolidsAt(V3 p) { List<Solid> l; return solid.TryGetValue(Key(C(p.X), C(p.Y)), out l) ? l : none; }
    public List<Leaves> GreenAt(V3 p) { List<Leaves> l; return green.TryGetValue(Key(C(p.X), C(p.Y)), out l) ? l : bare; }
    public double Clear(V3 p) { double d = p.Z - Ground(p.X, p.Y); V3 n; foreach (var s in SolidsAt(p)) d = Math.Min(d, s.Dist(p, out n)); foreach (var m in Movers) if ((m.At.P - p).Len < m.Reach + 0.6) { V3 q = m.At.Inv*p; foreach (var s in m.Parts) d = Math.Min(d, s.Dist(q, out n)); } return d; } // exact only up to half a metre
    // is the straight line between two points free, for the radio picture: metres of wood and leaves in the way
    public double Blocked(V3 a, V3 b) { double sum = 0, l = (b - a).Len; int n = (int)Math.Min(120, l/1.5) + 1; V3 q; for (int i = 1; i < n; i++) { V3 p = V3.Lerp(a, b, i/(double)n); double w = l/n; if (p.Z < Ground(p.X, p.Y)) { sum += 4*w; continue; } foreach (var s in SolidsAt(p)) if (s.Dist(p, out q) < 0) { sum += 2*w; break; } foreach (var g in GreenAt(p)) if ((p - g.P).Len2 < g.R*g.R) { sum += w*g.Thick; break; } } return sum; }

    // how far one can see from a in direction d (length 1): metres to the first solid thing, bush or the ground, or 'most'. Exact for boxes and rods; what drives is left out
    public double Ray(V3 a, V3 d, double most, bool leaves = true) {
      double best = most; int x = int.MinValue, y = 0; for (double t = 0; ; t += 1.5) { double s = Math.Min(t, best); V3 p = a + d*s; if (t > 0 && p.Z < Ground(p.X, p.Y)) { best = Math.Min(best, Math.Max(0, s - 0.75)); } int cx = C(p.X), cy = C(p.Y); if (cx != x || cy != y) { x = cx; y = cy; foreach (var o in SolidsAt(p)) best = Math.Min(best, Enter(o, a, d, best)); if (leaves) foreach (var g in GreenAt(p)) { V3 q = a - g.P; double b = q.Dot(d), c = q.Len2 - g.R*g.R*0.8, k = b*b - c; if (k > 0 && -b + Math.Sqrt(k) > 0) best = Math.Min(best, Math.Max(0, -b - Math.Sqrt(k))); } } if (t >= best) return best; } }
    static double Enter(Solid o, V3 a, V3 d, double most) {
      double t0 = 0, t1 = most; for (int i = 0; i < 3; i++) if (!Slab(a[i] - (o.Lo[i] + o.Hi[i])/2, d[i], (o.Hi[i] - o.Lo[i])/2, ref t0, ref t1)) return most; if (!o.IsBox) { // rod: the nearest approach of the two lines
        V3 u = o.B - o.A, w = a - o.A; double uu = u.Len2, ud = u.Dot(d), uw = u.Dot(w), dw = d.Dot(w), k = uu - ud*ud, t = k < 1e-9 ? t0 : Math.Clamp((ud*uw - uu*dw)/k, 0, most), s = uu < 1e-12 ? 0 : Math.Clamp((uw + ud*t)/uu, 0, 1); t = Math.Clamp(ud*s - dw, 0, most); return (w + d*t - u*s).Len2 < o.R*o.R ? Math.Max(0, t - o.R) : most; }
      V3 p = At_(o, a - o.At.P), v = At_(o, d); t0 = 0; t1 = most; for (int i = 0; i < 3; i++) if (!Slab(p[i], v[i], o.Half[i], ref t0, ref t1)) return most; return t0; }
    static V3 At_(Solid o, V3 v) { return o.At.R.Inv*v; } static bool Slab(double p, double v, double h, ref double t0, ref double t1) { if (Math.Abs(v) < 1e-12) return Math.Abs(p) <= h; double a = (-h - p)/v, b = (h - p)/v; if (a > b) { double c = a; a = b; b = c; } if (a > t0) t0 = a; if (b < t1) t1 = b; return t0 <= t1; }
    public bool Sees(V3 a, V3 b) { V3 d = b - a; double l = d.Len; return l < 0.05 || Ray(a, d/l, l) >= l - 0.02; }

    // ---------- wind ----------
    public double WindSpeed; public double WindFrom = 0.6; // mean at 10 m height; direction in radians
    readonly double[] gust = new double[3]; Random rnd = new Random(5);
    public void Seed(int s) { rnd = new Random(s); Array.Clear(gust, 0, 3); clock = lee = 0; leeAt = V3.Zero; } // the same wind from the beginning
    public static double Normal(Random r) { return Math.Sqrt(-2*Math.Log(1 - r.NextDouble()))*Math.Cos(2*Math.PI*r.NextDouble()); }
    public void Blow(double dt) { // turbulence as filtered noise, slow and strong along the ground, quicker and weaker upwards
      double s = WindSpeed; for (int i = 0; i < 3; i++) { double tau = i < 2 ? 1.6 : 0.6, dev = s*(i < 2 ? 0.22 : 0.10); gust[i] += -gust[i]*dt/tau + dev*Math.Sqrt(2*dt/tau)*Normal(rnd); }
      clock += dt;
    }
    // Smaller gusts are a pattern that drifts along with the wind, so each propeller meets its own piece of it. Behind houses and trees the wind is weaker and more restless.
    double clock, lee; V3 leeAt; static readonly (V3 K, V3 A, double F)[] eddies = Eddies(); static (V3, V3, double)[] Eddies() { var r = new Random(23); var l = new (V3, V3, double)[9]; double sum = 0; for (int i = 0; i < l.Length; i++) { double wave = 1.2*Math.Pow(1.5, i), a = Math.Pow(wave, 1/3.0), t = r.NextDouble()*2*Math.PI, z = r.NextDouble()*1.2 - 0.6, q = Math.Sqrt(1 - z*z); V3 k = new V3(q*Math.Cos(t), q*Math.Sin(t), z), side = k.Cross(new V3(r.NextDouble() - 0.5, r.NextDouble() - 0.5, r.NextDouble() - 0.5)).Unit; l[i] = (k*(2*Math.PI/wave), side*a, r.NextDouble()*2*Math.PI); sum += a*a/2; } for (int i = 0; i < l.Length; i++) l[i].Item2 = l[i].Item2*(1/Math.Sqrt(sum)); return l; }
    public void Shelter(V3 p, double dt) { // looks against the wind for what stands in its way
      if (WindSpeed <= 0) return; V3 way = new V3(-Math.Cos(WindFrom), -Math.Sin(WindFrom), 0), n; double want = 0; for (double d = 1; d < 25 && want == 0; d += 1) { V3 q = p + way*d; if (q.Z < Ground(q.X, q.Y)) want = 0.8*Math.Exp(-d/16); foreach (var s in SolidsAt(q)) if (s.Dist(q, out n) < 0) { want = 0.8*Math.Exp(-d/16); break; } if (want == 0) foreach (var g in GreenAt(q)) if ((q - g.P).Len2 < g.R*g.R) { want = 0.55*Math.Exp(-d/14); break; } }
      lee += (want - lee)*Math.Min(1, dt/0.25); leeAt = p;
    }
    public V3 Wind(V3 p) { if (WindSpeed <= 0) return V3.Zero; double h = Math.Max(0.05, p.Z - Ground(p.X, p.Y)), k = Math.Clamp(Math.Log(1 + h/0.06)/Math.Log(1 + 10/0.06), 0, 1.35); double hid = (p - leeAt).Len2 < 16 ? lee : 0; V3 small = V3.Zero, at = p - new V3(Math.Cos(WindFrom), Math.Sin(WindFrom), 0)*(WindSpeed*clock);
      foreach (var (q, a, f) in eddies) small += a*Math.Sin(q.Dot(at) + f); small *= WindSpeed*0.11*(1 + 1.2*hid); return new V3((WindSpeed*Math.Cos(WindFrom) + gust[0])*(1 - hid) + small.X, (WindSpeed*Math.Sin(WindFrom) + gust[1])*(1 - hid) + small.Y, gust[2]*Math.Min(1, h/3) + small.Z)*k; }
  }
}
