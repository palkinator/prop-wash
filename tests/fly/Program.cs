// dotnet run -c Release --project tests/fly [physics|modes|speed|free|contact|field|pilot|fuzz]   (no name: everything, in parallel)
namespace Wash {
  using System; using System.Collections.Generic; using System.Globalization; using System.Linq; using System.Text; using System.Threading.Tasks;

  public class Check {
    public readonly StringBuilder Text = new StringBuilder(); public int Bad, All;
    public void Say(string s) { Text.AppendLine(s); }
    public void In(string what, double v, double lo, double hi, string unit = "") { All++; bool ok = v >= lo && v <= hi; if (!ok) Bad++; Text.AppendLine((ok ? "  ok     " : "  FAILED ") + what + ": " + v.ToString("0.###", CultureInfo.InvariantCulture) + " " + unit + "   (" + lo.ToString(CultureInfo.InvariantCulture) + " to " + hi.ToString(CultureInfo.InvariantCulture) + ")"); }
    public void Is(string what, bool ok) { All++; if (!ok) Bad++; Text.AppendLine((ok ? "  ok     " : "  FAILED ") + what); }
  }
  public static partial class Tests {
    static int Main(string[] args) {
      var all = new Dictionary<string, Action<Check>> { { "physics", Physics }, { "modes", Modes }, { "contact", Contact }, { "radio", RadioTest } }; More(all);
      var run = all.Where(p => args.Length == 0 || args.Contains(p.Key)).ToList(); var res = new Check[run.Count]; Parallel.For(0, run.Count, i => { res[i] = new Check(); res[i].Say("== " + run[i].Key); try { run[i].Value(res[i]); } catch (Exception e) { res[i].Bad++; res[i].Say("  FAILED " + e); } });
      foreach (var r in res) Console.Write(r.Text); int bad = res.Sum(r => r.Bad); Console.WriteLine(bad == 0 ? "ALL PASSED, " + res.Sum(r => r.All) + " checks" : bad + " FAILED of " + res.Sum(r => r.All)); return bad == 0 ? 0 : 1;
    }
    static partial void More(Dictionary<string, Action<Check>> all);
    const double Deg = Math.PI/180;
    static Drone New(double z, World w = null) { var d = new Drone(w ?? new World()); d.Place(new V3(0, 0, z), 0); return d; }
    static void Spin(Drone d, double duty) { double w = Spec.SpeedFor(Spec.Thrust(duty, d.Volt)); for (int i = 0; i < 4; i++) d.Rpm[i] = w; }

    static void Physics(Check c) {
      double hover = Spec.Duty(Spec.Mass*Spec.G/4, 25.1), full = Spec.Thrust(1, 22.5); c.In("hover throttle", 100*hover, 18, 32, "%"); c.In("hover speed", Spec.SpeedFor(Spec.Mass*Spec.G/4)*60/2/Math.PI, 8000, 11500, "rpm");
      c.In("full thrust per motor, sagged battery", full/9.81*1000, 1300, 1900, "g"); c.In("thrust to weight", 4*full/Spec.Mass/9.81, 7.5, 11.5);
      // free fall and the final speed with the motors off
      var d = New(4000); var z = new double[4]; for (int i = 0; i < 1000; i++) d.Step(z); c.In("speed after 1 s of fall", -d.V.Z, 9.0, 9.82, "m/s"); for (int i = 0; i < 20000; i++) d.Step(z); c.In("falling speed limit", d.V.Len, 18, 40, "m/s");
      // hover in still air with fixed throttle
      d = New(50); for (int i = 0; i < 4; i++) { z[i] = hover; } Spin(d, hover); for (int i = 0; i < 1500; i++) { for (int k = 0; k < 4; k++) z[k] = Spec.Duty(Spec.Mass*Spec.G/4, d.Volt); d.Step(z); d.Om = V3.Zero; d.At.R = Quat.Identity; } c.In("vertical drift at hover throttle after 1.5 s", d.V.Z, -0.5, 0.5, "m/s"); c.In("hover current", d.Amp, 5.5, 10, "A"); double cruise = d.Amp;
      // how quickly a motor follows
      d = New(500); Spin(d, 0.25); double w0 = d.Rpm[0], w1 = Spec.SpeedFor(Spec.Thrust(0.6, 24)); int ms = 0; for (; ms < 200 && d.Rpm[0] < w0 + 0.63*(w1 - w0); ms++) { for (int k = 0; k < 4; k++) z[k] = 0.6; d.Step(z); d.Om = V3.Zero; d.At.R = Quat.Identity; } c.In("motor reaction, 25 to 60 % (63 %)", ms, 12, 45, "ms");
      // full throttle straight up
      d = New(5); Spin(d, .25); for (int i = 0; i < 3000; i++) { for (int k = 0; k < 4; k++) z[k] = 1; d.Step(z); d.Om = V3.Zero; d.At.R = Quat.Identity; if (i == 999) c.In("height gained in 1 s of full throttle", d.At.P.Z - 5, 22, 45, "m"); } c.In("climbing speed limit", d.V.Z, 30, 50, "m/s"); c.In("current while climbing", d.Amp, 60, 160, "A"); { var q = New(500); Spin(q, .9); for (int i = 0; i < 400; i++) { for (int k = 0; k < 4; k++) z[k] = 1; q.Step(z); q.Fix(V3.Zero); } c.In("current at full throttle standing", q.Amp, 110, 190, "A"); c.In("battery under full load", q.Volt, 18.5, 23, "V"); }
      // top speed: level flight at full throttle, tilt chosen so that the height holds
      d = New(300); double tilt = 70*Deg; for (int i = 0; i < 12000; i++) { for (int k = 0; k < 4; k++) z[k] = 1; tilt = Math.Clamp(tilt + d.V.Z*0.00002 + (d.V.Z)*1e-5, 0.3, 1.55); d.At.R = Quat.Axis(V3.UY, tilt); d.Om = V3.Zero; d.Charge = 0.9; d.Step(z); } c.In("top speed", d.V.X*3.6, 130, 185, "km/h"); c.Say("         tilt " + (tilt/Deg).ToString("0") + " deg, climb " + d.V.Z.ToString("0.0"));
      // ground effect: less throttle needed right above the ground
      Func<double, double> lift = h => { var q = New(h); Spin(q, hover); double sum = 0; for (int i = 0; i < 600; i++) { for (int k = 0; k < 4; k++) z[k] = hover; q.Step(z); q.Place2(h); if (i >= 300) sum += q.Push.Sum()/300; } return sum; }; double far = lift(5); c.In("lift 6 cm above the ground", 100*(lift(0.06)/far - 1), 8, 30, "% more"); c.In("lift 50 cm above the ground", 100*(lift(0.5)/far - 1), -1, 3, "% more");
      // sinking into the own wash: thrust gets restless, moving sideways cures it
      Func<double, double, double> rough = (sink, side) => { var q = New(50); Spin(q, hover); var s = new List<double>(); for (int i = 0; i < 2500; i++) { for (int k = 0; k < 4; k++) z[k] = hover; q.Step(z); q.Fix(new V3(side, 0, -sink)); if (i > 500) s.Add(q.Push[0]); } double m = s.Average(); return 100*Math.Sqrt(s.Average(v => (v - m)*(v - m)))/m; };
      c.In("thrust jitter hovering", rough(0, 0), 0, 1, "%"); c.In("sinking at 7 m/s", rough(7, 0), 12, 35, "%"); c.In("sinking at 7 m/s while flying 12 m/s forward", rough(7, 12), 0, 5, "%");
      // battery: minutes of hover; energy balance roughly right
      c.In("hover time on one battery", Spec.Capacity*0.85*60/cruise, 6, 12, "min");
      c.In("time per simulated second", Clock(() => { var q = New(30); var f = new Fc { Mode = Mode.Angle }; f.Airborne(); for (int i = 0; i < 5000; i++) { f.Step(q); q.Step(f.Out); } })/5, 0, 60, "ms");
    }
    static double Clock(Action a) { double best = 1e9; for (int i = 0; i < 6; i++) { var s = System.Diagnostics.Stopwatch.StartNew(); a(); best = Math.Min(best, s.Elapsed.TotalMilliseconds); } return best; } // the best of six, because the other tests run at the same time

    static void Run(Drone d, Fc f, double sec, Action<double> each = null) { int n = (int)(sec/Drone.Dt); for (int i = 0; i < n; i++) { f.Step(d); d.Step(f.Out); each?.Invoke(i*Drone.Dt); } }
    static void Modes(Check c) {
      // turn rates: step of the stick
      foreach (int axis in new[] { 4, 3, 5 }) foreach (double size in new[] { 0.25, 1.0 }) {
        var d = New(200); var f = new Fc { Mode = Mode.Acro }; f.Airborne(); Spin(d, 0.25); Run(d, f, 0.5); f.Cap[axis] = size; double want = size*(axis == 5 ? f.MaxYaw : f.MaxRate), peak = 0, t90 = 0; Func<double> now = () => (axis == 4 ? d.Om.X : axis == 3 ? d.Om.Y : -d.Om.Z)/Deg; double late = 0; int nl = 0;
        Run(d, f, 0.6, t => { double v = now(); peak = Math.Max(peak, v); if (t90 == 0 && v > 0.9*want) t90 = t; if (t > 0.4) { late += v; nl++; } }); string n = (axis == 4 ? "roll" : axis == 3 ? "pitch" : "yaw") + " to " + want.ToString("0") + " deg/s";
        c.In(n + ": 90 % reached", t90*1000, 10, axis == 5 ? 330 : 110, "ms"); c.In(n + ": overshoot", 100*(peak/want - 1), -2, 16, "%"); c.In(n + ": steady error", 100*Math.Abs(late/nl/want - 1), 0, 4, "%");
      }
      { // acro: hands off keeps attitude and height for a while
        var d = New(50); var f = new Fc { Mode = Mode.Acro }; f.Airborne(); Spin(d, 0.25); Run(d, f, 3); c.In("acro, hands off 3 s: height change", d.At.P.Z - 50, -1.5, 1.5, "m"); c.In("acro, hands off 3 s: tilt", Math.Acos(d.Up.Z)/Deg, 0, 2, "deg");
        f.Cap[4] = 1; double turned = 0; Run(d, f, 1.2, t => { turned += d.Om.X*Drone.Dt/Deg; if (turned > 320) f.Cap[4] = 0; }); c.In("one roll ends level", Math.Acos(Math.Clamp(d.Up.Z, -1, 1))/Deg, 0, 40, "deg"); }
      { // angle
        var d = New(50); var f = new Fc { Mode = Mode.Angle }; f.Airborne(); Spin(d, 0.25); f.Cap[3] = 0.5; double peak = 0; Run(d, f, 1.5, t => peak = Math.Max(peak, Math.Acos(d.Up.Z)/Deg)); c.In("angle, half tilt", Math.Acos(d.Up.Z)/Deg, 26, 29, "deg"); c.In("angle, overshoot", peak - 27.5, -1, 3, "deg"); c.In("flies forward", d.V.X, 4, 12, "m/s"); c.In("height kept while tilted", d.At.P.Z - 50, -1.5, 2.5, "m");
        f.Cap[3] = 0; double back = 0; Run(d, f, 1, t => { if (back == 0 && Math.Acos(Math.Clamp(d.Up.Z, -1, 1))/Deg < 3) back = t; }); c.In("level again after", back*1000, 50, 500, "ms"); c.In("brakes by itself", d.V.X, 0, 7, "m/s");
        f.Cap[5] = 1; f.Cap[3] = 0.4; Run(d, f, 2); c.In("tilt during a full turn", Math.Acos(d.Up.Z)/Deg, 17, 28, "deg"); }
      foreach (Mode m in new[] { Mode.Acro, Mode.Angle }) foreach (bool hold in new[] { false, true }) { // from the ground, up, and down again
        var d = New(Drone.Stand); var f = new Fc { Mode = m, Hold = hold }; string n = m + (hold ? ", throttle stays: " : ": "); Run(d, f, 1); c.Is(n + "waits on the ground", f.Landed && d.At.P.Z < 0.05 && d.V.Len < 0.02); f.Cap[2] = hold ? 0.40 : 0.3; Run(d, f, 1.0); f.Cap[2] = 0; c.In(n + "in the air", d.At.P.Z, 0.3, 14, "m");
        double most = 0; for (int i = 0; i < 40000 && !(f.Landed || f.Crashed); i++) { double vz = Math.Max(-1.2, -0.25 - 0.8*Math.Max(0, d.At.P.Z - 0.05)); f.Cap[2] = Math.Clamp((vz - d.V.Z)*(hold ? 0.8 : 0.25) - (d.Ground < 0.12 ? 0.4 : 0), -1, 1); if (m == Mode.Acro) { f.Cap[3] = Math.Clamp(-(d.At.X.Z)*-0.5, -1, 1); f.Cap[4] = Math.Clamp(d.At.Y.Z*-0.5, -1, 1); } f.Step(d); d.Step(f.Out); most = Math.Max(most, d.HitSpeed); } c.Is(n + "lands and idles", f.Landed && !f.Crashed); c.In(n + "touchdown", most, 0, 2.5, "m/s"); c.Is(n + "props whole", d.Prop.Min() == 1); }
    }

    static void Contact(Check c) {
      var z = new double[4]; { var d = New(2); double top = 0; int n = 0; for (int i = 0; i < 4000; i++) { d.Step(z); if (d.Touching) n++; if (n > 0) top = Math.Max(top, d.At.P.Z); } c.In("dropped from 2 m, comes to rest at", d.At.P.Z*100, 1.5, 2.3, "cm"); c.In("bounces", top, 0.05, 0.6, "m"); c.In("lies still", d.V.Len, 0, 0.02, "m/s"); }
      var w = new World(); w.Solids.Add(Solid.Box(new Pose(20, 0, 5), new V3(0.06, 6, 5), Stuff.Wood)); w.Solids.Add(Solid.Rod(new V3(40, 30, 0), new V3(40, 30, 10), 0.025, Stuff.Metal)); w.Solids.Add(Solid.Rod(new V3(40, -30, 0), new V3(40, -30, 10), 0.25, Stuff.Wood)); w.Index();
      int through = 0, all = 0, hit = 0; double worst = 0; var r = new Random(4);
      foreach (double speed in new[] { 3.0, 10, 20, 35, 45 }) for (int k = 0; k < 40; k++) for (int what = 0; what < 3; what++) {
        var d = new Drone(w); double off = (r.NextDouble() - 0.5)*(what == 0 ? 8 : 0.16), y = what == 0 ? 0 : what == 1 ? 30 : -30, x = what == 0 ? 20 : 40; d.Place(new V3(x - 3, y + off, 4), 0); d.At.R = Quat.Exp(new V3(r.NextDouble() - .5, r.NextDouble() - .5, r.NextDouble() - .5)*4); d.V = new V3(speed, 0, 0); double e0 = speed*speed; bool t = false; double deep = 0; all++;
        for (int i = 0; i < 2500; i++) { d.Step(z); t |= d.Touching; V3 n; foreach (var s in w.Solids) deep = Math.Max(deep, -s.Dist(d.At.P, out n)); if (what == 0 && Math.Abs(d.At.P.Y) < 5.5 && d.At.P.Z < 9 && d.At.P.X > 20.05) { through++; break; } if (d.V.Len2 > e0 + 2*9.81*6 + 4) { worst = Math.Max(worst, d.V.Len2 - e0); } } if (t) hit++; }
      c.Is("no flight through a 12 cm wall (" + through + " of 200)", through == 0); c.In("hits seen", 100.0*hit/all, 90, 100, "%"); c.In("energy gained in a crash", worst, 0, 1, "m2/s2");
      { var d = New(1.2); d.Damage = true; Spin(d, 0.4); d.At.R = Quat.Axis(V3.UX, 1.4); d.V = new V3(4, -3, -5); for (int i = 0; i < 1500; i++) d.Step(new[] { .3, .3, .3, .3 }); c.In("props lost in a crash with running motors", d.Prop.Count(p => p < 1), 1, 4); d = New(1.2); d.Damage = false; Spin(d, 0.4); d.At.R = Quat.Axis(V3.UX, 1.4); d.V = new V3(4, -3, -5); for (int i = 0; i < 1500; i++) d.Step(new[] { .3, .3, .3, .3 }); c.Is("none with damage off", d.Prop.Min() == 1); }
      { var d = New(0.3); d.At.R = Quat.Axis(V3.UX, Math.PI); var f = new Fc { Mode = Mode.Angle }; f.Off = true; Run(d, f, 3); c.Is("on its back: counted as a crash", f.Crashed); }
    }
  }
  static class TestTools { public static void Place2(this Drone d, double h) { d.At = new Pose(0, 0, h); d.V = d.Om = V3.Zero; } public static void Fix(this Drone d, V3 v) { d.V = v; d.At = new Pose(0, 0, 50); d.Om = V3.Zero; } }
}
