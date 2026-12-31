// What a drone with other motors or another weight can do, for the settings page. Everything comes from the same model that flies.
namespace Wash {
  using System; using System.Collections.Generic;

  public class Figures {
    public double Lift, Hover, Top, Minutes; // full thrust against the weight; throttle for hovering in %; level speed at full throttle in km/h; how long one battery lasts in hover
    static readonly Dictionary<(double, double), Figures> known = new Dictionary<(double, double), Figures>();
    public static Figures Of(Build b) { // takes some hundredths of a second for a new drone
      var key = (b.Power, b.Mass); lock (known) if (known.TryGetValue(key, out var old)) return old;
      double each = b.Mass*Spec.G/4, w = Spec.SpeedFor(each), duty = Spec.Duty(each, 24, b), amp = 4*duty*(Spec.StaticTorque(w, each)/b.Ke + Spec.Idle); var f = new Figures { Lift = Spec.Thrust(1, 22.5, b)/each, Hover = 100*(duty - Spec.IdleDuty)/(1 - Spec.IdleDuty), Minutes = 60*0.85*Spec.Capacity/(amp + 1.5) /* the electronics take 1.5 A */, Top = 3.6*Fastest(b) };
      lock (known) known[key] = f; return f;
    }
    static double Fastest(Build b) { // flies it: full throttle, and only as much tilt that it neither climbs nor sinks
      var d = new Drone(new World()) { Damage = false, Endless = true }; d.Fit(b); d.Place(new V3(0, 0, 900), 0); d.At = new Pose(d.At.P, Quat.Axis(V3.UY, 1.0)); d.V = new V3(20, 0, 0); for (int i = 0; i < 4; i++) d.Rpm[i] = Spec.SpeedFor(b.Mass*Spec.G/2); var c = new Fc { Mode = Mode.Acro }; c.Airborne(); double push = 4*Spec.Thrust(1, 22.5, b)/b.Mass, last = 0, acc = 0, sum = 0; int n = 0;
      for (int i = 0; i < 9000; i++) { acc += ((d.V.Z - last)/Drone.Dt - acc)*0.02; last = d.V.Z; c.Cap[2] = 1; c.Cap[3] = Math.Clamp((4*d.V.Z + 4*acc)/push*57.3/c.MaxRate, -0.3, 0.3); c.Cap[4] = Math.Clamp(-d.At.Y.Z*2, -0.2, 0.2); c.Step(d); d.Step(c.Out); if (i >= 7500) { sum += Math.Sqrt(d.V.X*d.V.X + d.V.Y*d.V.Y); n++; } }
      return sum/n;
    }
  }
}
