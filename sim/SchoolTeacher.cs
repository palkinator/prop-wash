// The flying teacher: moves the cap like a calm hand, a little late, never the motors. What he does is written in each exercise (Teach).
namespace Wash.Lessons {
  using System; using System.Collections.Generic;

  class Tutor : Coach {
    public readonly Practice L; public readonly Drone D; public readonly Fc F; public int Phase; public double T, Rx, Ry, Yaw0; public V3 Rest; // T: seconds in this phase; Rx, Ry: degrees turned about the own axes in it
    const double Deg = Math.PI/180, Delay = 0.045, Lag = 0.055; readonly double[] want = new double[6], hand = new double[6]; readonly double[,] late = new double[45, 6]; int at; Exercise now; double wait; V3 seen;
    public Tutor(Practice l, Drone d, Fc f) { L = l; D = d; F = f; }
    public void Next() { Phase++; T = Rx = Ry = 0; }
    public override void Act(double dt) {
      Array.Clear(want, 0, 6); if (L.Now != now || (D.At.P - seen).Len > 0.3) { now = L.Now; Phase = 0; T = Rx = Ry = 0; Yaw0 = Exercise.Nose(D); Rest = D.At.P; } seen = D.At.P;
      if (L.Stage == Stage.Ready) { wait += dt; if (wait > 0.8) want[2] = F.Landed ? 0.3 : 0.15; } else if (L.Stage == Stage.Fly) { T += dt; Rx += D.Om.X*dt/Deg; Ry += D.Om.Y*dt/Deg; if (F.Landed && !(now is Land)) want[2] = 0.32; else now.Teach(this, want, dt); }
      else if (L.Stage == Stage.Done && !F.Landed && !(now is Land)) Vel(want, V3.Zero, Yaw0, V3.Zero, 0);
      for (int i = 0; i < 6; i++) { double w = late[at, i]; late[at, i] = Math.Clamp(want[i], -1, 1); hand[i] += (w - hand[i])*(1 - Math.Exp(-dt/Lag)); F.Cap[i] = Math.Abs(hand[i]) < 0.004 ? 0 : hand[i]; } at = (at + 1)%45;
    }
    // fly to a point and stay there, nose towards yaw
    public void Go(double[] c, V3 to, double yaw, double speed) { V3 w = to - D.At.P; double l = w.Len; Vel(c, w.Unit*Math.Min(speed, Math.Min(l*1.25, Math.Sqrt(2*2.6*l))), yaw, V3.Zero, 0); }
    // cap for a wanted speed (world), direction of the nose, extra acceleration (for bends) and turn rate (rad/s, left positive)
    public void Vel(double[] c, V3 v, double yaw, V3 ff, double turn) {
      double head = Fc.Yaw(D.At.R), e = Math.IEEERemainder(yaw - head, 2*Math.PI); Quat face = Quat.Axis(V3.UZ, head);
      if (F.Mode == Mode.Angle) { // as the school teaches it: slide for the speed, twist for the direction, lean only when it has to go sideways
        V3 h = face.Inv*v, s = face.Inv*D.V, a = face.Inv*ff; c[1] = h.X/F.MaxSpeed/(h.X < 0 ? 0.35 : 1); double ay = Math.Clamp((h.Y - s.Y)*1.6 + a.Y, -7, 7), lean = -Math.Atan(ay/Spec.G)/(F.MaxTilt*Deg); c[4] = Math.Abs(lean) < 0.05 && Math.Abs(h.Y) < 0.6 ? 0 : lean;
        c[5] = Math.Clamp(-(Math.Clamp(e*1.9, -1.8, 1.8) + turn)/(240*Deg), -0.7, 0.7); if (F.Hold) Push(c, Spec.Mass/4*(Spec.G + Math.Clamp((v.Z - D.V.Z)*2.6, -4, 5))); else c[2] = Math.Clamp(v.Z*0.10 + (v.Z - D.V.Z)*0.06, -0.35, 0.35); return; }
      V3 acc = v - D.V; V3 flat = new V3(acc.X*1.7 + ff.X, acc.Y*1.7 + ff.Y, 0); if (flat.Len > 9) flat = flat.Unit*9; V3 force = flat + new V3(D.V.X, D.V.Y, 0)*0.22 + V3.UZ*(Spec.G + Math.Clamp(acc.Z*2.6 + ff.Z, -5, 9));
      V3 z = face.Inv*force.Unit, roll = V3.UZ.Cross(z); double q = roll.Len; roll = q < 1e-9 ? V3.Zero : roll*(Math.Atan2(q, z.Z)/q); double push = Math.Max(0, force.Dot(D.Up))*Spec.Mass/4, k = F.MaxRate*Deg;
      V3 w = (D.At.R.Inv*face*Quat.Exp(roll)).Unit.Log*4.5 + D.At.R.Inv*V3.UZ*(Math.Clamp(e*1.6, -2, 2) + turn) - new V3(D.Om.X, D.Om.Y, 0)*0.12; if (w.Len > 7.5) w = w.Unit*7.5; c[4] = w.X/k; c[3] = w.Y/k; c[5] = -w.Z/(F.MaxYaw*Deg); Push(c, push);
    }
    public void Push(double[] c, double perMotor) { double t = (Spec.Duty(perMotor, D.Volt) - Spec.IdleDuty)/(1 - Spec.IdleDuty); c[2] = t > F.Hover ? Fc.Unsoft((t - F.Hover)/(1 - F.Hover)) : (t - F.Hover)/F.Hover; }
    public double Rate(double degPerSec) { return Math.Clamp(degPerSec/F.MaxRate, -1, 1); }
    // turn into an attitude and hold it; returns how many degrees are missing
    public double Pose(double[] c, Quat to, double most) { V3 e = (D.At.R.Inv*to).Unit.Log, w = e*4.5 - D.Om*0.10; double m = most*Deg; if (w.Len > m) w = w.Unit*m; c[4] = w.X/(F.MaxRate*Deg); c[3] = w.Y/(F.MaxRate*Deg); c[5] = -w.Z/(F.MaxYaw*Deg); return e.Len/Deg; }
    // part of a loop: hold a turn rate (deg/s) backwards, with as much lift as the bend needs at this speed
    public void Round(double[] c, double rate, double more = 0) { rate = Math.Min(rate, 80 + T*600); c[3] = Rate(-rate); Push(c, Math.Max(0, D.V.Len*rate*Deg + Spec.G*D.Up.Z + more)*Spec.Mass/4); }
    // quietly at a point, ready for a trick?
    public bool Quiet(V3 p, double yaw) { return T > 0.7 && (D.At.P - p).Len < 1.5 && D.V.Len < 0.8 && D.Om.Len < 0.4 && Exercise.Off(Exercise.Nose(D), yaw) < 0.12; }
  }
}
