namespace Wash {
  using System; using System.Collections.Generic; using System.Linq; using System.Threading.Tasks;
  public static partial class Tests {
    static readonly Lazy<Meadow> field = new Lazy<Meadow>(() => new Meadow());
    class Lap { public string Name; public int Gates, Tries; public double Time, Worst; public bool Crashed, Props; }
    static Lap Round(Mode mode, bool hold, double wind, double delay, double shake, int seed, double limit = 130) {
      var w = new Meadow { WindSpeed = wind }; w.Seed(seed); var d = new Drone(w) { Endless = false }; d.Place(new V3(0, 0, Drone.Stand), 0); var f = new Fc { Mode = mode, Hold = hold }; var p = new Pilot(w, d, f, seed) { Delay = delay, Shake = shake }; int gates = 0, next = 0; double t = 0; var r = new Lap { Name = mode + (hold ? " stays" : "") + ", wind " + wind + ", delay " + delay*1000 + " ms" };
      for (int i = 0; i < limit/Drone.Dt && gates < 12 && !f.Crashed; i++) { V3 a = d.At.P; p.Act(Drone.Dt); f.Step(d); d.Step(f.Out); t += Drone.Dt; int g = w.Through(a, d.At.P); if (g == next) { gates++; next = (next + 1)%6; } r.Worst = Math.Max(r.Worst, d.HitSpeed); } r.Gates = gates; r.Time = t; r.Crashed = f.Crashed; r.Props = d.Prop.Min() == 1; return r;
    }
    static void Pilots(Check c) {
      var jobs = new List<Func<Lap>>(); foreach (Mode m in new[] { Mode.Angle, Mode.Acro }) foreach (bool hold in new[] { false, true }) { foreach (var v in new[] { (0.0, 0.10, 0.02), (5.0, 0.10, 0.03), (0.0, 0.16, 0.05) }) for (int s = 1; s <= 2; s++) { int seed = s; jobs.Add(() => Round(m, hold, v.Item1, v.Item2, v.Item3, seed)); } }
      var res = new Lap[jobs.Count]; Parallel.For(0, jobs.Count, i => res[i] = jobs[i]()); foreach (var g in res.GroupBy(x => x.Name)) { c.In(g.Key + ": gates in two rounds (worst of " + g.Count() + ")", g.Min(x => x.Gates), 12, 12); c.Say("         " + string.Join(", ", g.Select(x => x.Time.ToString("0.0") + " s" + (x.Worst > 0.5 ? ", bumped " + x.Worst.ToString("0.0") : "") + (x.Props ? "" : ", prop broken") + (x.Crashed ? ", CRASHED" : "")))); }
      string[] name = { "roll", "forward flip", "backward flip" }; for (int k = 0; k < 3; k++) for (int h = 0; h < 2; h++) { var w = field.Value; var d = new Drone(w); d.Place(new V3(0, -15, 10), 0); var f = new Fc { Mode = Mode.Acro, Hold = h == 1 }; f.Airborne(); for (int i = 0; i < 4; i++) d.Rpm[i] = 1000; var p = new Pilot(w, d, f, 3); double low = 99, high = 0; int n = 0; for (int i = 0; i < 700; i++) { p.Act(Drone.Dt); f.Step(d); d.Step(f.Out); } double z0 = d.At.P.Z; p.Figure(k); double most = 0; for (int i = 0; i < 3500; i++) { p.Act(Drone.Dt); f.Step(d); d.Step(f.Out); most = Math.Max(most, p.Turned); low = Math.Min(low, d.Ground); high = Math.Max(high, d.Ground); if (d.Touching) n++; } string t = name[k] + (h == 1 ? ", throttle stays" : ""); c.In(t + ": lowest height", low, 1.2, 99, "m"); c.Is(t + ": level again, nothing touched (top " + high.ToString("0.0") + " m)", d.Up.Z > 0.8 && n == 0 && most > 250); }
    }
    // wild random input in every mode, wind, damage: numbers stay sane, nobody ends below the ground
    static void Fuzz(Check c) {
      int bad = 0, crashed = 0; double top = 0; object gate = new object(); Parallel.For(0, 60, k => { var w = new Meadow { WindSpeed = k%4*4 }; w.Seed(k); var r = new Random(k); var d = new Drone(w) { Damage = k%2 == 0 }; d.Place(new V3(0, 0, Drone.Stand), 0); var f = new Fc { Mode = (Mode)(k%2), Hold = k%5 == 0 }; bool wrong = false; double best = 0; int falls = 0; string why = "";
        for (int i = 0; i < 25000; i++) { if (i%(100 + k*7) == 0) for (int j = 0; j < 6; j++) f.Cap[j] = r.NextDouble() < 0.3 ? 0 : r.NextDouble()*2 - 1 + (j == 2 ? 0.1 : 0); if (i%4000 == 3999) f.Switch((Mode)r.Next(2)); f.Step(d); d.Step(f.Out); best = Math.Max(best, d.V.Len); double g = d.At.P.Z - w.Ground(d.At.P.X, d.At.P.Y); if (!double.IsFinite(d.At.P.X + d.Om.X + d.Volt + d.Rpm[0]) || g < -0.12 || d.V.Len > 75) { wrong = true; why = i + " " + d.At.P + " v " + d.V + " above " + g; break; } if (f.Crashed) { falls++; d.Repair(); d.Place(d.At.P + V3.UZ*2, 0); f.Airborne(); } }
        lock (gate) { if (wrong) { bad++; c.Say("         run " + k + ": " + why); } crashed += falls; top = Math.Max(top, best); } });
      c.In("random flights that went wrong", bad, 0, 0, "of 60"); c.In("crashes in them", crashed, 5, 600); c.In("highest speed", top*3.6, 60, 270, "km/h");
    }
  }
}
