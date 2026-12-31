// Life in the streets: vehicles, lamps, furniture. Everything exists once as a shape and is drawn many times in one call (MultiMesh); close by in full, further away in a simple form, and not at all where it could not be seen. The shapes are in ViewStreetCars.cs and ViewStreetThings.cs.
namespace Wash {
  using System; using System.Collections.Generic; using System.Threading.Tasks; using Godot;

  public partial class View {
    Node3D streetRoot; readonly List<Herd> still = new List<Herd>(); readonly Dictionary<string, Herd> herds = new Dictionary<string, Herd>(); Herd wheels, blobs, lights; int turnOf, litTurn; readonly Dictionary<Mover, float> lit = new Dictionary<Mover, float>(); readonly Dictionary<Mover, double> slow = new Dictionary<Mover, double>(); Vector3 sorted, sortedTo;
    static readonly string[] moving = { "car0", "car1", "car2", "van0", "truck0", "bus0", "coach0", "coach1", "coach2" };


    static int ShapeOf(string kind, int look) { return kind != "car" ? 0 : new[] { 0, 1, 0, 2, 1, 0, 2 }[look%7]; }
    static int PaintOf(string kind, int look) { return kind == "car" ? new[] { 0, 1, 2, 3, 0, 4, 5, 6, 1, 7, 2, 8, 9, 0, 3, 10 }[look/7%16] : kind == "van" ? new[] { 3, 3, 11, 12, 0, 5 }[look/7%6] : kind == "truck" ? new[] { 13, 5, 3 }[look/7%3] : 0; }

    partial void BuildStreet() {
      if (!town) { Task.Run(() => casts.Value); return; } /* over the meadow there is time to prepare the shapes for the town */ var c = (City)M; var shapes = casts.Value; streetRoot = new Node3D { Name = "Street" }; AddChild(streetRoot); var look = StreetLook(); Func<V3, double> sun = p => Sunny(p + V3.UZ) ? 1 : 0;
      Func<string, double, double, bool, double, Herd> herd = (k, near, end, moves, size) => { Cast far; shapes.TryGetValue(k + "-", out far); var h = new Herd(streetRoot, shapes[k], far, look, near, end) { Size = size }; if (!moves) still.Add(h); return h; };
      // vehicles: the parked ones once and for all, the moving ones every frame
      foreach (var k in new[] { "car0", "car1", "car2", "van0" }) { herds["parked " + k] = herd(k, 34, 420, false, 3); herds[k] = herd(k, 38, 460, true, 3); } foreach (var k in new[] { "truck0", "bus0", "coach0", "coach1", "coach2" }) herds[k] = herd(k, 70, 600, true, 10);
      var stand = herd("wheel", 36, 36, false, 1); wheels = herd("wheel", 60, 60, true, 1); var flat = Shape(s => { int k = s.G.Count; s.Poly(V3.UZ, new V3(-1, -1, 0), new V3(1, -1, 0), new V3(1, 1, 0), new V3(-1, 1, 0)); for (int i = 0; i < 4; i++) { s.G.V[(k + i)*Geo.Stride + 11] = i == 1 || i == 2 ? 1 : 0; s.G.V[(k + i)*Geo.Stride + 12] = i > 1 ? 1 : 0; } }); var dark = Shaded("streetshade"); var rest = new Herd(streetRoot, flat, null, dark, 120, 120, false) { Size = 6 }; still.Add(rest); blobs = new Herd(streetRoot, flat, null, dark, 160, 160, false) { Size = 8 };
      foreach (var p in c.Parked) { double s = sun(p.At.P); herds["parked " + p.Kind + ShapeOf(p.Kind, p.Look)].Add(p.At, 1, PaintOf(p.Kind, p.Look), 0, s, p.Look*0.618%1); Wheels(stand, p.Kind, p.Look, p.At, p.Look%3 == 0 ? 0.25 : 0, p.Look*0.7, s); Blob(rest, p.Kind, p.At); }
      // furniture: what, in full up to so many metres, at all up to so many
      foreach (var g in new[] { ("light", 60.0, 260.0), ("sign0", 60, 200), ("sign1", 60, 200), ("sign2", 60, 200), ("sign3", 60, 200), ("stop", 60, 200), ("shelter", 60, 420), ("bench", 45, 200), ("bin", 45, 160), ("bollard", 40, 140), ("post", 45, 160), ("cabinet", 45, 180), ("bike", 40, 150), ("planter", 45, 180), ("cafe0", 60, 260), ("cafe1", 60, 260), ("cafe2", 60, 260), ("kiosk", 90, 420), ("unit", 90, 460), ("aerial", 90, 300), ("statue", 120, 500), ("lamp", 60, 420) }) herds[g.Item1] = herd(g.Item1, g.Item2, g.Item3, false, 3);
      foreach (var f in c.Fittings) { double s = sun(f.At.P), w = f.Look*0.618%1; if (f.Kind == "stall") Single(shapes["stall" + f.Look%4], f.At, 0, 220, shapes["stall" + f.Look%4 + "-"], 30); else if (f.Kind == "washing") Single(Shape(q => Washing(q, f.Look)), f.At, Sunny(f.At.P) ? 1 : 0, 150); else { string k = f.Kind == "cafe" ? "cafe" + f.Look%3 : f.Kind == "sign" ? "sign" + f.Look%4 : f.Kind; herds[k].Add(f.At, f.Kind == "unit" ? new V3(f.Size, f.Size, f.Size) : f.Kind == "aerial" ? new V3(1, 1, f.Size) : new V3(1, 1, 1), f.Kind == "bike" ? new[] { 4, 2, 7, 10, 5, 3 }[f.Look%6] : 0, f.Kind == "light" ? f.Look : 0, s, w); } }
      foreach (var l in c.Lamps) herds["lamp"].Add(l, 1, 0, 0, sun(l.P), 0); lights = herds["light"]; still.Remove(lights); var which = new int[lights.N]; for (int i = 0; i < which.Length; i++) which[i] = (int)lights.Rows[i*16 + 13]; lights.State = h => { for (int i = 0; i < which.Length; i++) h.Rows[i*16 + 13] = c.Signal(which[i]); };
      foreach (var b in c.Boards) Single(Shape(q => Advert(q, b)), b.At, 1); Single(Shape(Helipad), new Pose(138, -18, 80), 1); Single(Shape(Fountain), new Pose(-24, 18, 0), sun(new V3(-24, 18, 0))); Single(Shape(ColumnDress), new Pose(-25, -16, 0), sun(new V3(-25, -16, 4))); Single(Shape(PavilionRoof), new Pose(-10, 80, 3.2), 1);
    }
    void Single(Cast c, Pose at, double sun, double end = 380, Cast far = null, double near = 0) { var h = new Herd(streetRoot, c, far, streetLook, far == null ? end : near, end) { Size = 12 }; h.Add(at, 1, 0, 0, sun, 0.37); still.Add(h); }

    static readonly Dictionary<string, (double X, double Y, double R)[]> axles = new Dictionary<string, (double, double, double)[]> { ["car0"] = new[] { (1.33, 0.787, 0.31), (-1.27, 0.787, 0.31) }, ["car1"] = new[] { (1.24, 0.775, 0.30), (-1.10, 0.775, 0.30) }, ["car2"] = new[] { (1.26, 0.785, 0.33), (-1.08, 0.785, 0.33) }, ["van0"] = new[] { (1.78, 0.885, 0.34), (-1.62, 0.885, 0.34) }, ["truck0"] = new[] { (3.05, 1.02, 0.43), (-1.95, 1.02, 0.43), (-3.0, 1.02, 0.43) }, ["bus0"] = new[] { (3.35, 1.115, 0.47), (-2.75, 1.115, 0.47) } };
    static void Wheels(Herd h, string kind, int look, Pose at, double steer, double roll, double sun) { if (!axles.TryGetValue(kind + ShapeOf(kind, look), out var a)) return; for (int i = 0; i < a.Length; i++) for (int k = -1; k <= 1; k += 2) { var q = Quat.Axis(V3.UY, roll/a[i].R); if (i == 0 && steer != 0) q = Quat.Axis(V3.UZ, steer)*q; h.Add(at*new Pose(new V3(a[i].X, k*a[i].Y, a[i].R), q), a[i].R/0.31, 0, 0, sun, 0); } }
    static void Blob(Herd h, string kind, Pose at) { double l = kind == "car" ? 2.1 : kind == "van" ? 2.7 : kind == "truck" ? 4.1 : 5.9, w = kind == "car" ? 0.88 : kind == "van" ? 0.98 : 1.22; h.Add(at*new Pose(0, 0, 0.03), new V3(l*1.12, w*1.35, 1), 0, 0, 0, 0); }

    partial void ShowStreet(ViewState s, double dt) {
      if (streetRoot == null) return; var eye = shot.At.Origin; var ahead = -shot.At.Basis.Z; double zoom = Math.Clamp(Math.Tan(60*Math.PI/180)/Math.Max(0.05, Math.Tan(shot.Fov*Math.PI/360)), 1, 5);
      foreach (var k in moving) herds[k].Clear(); wheels.Clear(); blobs.Clear(); int n = 0; litTurn++; if (lit.Count > 200) { lit.Clear(); slow.Clear(); }
      foreach (var m in M.Movers) { string k = m.Kind == "coach" ? moving[6 + Math.Clamp(m.Look, 0, 2)] : m.Kind == "car" ? moving[ShapeOf(m.Kind, m.Look)] : m.Kind == "van" ? "van0" : m.Kind == "truck" ? "truck0" : m.Kind == "bus" ? "bus0" : null; if (k == null) continue;
        float l; if (!lit.TryGetValue(m, out l)) lit[m] = l = Sunny(m.At.P + V3.UZ) ? 1 : 0; else if ((n++ + litTurn)%4 == 0) lit[m] = l = l*0.7f + (Sunny(m.At.P + V3.UZ) ? 0.3f : 0);
        double v = m.V.Dot(m.At.X), old; slow.TryGetValue(m, out old); double brake = v < 0.05 || dt > 0 && v < old - 0.8*dt ? 1 : 0; slow[m] = v; herds[k].Add(m.At, 1, PaintOf(m.Kind, m.Look), brake, l, m.Look*0.618%1); if (m.Kind == "coach") continue; Wheels(wheels, m.Kind, m.Look, m.At, m.Steer, m.Roll, l); Blob(blobs, m.Kind, m.At); }
      foreach (var k in moving) herds[k].Sort(eye, ahead, zoom); wheels.Sort(eye, ahead, zoom); blobs.Sort(eye, ahead, zoom); if (litTurn%4 == 0 || turnOf == 0) lights.Sort(eye, ahead, zoom);
      bool jump = turnOf == 0 || (eye - sorted).LengthSquared() > 36 || ahead.Dot(sortedTo) < 0.75f; int todo = jump ? still.Count : 2; if (jump) { sorted = eye; sortedTo = ahead; } for (int i = 0; i < todo; i++) still[turnOf++%still.Count].Sort(eye, ahead, zoom); // the standing ones by turns, all at once after a jump
    }
  }
}
