// The drone the player flies, in the model and the colours he has chosen (sim/Models.cs). All models share the dimensions of Spec: motors on (+-Arm, +-Arm), propellers at PropZ, standing 20 mm below the centre. Drone axes: x forward, y left, z up.
// This file: what all models have in common, and the first of them. The other five are in ViewDroneModels.cs.
namespace Wash {
  using System; using System.Collections.Generic; using System.Threading.Tasks; using Godot;

  public partial class View {
    static readonly V3 EyeAt = new V3(0.0565, 0, 0.0165); // the camera tilts about this point
    static readonly V3 Black = new V3(0.11, 0.11, 0.12), Alu = new V3(0.72, 0.73, 0.76), Brass = new V3(0.80, 0.60, 0.24);
    internal static bool Painted { get { return globals && noiseTex != null; } } // the materials can be used (ModelView asks)

    // materials: a few that only drones have (drone.gdshader), the rest is that of everything else. All of them are made at the start, so that none is translated in flight
    static readonly Dictionary<Mat, ShaderMaterial> own = new Dictionary<Mat, ShaderMaterial>();
    internal static Material DroneSkin(Mat m) { int kind = m == Mat.Wood ? 0 : m == Mat.Straw ? 1 : m == Mat.Tin ? 2 : m == Mat.Roll ? 3 : -1; if (kind < 0) return Skin(m); ShaderMaterial s; if (!own.TryGetValue(m, out s)) { s = Variant("drone", "KIND " + kind); s.SetShaderParameter("noise", noiseTex); own[m] = s; } return s; }

    // One model in one coat, ready to be drawn. Made once on another thread and kept, because both places and the menu use the same ones.
    internal class Kit {
      static readonly Dictionary<int, Kit> kept = new Dictionary<int, Kit>(); static int calls; const int Most = 8;
      static readonly List<Geo.Part>[] bladeParts = new List<Geo.Part>[2], discParts = new List<Geo.Part>[2]; static readonly ArrayMesh[] blade = new ArrayMesh[2], disc = new ArrayMesh[2]; // blades: turning left, right; discs: with three layers, with one
      static readonly Task turning = Task.Run(() => { Blades(0, 1); Blades(1, -1); for (int k = 0; k < 2; k++) { var s = new Shapes3(); foreach (double z in k == 0 ? new[] { -0.0016, 0, 0.0016 } : new[] { 0.0 }) s.Lathe(48, false, Spec.PropR, z, 0.03, z, 0.006, z); discParts[k] = s.G.Parts(); } });
      public readonly int Model, Paint; public ShaderMaterial Blade, Disc; readonly Task job; readonly List<Geo.Part>[] parts = new List<Geo.Part>[4]; readonly ArrayMesh[] mesh = new ArrayMesh[4]; int up, used;
      public ArrayMesh Frame { get { return mesh[0]; } } public ArrayMesh Nose { get { return mesh[1]; } } public ArrayMesh Eye { get { return mesh[2]; } } public ArrayMesh Bell { get { return mesh[3]; } } // Nose: what would hang into the picture of the FPV camera, not drawn there
      public static ArrayMesh BladeMesh(int k) { turning.Wait(); return blade[k] ??= Geo.Upload(bladeParts[k], m => null); } public static ArrayMesh DiscMesh(int k) { turning.Wait(); return disc[k] ??= Geo.Upload(discParts[k], m => null); }
      Kit(int model, int paint) { Model = model; Paint = paint; Coat c = Models.CoatOf(model, paint); job = Task.WhenAll(Work(0, s => FrameOf(s, model, c)), Work(1, s => NoseOf(s, model, c)), Work(2, s => EyeOf(s, model, c)), Work(3, s => BellOf(s, model, c))); }
      Task Work(int k, Action<Shapes3> draw) { return Task.Run(() => { var s = new Shapes3(); draw(s); parts[k] = s.G.Parts(); }); }
      public static Kit Get(int model, int paint) { // for the main thread only
        model = Math.Clamp(model, 0, Models.All.Count - 1); paint = Math.Clamp(paint, 0, Models.All[model].Coats.Length - 1); Kit k; if (!kept.TryGetValue(model*16 + paint, out k)) { if (kept.Count >= Most) { Kit old = null; foreach (var o in kept.Values) if (old == null || o.used < old.used) old = o; kept.Remove(old.Model*16 + old.Paint); } kept[model*16 + paint] = k = new Kit(model, paint); } k.used = ++calls; return k; }
      // ask every frame until it says yes: each time it hands one piece to the graphics card, so that no frame takes long
      public bool Ready { get { if (up < 4) { if (!job.IsCompleted) return false; job.Wait(); mesh[up] = Geo.Upload(parts[up], DroneSkin); parts[up] = null; if (++up == 4) { V3 p = Models.CoatOf(Model, Paint).Prop; var ink = new Color((float)p.X, (float)p.Y, (float)p.Z); Blade = Shaded("prop"); Disc = Variant("prop", "BLUR"); Blade.SetShaderParameter("ink", ink); Disc.SetShaderParameter("ink", ink); } } return up == 4; } }
      public void Finish() { job.Wait(); while (!Ready) { } }
      static void Blades(int slot, int spin) {
        var s = new Shapes3(); const double R = Spec.PropR, r0 = 0.0050, rise = 0.1092; for (int b = 0; b < 3; b++) { s.Next(); s.In(new Pose(V3.Zero, Quat.Axis(V3.UZ, b*2*Math.PI/3)), () => { foreach (int side in new[] { 1, -1 }) { V3 o = V3.UZ*side; s.Sheet((u, v) => { double r = r0 + (R - r0)*u, tip = Math.Sqrt(Math.Max(0, 1 - Math.Pow(Math.Max(0, (u - 0.86)/0.14), 2.6))), c = (0.0085 + 0.0063*Drone.Smooth(0, 0.5, u))*(1 - 0.36*Drone.Smooth(0.5, 1, u))*Math.Max(0.04, tip), be = Math.Min(0.72, Math.Atan(rise/(2*Math.PI*r))), q = (v - 0.45)*c, t = 0.00095*(1 - 0.55*u)*Math.Sqrt(Math.Max(0, v*(1 - v)))*2 + 0.00004, camber = 0.0011*Math.Sin(Math.PI*v), y = q*Math.Cos(be) + 0.0030*Math.Sin(Math.PI*u*0.9) - 0.0016*u; return new V3(r, spin*y, q*Math.Sin(be) + camber + side*t/2); }, 14, 6, p => o); } }); }
        s.Lathe(24, false, 0.0026, -0.0033, 0.0060, -0.0033, 0.0066, -0.0027, 0.0066, 0.0027, 0.0060, 0.0033, 0.0026, 0.0033); bladeParts[slot] = s.G.Parts();
      }
    }

    // a drone in the scene: what it wears can be changed, propellers turn, break and blur
    internal class Craft {
      public readonly Node3D Node = new Node3D(); readonly MeshInstance3D frame = new MeshInstance3D(), nose = new MeshInstance3D(), eye = new MeshInstance3D { Position = G(EyeAt) }; readonly Node3D[] rotor = new Node3D[4]; readonly MeshInstance3D[] bell = new MeshInstance3D[4], blades = new MeshInstance3D[4], discs = new MeshInstance3D[4]; readonly double[] turned = { 0.3, 1.1, 2.0, 0.7 }; Kit kit; int layers = -1;
      public Craft() {
        Node.AddChild(frame); Node.AddChild(nose); Node.AddChild(eye); for (int i = 0; i < 4; i++) { V3 h = Spec.Hub[i]; Node.AddChild(rotor[i] = new Node3D { Position = G(new V3(h.X, h.Y, 0)) }); rotor[i].AddChild(bell[i] = new MeshInstance3D()); rotor[i].AddChild(blades[i] = new MeshInstance3D { Mesh = Kit.BladeMesh(Spec.Spin[i] > 0 ? 0 : 1), Position = new Vector3(0, (float)Spec.PropZ, 0) }); Node.AddChild(discs[i] = new MeshInstance3D { Position = G(h), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off }); }
      }
      // puts another model on as soon as it is ready; only the very first time there is nothing else to show and it waits
      public bool Wear(int model, int paint, bool wait) { if (kit != null && kit.Model == model && kit.Paint == paint) return true; var k = Kit.Get(model, paint); if (wait) k.Finish(); if (k == kit) return true; if (!k.Ready) return false; kit = k; frame.Mesh = k.Frame; nose.Mesh = k.Nose; eye.Mesh = k.Eye; for (int i = 0; i < 4; i++) { bell[i].Mesh = k.Bell; blades[i].MaterialOverride = k.Blade; discs[i].MaterialOverride = k.Disc; } return true; }
      public bool Dressed { get { return kit != null; } }
      public void Show(bool lens, double camUp, double[] rpm, double[] prop, double dt) {
        eye.Visible = nose.Visible = !lens; eye.Rotation = new Vector3(0, 0, (float)(camUp*Math.PI/180)); int want = lens ? 1 : 0; bool cut = want != layers; layers = want;
        for (int i = 0; i < 4; i++) { double w = Math.Abs(rpm[i]), k = Drone.Smooth(60, 260, w); turned[i] = Math.IEEERemainder(turned[i] + Spec.Spin[i]*w*dt, 2*Math.PI); float whole = (float)prop[i]; rotor[i].Rotation = new Vector3(0, (float)turned[i], 0); blades[i].Visible = k < 0.999; blades[i].SetInstanceShaderParameter("whole", whole); blades[i].SetInstanceShaderParameter("speed", (float)k); discs[i].Visible = k > 0.001 && whole > 0.01; if (cut) discs[i].Mesh = Kit.DiscMesh(want); /* seen from close by one layer does */ discs[i].SetInstanceShaderParameter("whole", whole); discs[i].SetInstanceShaderParameter("speed", (float)(k*(lens ? 1.2 : 1))); discs[i].SetInstanceShaderParameter("turn", (float)-turned[i]); }
      }
    }
    Craft craft;
    void MakeDrone() { MakeMates(); }
    void BuildDrone() { foreach (Mat m in new[] { Mat.Wood, Mat.Straw, Mat.Tin, Mat.Roll }) DroneSkin(m); craft = new Craft(); AddChild(craft.Node); }
    void ShowDrone(ViewState s, double dt) {
      craft.Wear(Math.Clamp(s.Model, 0, Models.All.Count - 1), Math.Max(0, s.Paint), !craft.Dressed); bool gone = s.Free || s.Bare; if (craft.Node.Visible == gone) craft.Node.Visible = !gone; if (gone) return;
      bool lens = s.Camera == Cam.Fpv; craft.Node.Transform = G(lens ? s.Eye : s.Drone); craft.Show(lens, s.CamUp, s.Rpm, s.Prop, dt); // from its own camera one sees the frame where it was when the picture was taken
    }

    // ---------- the models ----------
    static void FrameOf(Shapes3 s, int model, Coat c) { switch (model) { case Models.Splinter: Splinter(s, c); break; case Models.Fretwork: Fretwork(s, c); break; case Models.Matinee: Matinee(s, c); break; case Models.Milepost: Milepost(s, c); break; case Models.Humbug: Humbug(s, c); break; default: Bare(s, c); break; } }
    static void NoseOf(Shapes3 s, int model, Coat c) { switch (model) { case Models.Splinter: SplinterNose(s, c); break; case Models.Matinee: MatineeNose(s, c); break; case Models.Milepost: MilepostNose(s, c); break; case Models.Humbug: HumbugNose(s, c); break; } }
    // for the opponents: the motors are standing, everything in one piece
    static void Whole(Shapes3 s, int model, Coat c) { FrameOf(s, model, c); NoseOf(s, model, c); s.In(new Pose(EyeAt, Quat.Axis(V3.UY, -25*Math.PI/180)), () => EyeOf(s, model, c)); foreach (V3 h in Spec.Hub) s.In(new Pose(h.X, h.Y, 0), () => BellOf(s, model, c)); }
    static void EachArm(Action<V3, V3, V3> draw) { foreach (V3 h in Spec.Hub) { V3 d = new V3(h.X, h.Y, 0).Unit; draw(h, d, V3.UZ.Cross(d)); } } // motor, direction of the arm, across it
    const double ArmL = 0.11313708499; // from the middle to a motor

    static void Bare(Shapes3 s, Coat c) {
      EachArm((h, d, w) => { Strut(s, d, w, ArmL); Pad(s, h); s.In(new Pose(new V3(h.X, h.Y, 0), Quat.LookZ(V3.UZ, d)), () => { Stator(s); Foot(s, c.Main*0.95); }); Leads(s, d, w, ArmL, new V3(0.07, 0.07, 0.08)); Band(s, d, c); });
      Plates(s); Posts(s, c.Main); EyePlates(s); Stack(s); Radio(s); Capacitor(s); Aerial(s, c.Main); Whisker(s); TailLight(s, c);
      const double z0 = 0.0305, hz = 0.0210; s.Ink(0.09, 0.09, 0.10, Mat.Rubber); s.Box(new V3(-0.006, 0, 0.0295), new V3(0.033, 0.0145, 0.0010), 0.0003); Battery(s, new V3(-0.006, 0, z0 + hz), new V3(0.0380, 0.0180, hz), c.Main); Strap(s, -0.006, 0.0180, 0.0258, z0 + 2*hz, 0.0095, c.Strap, c.Main); Plug(s, new V3(-0.0590, 0.0040, 0.0385), -0.0440);
    }

    // ---------- parts ----------
    static void Strut(Shapes3 s, V3 d, V3 w, double l) { // straight carbon arm
      Func<double, double, double[]> at = (a, b) => new[] { (d*a + w*b).X, (d*a + w*b).Y }; s.Ink(Black, Mat.Carbon); var bar = new List<double>(); foreach (var q in new[] { (0.014, -0.0062), (0.060, -0.0058), (l, -0.0066), (l, 0.0066), (0.060, 0.0058), (0.014, 0.0062) }) bar.AddRange(at(q.Item1, q.Item2)); s.Prism(-0.0065, -0.0015, 0.0005, bar.ToArray());
    }
    static void Pad(Shapes3 s, V3 h) { // round end of an arm under the motor
      var pad = new double[48]; for (int k = 0; k < 24; k++) { double a = k*Math.PI/12; pad[2*k] = h.X + 0.0152*Math.Cos(a); pad[2*k + 1] = h.Y + 0.0152*Math.Sin(a); } s.Prism(-0.0065, -0.00151, 0.0005, pad);
    }
    static void Stator(Shapes3 s) { // what stands still of a motor, with the screws that hold it; origin as in Bell
      s.Ink(0.17, 0.17, 0.19, Mat.Metal); s.Lathe(28, false, 0, -0.0015, 0.0136, -0.0015, 0.0138, -0.0008, 0.0138, 0.0004, 0.0125, 0.0010, 0.0050, 0.0012, 0.0050, 0.0030); s.Ink(0.62, 0.30, 0.12, Mat.Metal); for (int k = 0; k < 12; k++) { double a = k*Math.PI/6; s.Box(new Pose(Shapes3.Cyl(0.0088, a, 0.0070), Quat.Axis(V3.UZ, a)), new V3(0.0024, 0.0017, 0.0038), 0.0011); } s.Ink(0.28, 0.28, 0.30, Mat.Metal); s.Drum(0.0054, 0.0012, 0.0125, 0.0004, 18); for (int k = 0; k < 12; k++) { double a = k*Math.PI/6; s.Box(new Pose(Shapes3.Cyl(0.0118, a, 0.0070), Quat.Axis(V3.UZ, a)), new V3(0.0006, 0.0026, 0.0036), 0.0002); }
      s.Ink(0.20, 0.20, 0.21, Mat.Metal); for (int k = 0; k < 4; k++) s.Bolt(Shapes3.Cyl(0.0080, k*Math.PI/2 + 0.785, -0.0065), -V3.UZ, 0.0024);
    }
    static void Foot(Shapes3 s, V3 ink, Mat of = Mat.Rubber) { // soft foot below the motor
      s.Ink(ink, of); s.Lathe(20, false, 0, -0.0200, 0.0045, -0.0200, 0.0062, -0.0185, 0.0085, -0.0100, 0.0088, -0.0085, 0.0088, -0.0066, 0, -0.0066);
    }
    static void Leads(Shapes3 s, V3 d, V3 w, double l, V3 ink) { // three wires from a motor to the speed controller
      s.Ink(ink, Mat.Rubber); for (int k = -1; k <= 1; k++) s.Pipe(0.00095, 0.004, 7, d*(l - 0.0125) + w*(k*0.0021) - V3.UZ*0.0002, d*0.075 + w*(k*0.0021) - V3.UZ*0.0004, d*0.036 + w*(k*0.0021) - V3.UZ*0.0003, d*0.0275 + w*(k*0.0030) + V3.UZ*0.0040, d*0.0215 + w*(k*0.0034) + V3.UZ*0.0052);
    }
    static void Band(Shapes3 s, V3 d, Coat c) { Band(s, new Pose(d*0.052, Quat.LookZ(V3.UZ, d)), d.X > 0, c); }
    static void Band(Shapes3 s, Pose at, bool front, Coat c) { // tape around the arm and lights on it
      s.In(at, () => { s.Ink(0.06, 0.06, 0.065, Mat.Rubber); s.Box(new V3(0, 0, -0.0033), new V3(0.0070, 0.0069, 0.0042), 0.0008); s.Ink(0.93, 0.93, 0.95); s.Box(new V3(0.021, 0, 0.0009), new V3(0.0085, 0.0035, 0.0004), 0.0001); for (int k = -1; k <= 1; k++) { s.Ink(front ? c.Front : c.Rear, Mat.Glow); s.Box(new V3(0.021 + k*0.0055, 0, 0.0018), new V3(0.0013, 0.0013, 0.0005), 0.0002); } });
    }
    static void Plates(Shapes3 s) { // carbon plates below and above
      s.Ink(Black, Mat.Carbon); s.Prism(-0.0015, 0.0005, 0.0003, -0.066, -0.0115, -0.054, -0.0195, 0.040, -0.0195, 0.067, -0.0125, 0.067, 0.0125, 0.040, 0.0195, -0.054, 0.0195, -0.066, 0.0115); s.Prism(-0.0085, -0.0065, 0.0003, -0.030, -0.0170, -0.018, -0.0230, 0.018, -0.0230, 0.030, -0.0170, 0.030, 0.0170, 0.018, 0.0230, -0.018, 0.0230, -0.030, 0.0170);
      s.Prism(0.0265, 0.0285, 0.0003, -0.066, -0.0120, -0.054, -0.0190, 0.036, -0.0190, 0.067, -0.0128, 0.067, 0.0128, 0.036, 0.0190, -0.054, 0.0190, -0.066, 0.0120);
    }
    static void Posts(Shapes3 s, V3 ink) { // aluminium posts between the plates
      foreach (int k in new[] { -1, 1 }) { foreach (double x in new[] { -0.058, -0.030, 0.034 }) { double y = k*(x < -0.05 ? 0.0118 : 0.0160); s.Ink(ink, Mat.Metal); s.In(new Pose(x, y, 0), () => { s.Lathe(14, false, 0.0025, 0.0005, 0.0025, 0.0110, 0.0020, 0.0115, 0.0020, 0.0155, 0.0025, 0.0160, 0.0025, 0.0265); s.Ink(0.16, 0.16, 0.17, Mat.Metal); s.Lathe(12, false, 0.0027, 0.0285, 0.0026, 0.0298, 0.0012, 0.0302, 0.0010, 0.0294, 0, 0.0294); s.Lathe(12, false, 0, -0.0100, 0.0026, -0.0098, 0.0027, x > -0.05 && x < 0.03 ? -0.0085 : -0.0015); }); } }
    }
    static void EyePlates(Shapes3 s) { // two small plates that hold the camera
      foreach (int k in new[] { -1, 1 }) { s.Ink(Black, Mat.Carbon); s.In(new Pose(new V3(0.0575, k*0.0112, 0.0135), Quat.LookZ(V3.UY, V3.UX)), () => s.Prism(-0.0009, 0.0009, 0.0003, -0.0100, 0.0130, -0.0060, 0.0060, -0.0060, -0.0060, -0.0100, -0.0130, 0.0095, -0.0130, 0.0095, -0.0080, 0.0060, 0.0, 0.0095, 0.0130)); s.Ink(0.75, 0.76, 0.78, Mat.Metal); s.Bolt(new V3(EyeAt.X, k*0.0122, EyeAt.Z), V3.UY*k, 0.0021); }
    }
    static void Stack(Shapes3 s) { // speed controller below, flight controller above
      s.In(new Pose(0.001, 0, 0), () => { foreach (double z in new[] { 0.0050, 0.0122 }) { s.Ink(0.05, 0.055, 0.075); s.Box(new V3(0, 0, z), new V3(0.0172, 0.0172, 0.0008), 0.0003); s.Ink(0.80, 0.62, 0.25, Mat.Metal); for (int i = 0; i < 6; i++) foreach (int k in new[] { -1, 1 }) s.Box(new V3(-0.0125 + i*0.005, k*0.0158, z + 0.0009), new V3(0.0014, 0.0011, 0.0002), 0.0001); } s.Ink(0.07, 0.07, 0.075); for (int i = 0; i < 4; i++) for (int k = 0; k < 3; k++) s.Box(new V3((i % 2*2 - 1)*0.0100, (i/2*2 - 1)*(0.0030 + 0.0037*k), 0.0064), new V3(0.0027, 0.0015, 0.0006), 0.0002); s.Box(new V3(0.001, 0, 0.0138), new V3(0.0036, 0.0036, 0.0007), 0.0002); s.Box(new V3(-0.009, 0.006, 0.0136), new V3(0.0016, 0.0016, 0.0005), 0.0002); s.Ink(0.78, 0.78, 0.80, Mat.Metal); s.Box(new V3(0.0, -0.0150, 0.0144), new V3(0.0045, 0.0035, 0.0015), 0.0006); s.Ink(0.92, 0.92, 0.88); s.Box(new V3(0.0145, 0.004, 0.0146), new V3(0.0028, 0.0050, 0.0018), 0.0004); s.Ink(0.15, 0.55, 1.0, Mat.Glow); s.Box(new V3(-0.013, -0.009, 0.0133), new V3(0.0007, 0.0004, 0.0003), 0.0001);
      foreach (int i in new[] { -1, 1 }) foreach (int k in new[] { -1, 1 }) s.In(new Pose(i*0.0132, k*0.0132, 0), () => { s.Ink(0.20, 0.20, 0.21, Mat.Metal); s.Rod(V3.UZ*0.0004, V3.UZ*0.0165, 0.0013, 8); s.Ink(0.85, 0.30, 0.10, Mat.Rubber); s.Drum(0.0024, 0.0006, 0.0040, 0.0004, 10); s.Drum(0.0024, 0.0060, 0.0112, 0.0004, 10); s.Ink(0.90, 0.90, 0.88); s.In(new Pose(0, 0, 0.0133), () => s.Lathe(6, true, 0.0028, 0, 0.0028, 0.0022, 0, 0.0022)); }); });
    }
    static void Radio(Shapes3 s) { // video transmitter with its heat sink
      s.In(new Pose(-0.040, 0, 0), () => { s.Ink(0.05, 0.06, 0.05); s.Box(new V3(0, 0, 0.0050), new V3(0.0140, 0.0130, 0.0008), 0.0003); s.Ink(0.45, 0.46, 0.48, Mat.Metal); s.Box(new V3(0, 0, 0.0070), new V3(0.0125, 0.0115, 0.0012), 0.0004); for (int i = -4; i <= 4; i++) s.Box(new V3(i*0.0028, 0, 0.0096), new V3(0.0005, 0.0112, 0.0018), 0.0002); });
    }
    static void Capacitor(Shapes3 s) {
      s.Ink(0.13, 0.14, 0.17, Mat.Rubber); s.In(new Pose(new V3(-0.0475, -0.0085, 0.0180), Quat.LookZ(V3.UX, V3.UY)), () => { s.Drum(0.0048, 0, 0.0200, 0.0005, 18); s.Ink(0.72, 0.73, 0.75, Mat.Metal); s.Drum(0.0044, 0.01995, 0.0202, 0.0001, 18); }); // capacitor
    }
    static void Aerial(Shapes3 s, V3 ink) { // video antenna at the back in a holder of soft plastic
      s.Ink(ink*0.95, Mat.Rubber); s.Box(new V3(-0.0675, -0.0050, 0.0130), new V3(0.0040, 0.0060, 0.0080), 0.0018);
      V3 a0 = new V3(-0.070, -0.0050, 0.0150), a1 = new V3(-0.082, -0.0050, 0.0190), a2 = new V3(-0.101, -0.0050, 0.0730), ad = (a2 - a1).Unit; s.Ink(0.75, 0.62, 0.28, Mat.Metal); s.Rod(a0 + V3.UX*0.004, a0 - V3.UX*0.004, 0.0026, 12); s.Ink(0.07, 0.07, 0.08, Mat.Rubber); s.Pipe(0.0016, 0.007, 9, a0, a1, a2); s.In(new Pose(a2, Quat.LookZ(ad, V3.UY)), () => { s.Lathe(22, false, 0, -0.002, 0.0030, -0.002, 0.0070, 0.0008, 0.0076, 0.0025, 0.0076, 0.0105, 0.0066, 0.0130, 0.0030, 0.0142, 0, 0.0143); s.Ink(ink, Mat.Rubber); s.Lathe(22, false, 0.00775, 0.0045, 0.00775, 0.0068); });
    }
    static void Whisker(Shapes3 s) { // radio antenna
      s.Ink(0.85, 0.85, 0.86, Mat.Rubber); s.Pipe(0.0007, 0.004, 6, new V3(-0.045, 0.012, 0.0235), new V3(-0.066, 0.0125, 0.0240), new V3(-0.0745, 0.0125, 0.0480)); s.Ink(0.06, 0.06, 0.07, Mat.Rubber); s.Box(new Pose(new V3(-0.0750, 0.0125, 0.0490), Quat.Axis(V3.UY, -0.34)), new V3(0.0012, 0.0200, 0.0018), 0.0006);
    }
    static void TailLight(Shapes3 s, Coat c) {
      s.Ink(0.90, 0.90, 0.92); s.Box(new V3(-0.0672, 0.0065, 0.0045), new V3(0.0006, 0.0050, 0.0032), 0.0002); for (int i = -1; i <= 1; i++) { s.Ink(c.Rear, Mat.Glow); s.Box(new V3(-0.0681, 0.0065 + i*0.0032, 0.0045), new V3(0.0005, 0.0011, 0.0011), 0.0002); }
    }
    static void Battery(Shapes3 s, V3 c, V3 h, V3 band, string big = "6S", string amount = "1300", string rate = "100C", V3? wrap = null, V3? letters = null) {
      double hx = h.X, hy = h.Y; s.Grain = 0; s.Ink(wrap ?? new V3(0.10, 0.105, 0.115), Mat.Rubber); s.Box(c, h, 0.0038); s.Ink(band, Mat.Rubber); s.Box(c + new V3(0.0, 0, -0.0135*h.Z/0.021), new V3(hx - 0.004, hy + 0.0002, 0.0030), 0.0002);
      foreach (int k in new[] { -1, 1 }) { V3 y = V3.UY*k; double f = h.Z/0.021; s.In(Turned(c + y*(hy + 0.00025), V3.UX*-k, V3.UZ), () => { s.Ink(letters ?? new V3(0.92, 0.92, 0.90), Mat.Rubber); s.Text(big, 0.0115*f, new Pose(-0.0235*hx/0.038, 0.0045*f, 0), Letters.Stencil); s.Text(amount, 0.0070*f, new Pose(0.0235*hx/0.038, 0.0065*f, 0), Letters.Road); s.Text(rate, 0.0042*f, new Pose(0.0235*hx/0.038, -0.0015*f, 0), Letters.Road); }); }
    }
    // loop around a battery and the plate it stands on, buckle on top; half: half its width
    static void Strap(Shapes3 s, double x, double hy, double low, double top, double half, V3 ink, V3 mark, Mat cloth = Mat.Cloth, V3? buckle = null) {
      s.Ink(ink, cloth); s.Grain = 1; s.In(new Pose(new V3(x, 0, (low + top)/2), Quat.LookZ(V3.UX, V3.UY)), () => { double H = (top - low)/2 + 0.0008; var o = Rounded(hy + 0.0011, H, 0.0045); int n = o.Length/2; for (int i = 0; i < n; i++) { int j = (i + 1)%n; V3 a = new V3(o[2*i], o[2*i + 1], 0), b = new V3(o[2*j], o[2*j + 1], 0), e = (b - a).Unit, m = new V3(e.Y, -e.X, 0); double w = half; s.Quad(a - V3.UZ*w, b - V3.UZ*w, b + V3.UZ*w, a + V3.UZ*w, m, m, m, m); foreach (int k in new[] { -1, 1 }) s.Poly(V3.UZ*k, a + V3.UZ*(k*w), b + V3.UZ*(k*w), b - m*0.0012 + V3.UZ*(k*w), a - m*0.0012 + V3.UZ*(k*w)); } }); s.Grain = 0;
      double up = top + 0.0012; s.Ink(ink, cloth); s.Box(new V3(x, -0.0030, up + 0.0006), new V3(half, 0.0120, 0.0007), 0.0004); s.Ink(mark, Mat.Rubber); s.Box(new V3(x, -0.0090, up + 0.0014), new V3(half - 0.0025, 0.0022, 0.0003), 0.0002); s.Ink(buckle ?? new V3(0.55, 0.56, 0.58), Mat.Metal); s.Box(new V3(x, 0.0112, up + 0.0009), new V3(half + 0.0020, 0.0016, 0.0013), 0.0005);
    }
    // yellow plug, its wires to the battery whose end is at x = be and down to the speed controller, and the small plug for charging
    static void Plug(Shapes3 s, V3 x, double be) {
      s.Ink(0.86, 0.68, 0.10); s.Box(x, new V3(0.0078, 0.0080, 0.0042), 0.0012); s.Box(x + new V3(-0.0085, 0, 0), new V3(0.0020, 0.0074, 0.0037), 0.0008);
      foreach (int k in new[] { -1, 1 }) { s.Ink(k < 0 ? new V3(0.70, 0.05, 0.04) : new V3(0.05, 0.05, 0.06), Mat.Rubber); s.Pipe(0.0017, 0.006, 9, new V3(be + 0.002, 0.004 + k*0.0036, 0.0600), new V3(be - 0.009, 0.004 + k*0.0040, 0.0600), new V3(be - 0.010, 0.004 + k*0.0036, 0.0480), new V3(-0.0505, 0.004 + k*0.0036, 0.0385)); s.Pipe(0.0017, 0.006, 9, new V3(-0.0680, 0.004 + k*0.0036, 0.0385), new V3(-0.0755, 0.004 + k*0.0036, 0.0370), new V3(-0.0740, 0.003 + k*0.0036, 0.0190), new V3(-0.0540, k*0.0038, 0.0140), new V3(-0.0180, k*0.0038, 0.0085)); }
      s.Ink(0.90, 0.90, 0.88); s.Box(new V3(be - 0.0065, -0.0100, 0.0530), new V3(0.0030, 0.0028, 0.0070), 0.0008); for (int i = 0; i < 5; i++) { s.Ink(i == 0 ? new V3(0.7, 0.06, 0.05) : i == 4 ? new V3(0.05, 0.05, 0.06) : i%2 == 0 ? new V3(0.80, 0.80, 0.80) : new V3(0.10, 0.25, 0.60), Mat.Rubber); s.Pipe(0.00055, 0.003, 5, new V3(be + 0.001, -0.0118 + i*0.0009, 0.0655), new V3(be - 0.0065, -0.0118 + i*0.0009, 0.0655), new V3(be - 0.0065, -0.0118 + i*0.0009, 0.0590)); }
    }
    static V3 Mark(int model, Coat c) { return model == Models.Bare || model == Models.Matinee || model == Models.Humbug ? c.Main : c.Side; } // colour of small parts
    // the camera, drawn looking along x, origin at the axis it tilts about
    static void EyeOf(Shapes3 s, int model, Coat c) {
      s.Ink(0.10, 0.10, 0.11, Mat.Rubber); s.Box(new V3(-0.0030, 0, 0), new V3(0.0068, 0.0094, 0.0094), 0.0012); s.Ink(Mark(model, c), Mat.Rubber); s.Box(new V3(-0.0062, 0, 0), new V3(0.0016, 0.0096, 0.0096), 0.0008); s.In(new Pose(new V3(0.0030, 0, 0), Quat.LookZ(V3.UX, V3.UY)), () => { s.Ink(0.08, 0.08, 0.09, Mat.Metal); s.Lathe(28, false, 0.0090, 0.0006, 0.0074, 0.0012, 0.0068, 0.0020, 0.0068, 0.0062, 0.0064, 0.0068, 0.0052, 0.0068, 0.0046, 0.0056); s.Ink(0.03, 0.045, 0.07, Mat.Glass); s.Lathe(24, false, 0.0048, 0.0052, 0.0040, 0.0064, 0.0024, 0.0072, 0, 0.0075); });
    }

    // ---------- what turns ----------
    static void BellOf(Shapes3 s, int model, Coat c) { V3 mark = Mark(model, c); // 2207: 27.5 mm wide; origin on the shaft at the height of the frame's centre
      s.Ink(0.15, 0.15, 0.17, Mat.Metal); s.Lathe(36, false, 0.0129, 0.0030, 0.01375, 0.0032, 0.01375, 0.0128, 0.0130, 0.0146, 0.0112, 0.0152, 0.0108, 0.0142, 0.0129, 0.0132, 0.0129, 0.0030); s.Ink(mark, Mat.Metal); s.Lathe(36, false, 0.01382, 0.0112, 0.01382, 0.0122); s.Ink(0.20, 0.20, 0.22, Mat.Metal); for (int k = 0; k < 7; k++) { double a = k*2*Math.PI/7; s.Box(new Pose(Shapes3.Cyl(0.0080, a, 0.0145), Quat.Axis(V3.UZ, a)), new V3(0.0038, 0.0014, 0.0008), 0.0004); } s.Drum(0.0054, 0.0134, 0.0182, 0.0005, 20);
      s.Ink(Alu, Mat.Metal); s.Rod(V3.UZ*0.016, V3.UZ*0.0325, 0.0024, 12); s.Ink(mark, Mat.Metal); s.In(new Pose(0, 0, 0.0257), () => { s.Lathe(6, true, 0.0046, 0, 0.0046, 0.0036, 0.0040, 0.0044, 0.0026, 0.0044); s.Drum(0.0052, 0, 0.0007, 0.0002, 18); });
    }
  }
}
