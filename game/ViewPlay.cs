// The things of the games, in both places: balloons with a string that burst into scraps, parcels, rings to hit, the frames round what is to be photographed. Things are real objects; the light round them (Lights, drawn with the marks of ViewGuide.cs) shows from far away what comes next.
namespace Wash {
  using System; using System.Collections.Generic; using Godot;

  public partial class View {
    Herd balloons, darks, scraps, parcels, rings; Node3D playRoot; readonly Dictionary<Thing, double> alive = new Dictionary<Thing, double>(); Game played; readonly List<Scrap> torn = new List<Scrap>(); readonly Random tear = new Random(9); // alive: what was there last time and how far it was done
    sealed class Scrap { public V3 P, V; public Quat Q = Quat.Identity; public V3 Spin; public double Age, Size; public int Ink; } readonly List<(Pose At, double W, double H, double Age)> flashes = new List<(Pose, double, double, double)>();
    static int BalloonInk(int look) { return look == 9 ? 25 : 16 + Math.Abs(look)%9; }

    partial void BuildPlay() {
      playRoot = new Node3D { Name = "Play" }; AddChild(playRoot); var m = StreetLook(); balloons = new Herd(playRoot, Shape(s => Balloon(s, 26, true)), Shape(s => Balloon(s, 12, false)), m, 25, 500, false) { Size = 3 }; darks = new Herd(playRoot, Shape(s => Balloon(s, 14, false)), null, m, 60, 60, true, true) { Size = 3 }; /* its shadow is thrown by a somewhat smaller one: otherwise the coarse shadow map draws steps on the balloon itself */ scraps = new Herd(playRoot, Shape(Rag), null, m, 120, 120) { Size = 2 }; parcels = new Herd(playRoot, Shape(Parcel), null, m, 300, 300); rings = new Herd(playRoot, Shape(Rings), null, m, 600, 600) { Size = 12 };
    }
    // radius 1; the knot at the bottom, the string three radii long
    static void Balloon(Shapes3 s, int seg, bool fine) {
      int n = seg/2; var p = new List<double>(); p.Add(0); p.Add(-1.24); p.Add(0.10); p.Add(-1.25); p.Add(0.045); p.Add(-1.17); for (int i = 1; i <= n; i++) { double a = -Math.PI/2 + Math.PI*i/n, r = Math.Cos(a), z = Math.Sin(a); if (z < 0) { z *= 1.16; r *= 1 - 0.10*z*z; } else z *= 1.03; p.Add(i == n ? 0 : Math.Max(r, 0.05)); p.Add(z); }
      s.Ink(1, 1, 1, Lack); s.Lathe(seg, false, p.ToArray()); if (!fine) return; s.Ink(0.92, 0.92, 0.90, Mat.Cloth); V3 q = new V3(0, 0, -1.22); for (int i = 1; i <= 7; i++) { V3 w = new V3(0.10*Math.Sin(i*1.1), 0.07*Math.Sin(i*1.7), -1.22 - i*0.42); s.Rod(q, w, 0.010, 5); q = w; }
    }
    static void Rag(Shapes3 s) { s.Ink(1, 1, 1, Lack); foreach (int g in new[] { 1, -1 }) s.Sheet((u, v) => new V3((u - 0.5)*(1 - 0.7*v), (v - 0.5)*1.3, 0.28*Math.Sin(3*u)*(1 - v) + 0.10*Math.Sin(5*v) + 0.004*g), 4, 4, q => V3.UZ*g); }
    static void Parcel(Shapes3 s) { // half edge 1
      V3 card = new V3(0.76, 0.60, 0.42), tape = new V3(0.86, 0.76, 0.56), dark = new V3(0.22, 0.16, 0.12); s.Ink(card, Mat.Paint); s.Box(V3.Zero, new V3(1, 1, 1), 0.03); s.Ink(tape, Mat.Paint); const double e = 1.004; foreach (int k in new[] { -1, 1 }) { s.Poly(V3.UZ*k, new V3(-1, -0.13, k*e), new V3(1, -0.13, k*e), new V3(1, 0.13, k*e), new V3(-1, 0.13, k*e)); s.Poly(V3.UX*k, new V3(k*e, -0.13, 0.55), new V3(k*e, 0.13, 0.55), new V3(k*e, 0.13, 0.99), new V3(k*e, -0.13, 0.99)); s.Poly(V3.UX*k, new V3(k*e, -0.13, -0.55), new V3(k*e, 0.13, -0.55), new V3(k*e, 0.13, -0.99), new V3(k*e, -0.13, -0.99)); }
      s.Ink(dark, Mat.Paint); s.Poly(V3.UZ, new V3(-1, -0.012, 1.007), new V3(1, -0.012, 1.007), new V3(1, 0.012, 1.007), new V3(-1, 0.012, 1.007)); foreach (int k in new[] { -1, 1 }) { V3 n = V3.UY*k; foreach (int i in new[] { -1, 1 }) { double x = i*0.24; s.Poly(n, new V3(x - 0.06, k*e, -0.10), new V3(x + 0.06, k*e, -0.10), new V3(x + 0.06, k*e, 0.34), new V3(x - 0.06, k*e, 0.34)); s.Poly(n, new V3(x - 0.17, k*e, 0.30), new V3(x + 0.17, k*e, 0.30), new V3(x, k*e, 0.58)); } s.Poly(n, new V3(-0.48, k*e, -0.28), new V3(0.48, k*e, -0.28), new V3(0.48, k*e, -0.21), new V3(-0.48, k*e, -0.21)); } // this side up
      s.Ink(0.94, 0.93, 0.90, Mat.Paint); s.Poly(V3.UZ, new V3(0.25, 0.28, e), new V3(0.85, 0.28, e), new V3(0.85, 0.75, e), new V3(0.25, 0.75, e)); s.Ink(dark, Mat.Paint); for (int i = 0; i < 3; i++) s.Poly(V3.UZ, new V3(0.31, 0.38 + i*0.12, 1.008), new V3(0.75 - i*0.08, 0.38 + i*0.12, 1.008), new V3(0.75 - i*0.08, 0.42 + i*0.12, 1.008), new V3(0.31, 0.42 + i*0.12, 1.008));
    }
    static void Rings(Shapes3 s) { // radius 1, a painted tarpaulin; the height is not scaled
      V3 red = new V3(0.86, 0.12, 0.08), white = new V3(0.95, 0.94, 0.91); double[] r = { 1, 0.80, 0.60, 0.40, 0.20 }; for (int i = 0; i < 5; i++) { s.Ink(i%2 == 0 ? red : white, Mat.Paint); if (i < 4) s.Lathe(48, false, r[i], 0.020, r[i + 1], 0.020); else s.Lathe(32, false, r[i], 0.020, 0, 0.020); } s.Ink(0.15, 0.15, 0.15, Mat.Paint); s.Lathe(48, false, 1.012, 0, 1.0, 0.022, 0.985, 0.022);
    }

    double Light_(V3 p) { return !town || Sunny(p) ? 1 : 0; }
    Pose Flat(Thing t) { V3 p = t.At.P; if (town || p.Z > M.Ground(p.X, p.Y) + 0.35) return new Pose(p + V3.UZ*0.012, t.At.R); V3 n = M.GroundN(p.X, p.Y); return new Pose(new V3(p.X, p.Y, M.Ground(p.X, p.Y) + 0.10), Quat.LookZ(n, t.At.X)); } // on the meadow it lies on the grass
    V3 Bob(Thing t) { double w = now == null ? 0 : now.Wind.Len, a = clock*1.3 + t.At.P.X*0.7 + t.At.P.Y*1.1, k = Math.Min(0.10, 0.03 + 0.012*w); return new V3(k*Math.Sin(a), k*Math.Sin(a*0.83 + 1), 0.03*Math.Sin(a*1.7)); }

    partial void ShowPlay(ViewState s, double dt) {
      var g = s.Task as Game; if (g != played) { alive.Clear(); torn.Clear(); flashes.Clear(); played = g; } if (g == null && torn.Count == 0) { if (playRoot.Visible) playRoot.Visible = false; return; } playRoot.Visible = true; balloons.Clear(); darks.Clear(); parcels.Clear(); rings.Clear(); scraps.Clear();
      if (g != null) foreach (var t in g.Things) {
        double was; bool before = alive.TryGetValue(t, out was); if (t.Gone) { if (before) { alive.Remove(t); if (t.Kind == "balloon") Burst(t); } continue; } alive[t] = t.Fill;
        if (t.Kind == "balloon") { V3 o = Bob(t); balloons.Add(new Pose(t.At.P + o, Quat.Exp(new V3(-o.Y, o.X, 0)*1.6)*Quat.Axis(V3.UZ, t.At.P.X)), t.Size, BalloonInk(t.Look), -1, Light_(t.At.P), 0); darks.Add(new Pose(t.At.P + o, Quat.Identity), t.Size*0.84, 16, -1, 1, 0); } else if (t.Kind == "parcel") parcels.Add(t.At, t.Size, 0, 0, Light_(t.At.P), t.Look*0.31%1); else if (t.Kind == "target") rings.Add(Flat(t), new V3(t.Size, t.Size, 1), 0, 0, Light_(t.At.P + V3.UZ), 0); else if (t.Kind == "photo" && before && was < 1 && t.Fill >= 1) flashes.Add((t.At, t.Size*4/3, t.Size, 0)); }
      for (int i = torn.Count - 1; i >= 0; i--) { var c = torn[i]; c.Age += dt; if (c.Age > 2.2 || c.P.Z < M.Ground(c.P.X, c.P.Y) - 0.1) { torn.RemoveAt(i); continue; } c.V += V3.UZ*(-9.8*dt); c.V = c.V*Math.Exp(-dt*(1.5 + c.V.Len*0.55)); c.P += c.V*dt; c.Q = (Quat.Exp(c.Spin*dt)*c.Q).Unit; scraps.Add(new Pose(c.P, c.Q), c.Size, c.Ink, -1, 1, 0); }
      var eye = shot.At.Origin; var ahead = -shot.At.Basis.Z; double zoom = Math.Clamp(Math.Tan(60*Math.PI/180)/Math.Max(0.05, Math.Tan(shot.Fov*Math.PI/360)), 1, 5); balloons.Sort(eye, ahead, zoom); darks.Sort(eye, ahead, zoom); parcels.Sort(eye, ahead, zoom); rings.Sort(eye, ahead, zoom); scraps.Sort(eye, ahead, zoom); for (int i = flashes.Count - 1; i >= 0; i--) { var f = flashes[i]; f.Age += dt; if (f.Age > 0.35) flashes.RemoveAt(i); else flashes[i] = f; }
    }
    void Burst(Thing t) { for (int i = 0; i < 16 && torn.Count < 120; i++) { double a = tear.NextDouble()*2*Math.PI, z = tear.NextDouble()*2 - 1, r = Math.Sqrt(1 - z*z); V3 d = new V3(r*Math.Cos(a), r*Math.Sin(a), z); torn.Add(new Scrap { P = t.At.P + d*(t.Size*0.8), V = d*(4 + 7*tear.NextDouble()), Spin = new V3(tear.NextDouble() - 0.5, tear.NextDouble() - 0.5, tear.NextDouble() - 0.5)*30, Size = t.Size*(0.35 + 0.35*tear.NextDouble()), Ink = BalloonInk(t.Look) }); } }

    static readonly V3 Rim = new V3(0.012, 0.03, 0.028); readonly Mark spot = new Mark { Kind = MarkKind.Spot };
    void Lights(Game g) { // called by Guide: strokes of light for this picture
      foreach (var t in g.Things) { if (t.Gone) continue; double d = (seer - t.At.P).Len;
        if (t.Kind == "balloon") { V3 c = Paints[BalloonInk(t.Look)]; double far = Drone.Smooth(18, 40, d); if (far > 0.01) Lamp(t.At.P, t.Size*1.9, 2.6, c*0.9, (t.Next ? 0.75 : 0.45)*far, t.Next ? 0.35 : 0); if (t.Next) Around(t.At.P, t.Size*1.55, 0); }
        else if (t.Kind == "parcel") { if (t.Next) Around(t.At.P, t.Size*2.2, t.Fill); }
        else if (t.Kind == "target") { if (t.Next) { spot.At = t.At; spot.Size = t.Size + 0.08; spot.Fill = t.Fill; Sign(spot); } else if (t.Fill > 0.99) { var p = Flat(t); Hoop(new Pose(p.P + V3.UZ*0.05, Quat.LookZ(V3.UX, V3.UZ)*Quat.Identity), t.Size + 0.08, 0.02, 0.9, Full, 0.9, 0.1); } }
        else if (t.Kind == "photo") Finder(t, d); }
      foreach (var f in flashes) { double k = 1 - f.Age/0.35; Face(f.At.P + f.At.X*0.05, f.At.Y*f.W, f.At.Z*f.H, new V3(2.2, 2.2, 2.0), 0.8*k*k, 0); }
    }
    void Around(V3 p, double r, double fill) { V3 o = (seer - p).Unit; Hoop(new Pose(p, Quat.LookZ(o.Cross(V3.UZ).Len > 0.05 ? (V3.UZ - o*o.Z).Unit : V3.UX, o)), r, 0.018, 1.0, Next, 0.85, 0.3, fill); } // a ring that always faces the viewer: X of the pose looks at him, its Z is up
    // frame of a camera round the spot: four corners that grow together while the picture is taken
    void Finder(Thing t, double d) {
      double f = Math.Clamp(t.Fill, 0, 1), h = t.Size, w = h*4/3; V3 c = t.At.P + t.At.X*0.05, y = t.At.Y, z = t.At.Z; bool done = f > 0.999, front = (seer - c).Dot(t.At.X) > 0; V3 ink = done ? Full : t.Next ? Next : Later; double a = done ? 0.8 : t.Next ? 1 : 0.8, half = t.Next ? 0.034 : 0.018, least = t.Next ? 1.8 : 1.0, back = t.Next ? 0.35 : 0, part = done ? 1 : 0.30 + 0.70*f;
      foreach (int i in new[] { -1, 1 }) foreach (int k in new[] { -1, 1 }) { V3 p = c + y*(i*w) + z*(k*h), u = p - t.At.X*0.02; double dk = done ? 0.35 : t.Next ? 0.62 : 0.40; Stroke(u, u - y*(i*w*part), half*2.1, least*2.1, Rim, dk, 0, 0.6); Stroke(u, u - z*(k*h*part), half*2.1, least*2.1, Rim, dk, 0, 0.6); /* a dark edge: light alone is lost on a pale wall */ Stroke(p, p - y*(i*w*part), half, least, f > 0 && !done ? V3.Lerp(ink, Full, f) : ink, a, back, 0.6); Stroke(p, p - z*(k*h*part), half, least, f > 0 && !done ? V3.Lerp(ink, Full, f) : ink, a, back, 0.6); }
      if (!t.Next || done) return; double pane = 0.22*(1 - Drone.Smooth(0.05, 0.16, h/d)); if (pane > 0.01) Face(c, y*w, z*h, ink, pane, 0.4); double q = Math.Min(0.14, h*0.2); Stroke(c - y*q, c + y*q, half*0.6, least*0.7, ink, a*0.8, back); Stroke(c - z*q, c + z*q, half*0.6, least*0.7, ink, a*0.8, back);
      if (d > 7 && front) { double size = Math.Clamp(d/20, 1, 2.6), seen = Drone.Smooth(7, 12, d); V3 o = seer - c; for (int k = 0; k < 2; k++) { V3 tip = c + t.At.X*((0.5 + 0.8*k)*size); Chevron(tip, -t.At.X, Math.Abs(o.Unit.Dot(t.At.X)) > 0.97 ? z : seer - tip, 0.30*size, 0.30*size, 0.030*size, 1.1, ink, seen*(1 - 0.25*k), back); } } // from far away: arrows towards the wall
    }
  }
}
