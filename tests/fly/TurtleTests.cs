// Turtle mode: after a crash two motors turn backwards and put the drone back on its feet.
namespace Wash {
  using System; using System.Linq;

  public static partial class Tests {
    // throws it down upside down, waits until it counts as a crash, then holds the stick for as long as it is not ready again. Returns the seconds it took, or 99
    static double Flip(World w, Quat q, double cx, double cy, out Drone d, out double high, double yaw = 0, bool damage = false) {
      d = new Drone(w) { Damage = damage }; d.Place(new V3(0, 0, 0.5), 0); d.At.R = Quat.Axis(V3.UZ, yaw)*q; var f = new Fc { Mode = Mode.Acro, CanFlip = true }; f.Airborne(); f.Off = true; Run(d, f, 3); high = 0; if (!f.Crashed) return -1;
      double t = 0; for (; t < 6 && f.Crashed; t += 0.001) { f.Cap[4] = d.Up.Z < 0.6 ? cx : 0; f.Cap[3] = d.Up.Z < 0.6 ? cy : 0; f.Step(d); d.Step(f.Out); high = Math.Max(high, d.At.P.Z); if (double.IsNaN(d.At.P.X)) return -2; } if (f.Crashed) return 99; if (!f.Landed || f.Off || d.Up.Z < 0.75) return -3;
      f.Cap[4] = f.Cap[3] = 0; f.Cap[2] = 0.3; Run(d, f, 0.8); return d.Ground > 0.3 && d.Up.Z > 0.9 && !f.Crashed && !d.Back.Any(b => b) ? t : -4; // and it takes off again as if nothing had happened
    }
    static void Turtle(Check c) {
      Quat back = Quat.Axis(V3.UX, Math.PI); Drone d; double high; var w = new World();
      foreach (double size in new[] { 0.4, 0.7, 1.0 }) foreach (var (name, cx, cy) in new[] { ("right", 1.0, 0.0), ("left", -1.0, 0.0), ("forward", 0.0, 1.0), ("back", 0.0, -1.0), ("forward right", 0.7, 0.7), ("back left", -0.7, -0.7) }) { double t = Flip(w, back, cx*size, cy*size, out d, out high); c.In("on its back, stick " + (100*size).ToString("0") + " % " + name + ": ready after", t, 0.3, 3.5, "s"); c.In("  height it jumps", high, 0.03, 1.3, "m"); }
      int good = 0, all = 0; double most = 0; var r = new Random(5); for (int i = 0; i < 60; i++) { Quat q = Quat.Exp(new V3(r.NextDouble() - .5, r.NextDouble() - .5, r.NextDouble() - .5)*6); double a = r.NextDouble()*2*Math.PI, s = 0.35 + 0.65*r.NextDouble(); double t = Flip(w, q, Math.Cos(a)*s, Math.Sin(a)*s, out d, out high); if (t == -1) continue; all++; if (t > 0 && t < 6) { good++; most = Math.Max(most, t); } else c.Say("         " + i + ": " + t + " up " + d.Up.Z.ToString("0.00") + " stick " + (Math.Cos(a)*s).ToString("0.00") + " " + (Math.Sin(a)*s).ToString("0.00")); }
      c.In("thrown down any way round, stick in any direction: back on its feet", 100.0*good/Math.Max(1, all), 95, 100, "% of " + all); c.In("the slowest", most, 0.3, 6, "s");
      { // what must not happen
        d = New(0.3); d.At.R = back; var f = new Fc { Mode = Mode.Acro }; f.Airborne(); f.Off = true; Run(d, f, 3); f.Cap[4] = 1; Run(d, f, 2); c.Is("not allowed: it stays where it is", f.Crashed && d.Rpm.Max() < 1);
        f = new Fc { Mode = Mode.Acro, CanFlip = true }; f.Airborne(); f.Off = true; f.Cap[4] = 1; Run(d, f, 3); c.Is("a stick still held from the crash does nothing", f.Crashed && d.Rpm.Max() < 1); f.Cap[4] = 0; Run(d, f, 0.1); f.Cap[4] = 0.12; Run(d, f, 1); c.Is("nor a small tilt", f.Crashed && d.Rpm.Max() < 1 && !f.Flipping);
        d.Prop[1] = 0; f.Cap[4] = 0; Run(d, f, 0.1); f.Cap[4] = 0.8; Run(d, f, 2); c.Is("nor with a lost propeller", f.Crashed && d.Rpm.Max() < 1); }
      { // reversed motors on a stand: half the thrust, downwards, and the brake
        d = New(50); var z = new[] { 0.5, 0.5, 0.5, 0.5 }; Action<int> run = n => { for (int i = 0; i < n; i++) { d.Step(z); d.Fix(V3.Zero); } }; run(400); double up = d.Push.Average(); for (int i = 0; i < 4; i++) z[i] = -0.5; int ms = 0; while (ms < 500 && !d.Back.All(b => b)) { run(1); ms++; } c.In("time to brake and turn round", ms, 5, 160, "ms"); run(400); c.In("thrust backwards", -100*d.Push.Average()/up, 35, 65, "% of forwards"); for (int i = 0; i < 4; i++) z[i] = 0.5; run(700); c.In("and forwards again", 100*d.Push.Average()/up, 99, 101, "%"); }
      { int lost = 0; for (int i = 0; i < 12; i++) { Flip(w, back, Math.Cos(i)*0.8, Math.Sin(i)*0.8, out d, out high, i, true); lost += d.Prop.Count(p => p < 1); } c.In("with damage on: propellers hurt per flip", lost/12.0, 0, 0.8); }
    }
  }
}
