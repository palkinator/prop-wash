// Automatic pilot. It sees the drone and moves the cap like a person would: late, not too fast, with a slight tremor.
// It flies in the tests, in the background of the menu and for the pictures. It gets no access to the motors.
namespace Wash {
  using System; using System.Collections.Generic;

  public class Pilot : Coach {
    readonly Meadow m; readonly Drone d; readonly Fc f; readonly Random r; readonly Queue<double[]> late = new Queue<double[]>(); readonly double[] hand = new double[6], tremor = new double[6];
    public double Speed = 7, Delay = 0.10, Lag = 0.06, Shake = 0.02; public int Next, Passed; public double Turned; int figure = -1; double phase; public bool Busy { get { return figure >= 0; } }
    public Pilot(Meadow m, Drone d, Fc f, int seed = 1) { this.m = m; this.d = d; this.f = f; r = new Random(seed); }
    public void Figure(int kind) { figure = kind; phase = 0; Turned = 0; } // Acro only: 0 roll, 1 forward flip, 2 back flip (loop)

    // velocity that leads through the next gate: first to a point in front of it, then along its axis
    V3 Wish() {
      var g = m.Gates[Next]; V3 p = g.At.Inv*d.At.P; double side = Math.Sqrt(p.Y*p.Y + p.Z*p.Z); if (p.X > 1.0 && p.X < 6 && side < 1.6) { Next = (Next + 1)%m.Gates.Count; Passed++; return Wish(); }
      const double pull = 1.6;
      V3 v; if (p.X < -0.2 && side < 0.30*-p.X + 0.45) v = new V3(Speed*Math.Clamp(1.15 - side*0.5, 0.25, 1), -p.Y*pull, -p.Z*pull);
      else { V3 to = new V3(-7, 0, 0) - p; double l = to.Len; v = to/Math.Max(l, 0.1)*Math.Min(Speed*1.1, 1.0 + l*1.1); }
      V3 w = g.At.R*v; double low = d.Ground - 1.0; if (low < 0) w.Z = Math.Max(w.Z, -low*2); foreach (var s in m.SolidsAt(d.At.P)) { V3 n; double q = s.Dist(d.At.P, out n); if (q < 0.45) w += n*(2.5*(0.45 - q)/0.45); } return w;
    }
    public override void Act(double dt) {
      var want = new double[6]; if (f.Landed) want[2] = 0.35; else if (figure >= 0) Trick(want, dt); else Steer(want, Wish(), m.Gates[Next]);
      late.Enqueue(want); while (late.Count > Math.Max(1, Delay/dt)) want = late.Dequeue();
      for (int i = 0; i < 6; i++) { tremor[i] += -tremor[i]*dt/0.12 + Shake*Math.Sqrt(2*dt/0.12)*World.Normal(r); hand[i] += (Math.Clamp(want[i], -1, 1) - hand[i])*(1 - Math.Exp(-dt/Lag)); f.Cap[i] = Math.Clamp(hand[i] + (Math.Abs(hand[i]) > 0.02 || f.Mode == Mode.Acro ? tremor[i]*(0.4 + Math.Abs(hand[i])) : 0), -1, 1); }
    }
    void Steer(double[] c, V3 v, Gate g) {
      double yaw = Fc.Yaw(d.At.R); V3 look = g.At.P - d.At.P; double a = (g.At.Inv*d.At.P).X > -3.5 ? Math.Atan2(g.At.X.Y, g.At.X.X) : Math.Atan2(look.Y, look.X), e = Math.IEEERemainder(a - yaw, 2*Math.PI); Quat face = Quat.Axis(V3.UZ, yaw); V3 h = face.Inv*v;
      V3 acc = v - d.V; acc = new V3(acc.X*1.7, acc.Y*1.7, acc.Z*2.6); V3 flat = new V3(acc.X, acc.Y, 0); if (flat.Len > 7.5) flat = flat.Unit*7.5; V3 force = new V3(flat.X, flat.Y, Math.Clamp(acc.Z, -5, 9)) + new V3(d.V.X, d.V.Y, 0)*0.22 + V3.UZ*Spec.G;
      V3 z = face.Inv*force.Unit, lean = V3.UZ.Cross(z); double s = lean.Len; lean = s < 1e-9 ? V3.Zero : lean*(Math.Atan2(s, z.Z)/s); double push = Math.Max(0, force.Dot(d.Up))*Spec.Mass/4;
      if (f.Mode == Mode.Angle) { c[3] = lean.Y/(f.MaxTilt*Math.PI/180); c[4] = lean.X/(f.MaxTilt*Math.PI/180); c[5] = -e*1.1; push *= Math.Max(0.5, d.Up.Z); }
      else { V3 w = (d.At.R.Inv*face*Quat.Exp(lean)).Unit.Log*4.5 + d.At.R.Inv*V3.UZ*(e*1.6) - new V3(d.Om.X, d.Om.Y, 0)*0.12; double k = f.MaxRate*Math.PI/180; c[4] = w.X/k; c[3] = w.Y/k; c[5] = -w.Z/(f.MaxYaw*Math.PI/180); }
      double t = (Spec.Duty(push, d.Volt) - Spec.IdleDuty)/(1 - Spec.IdleDuty); c[2] = f.Hold ? (t - f.Level)*5 : t > f.Hover ? Fc.Unsoft((t - f.Hover)/(1 - f.Hover)) : (t - f.Hover)/f.Hover;
    }
    // a jump upwards (longer when the throttle has to be moved up first), then one full turn with little throttle, then catch
    void Trick(double[] c, double dt) {
      phase += dt; if (phase < (f.Hold ? 0.75 : 0.45)) { c[2] = f.Hold ? (0.6 - f.Level)*5 : 0.7; return; } int k = figure == 0 ? 4 : 3, sign = figure == 2 ? -1 : 1; Turned += (figure == 0 ? d.Om.X : d.Om.Y)*sign*dt*180/Math.PI;
      if (Turned < 265 && phase < 3) { c[k] = 0.85*sign; c[2] = f.Hold ? (0.12 - f.Level)*5 : -0.55; } else figure = -1;
    }
  }
}
