// Flight controller: turns the six motions of the cap into four motor commands, a thousand times a second.
// Three ways to steer:
//   Acro   the cap sets how fast the drone turns, like the sticks of a real FPV transmitter. Nothing levels it.
//   Angle  the cap sets how far the drone tilts, its forward slide how fast it flies. Let go and it levels, brakes and stops. For learning.
//   Free   no drone at all, a camera that goes where the cap goes (FreeCam.cs); the flight controller rests.
namespace Wash {
  using System;

  public enum Mode { Acro, Angle, Free }
  public class Fc {
    public Mode Mode = Mode.Angle; public bool Hold;      // Hold: the lift of the cap moves the throttle and it stays there; otherwise the centre is always hover
    // cap motions, -1..1: 0 right, 1 forward, 2 up, 3 tilt forward, 4 lean right, 5 twist right
    public readonly double[] Cap = new double[6]; public readonly double[] Out = new double[4];
    public double MaxRate = 600, MaxYaw = 360, MaxTilt = 55, MaxSpeed = 20; public bool Brake = true; // deg/s, deg/s, deg; m/s at the full forward slide in Angle; whether Angle brakes when the cap is let go
    public double Level;                                  // throttle 0..1 as shown on the screen; in Hold it is the setting itself
    public bool Landed = true, Crashed, Off;
    public V3 Want;                                       // wanted turn rates (rad/s)
    V3 sum, last, dRate, wantLast; double calm, lying; const double Deg = Math.PI/180, Dt = Drone.Dt;

    public void Reset(double yaw = 0) { sum = last = dRate = wantLast = Want = V3.Zero; calm = lying = pace = sink = 0; fresh = true; Level = 0; Landed = true; Crashed = Off = false; Array.Clear(Out, 0, 4); }
    public void Airborne() { Reset(); Landed = false; Level = Hover; } // put into the air by the game
    public void Switch(Mode m) { if (m == Mode) return; Mode = m; fresh = true; if (Hold) Level = Landed ? 0 : Hover; }
    bool fresh = true; public double Hover = 0.25;        // throttle that carries the drone right now

    static double ToThrottle(double duty) { return (duty - Spec.IdleDuty)/(1 - Spec.IdleDuty); }
    public static double Yaw(Quat q) { return 2*Math.Atan2(q.Z, q.W); } // heading that stays sensible at any tilt

    public void Step(Drone d) {
      double weight = Spec.Mass*Spec.G/4, u = Cap[2]; Quat inv = d.At.R.Inv; Hover = ToThrottle(Spec.Duty(weight, d.Volt)); double upright = d.Up.Z;
      // on the ground, in a heap, or flying?
      bool still = d.Touching && (d.On == null ? d.V : d.V - d.On.Speed(d.At.P)).Len < 0.6 && d.Om.Len < 3; lying = still && upright < 0.5 || still && Off ? lying + Dt : 0; if (lying > 0.7) Crashed = Off = true;
      if (Hold && !Off) Level = Math.Clamp(Level + u*Dt*0.9, 0, 1);
      if (Off) { Array.Clear(Out, 0, 4); Level = Hold ? Level : 0; Want = V3.Zero; return; }
      if (Landed) {
        if (Hold ? Level > Hover*0.95 : u > 0.12) { Landed = false; fresh = true; sum = V3.Zero; calm = 0; }
        else { for (int i = 0; i < 4; i++) Out[i] = Spec.IdleDuty; if (!Hold) Level = 0; Want = V3.Zero; last = inv*V3.Zero; return; }
      } else { bool low = Level < Hover*0.97; calm = still && upright > 0.8 && low ? calm + Dt : 0; if (calm > 0.35) { Landed = true; if (Hold) Level = 0; return; } }

      double push; // wanted thrust per motor
      if (Mode == Mode.Acro) { Want = new V3(Cap[4]*MaxRate, Cap[3]*MaxRate, -Cap[5]*MaxYaw)*Deg; push = Throttle(d, u, weight, 1); }
      else {
        double yaw = Yaw(d.At.R), turn = -Cap[5]*240*Deg; Quat face = Quat.Axis(V3.UZ, yaw); V3 lean = new V3(Cap[4], Cap[3], 0)*(MaxTilt*Deg) + Pace(d, face);
        if (lean.Len > MaxTilt*Deg) lean = lean.Unit*(MaxTilt*Deg); push = Throttle(d, u, weight, Math.Clamp(1 + 3*upright, 0.1, 1)/Math.Max(0.5, upright)); if (!Hold && upright > 0.3) { push = Math.Clamp(push + Keep(d, u)*Spec.Mass/4/Math.Max(0.5, upright), 0.15*weight, Spec.Thrust(1, d.Volt)); Level = Math.Clamp(ToThrottle(Spec.Duty(push, d.Volt)), 0, 1); }
        V3 err = (inv*face*Quat.Exp(lean)).Unit.Log; Want = new V3(err.X, err.Y, 0)*7.5; if (Want.Len > 9) Want = Want.Unit*9; Want += inv*V3.UZ*turn;
      }

      // turn rates: P and I on the error, D on the measured rate, and a kick with the stick (feed forward)
      if (fresh) { last = d.Om; wantLast = Want; dRate = V3.Zero; fresh = false; }
      V3 e = Want - d.Om, raw = (d.Om - last)/Dt, ff = (Want - wantLast)/Dt; last = d.Om; wantLast = Want; dRate += (raw - dRate)*(1 - Math.Exp(-2*Math.PI*110*Dt)); ffs += (ff - ffs)*(1 - Math.Exp(-2*Math.PI*25*Dt));
      double relax = 1/(1 + ffs.Len*0.05); if (!d.Touching) sum += new V3(e.X, e.Y, Math.Abs(e.Z) > 1.2 ? 0 : e.Z)*(Dt*relax); sum = new V3(Math.Clamp(sum.X, -0.6, 0.6), Math.Clamp(sum.Y, -0.6, 0.6), Math.Clamp(sum.Z, -1.5, 1.5));
      double ax = 78*e.X + 260*sum.X - 0.95*dRate.X + 0.55*ffs.X, ay = 78*e.Y + 260*sum.Y - 0.95*dRate.Y + 0.55*ffs.Y, az = 34*e.Z + 60*sum.Z + 0.25*ffs.Z;
      Mix(d, push, ax*Spec.Inertia.X, ay*Spec.Inertia.Y, az*Spec.Inertia.Z);
    }
    V3 ffs;

    // The motors lift eleven times the weight, so the first half of the way up has to be gentle; the full push is still full throttle.
    public static double Soft(double u) { return u*(0.3 + 0.7*u); } public static double Unsoft(double t) { return (-0.3 + Math.Sqrt(0.09 + 2.8*Math.Max(0, t)))/1.4; }
    // the cap's lift as throttle; level = thrust correction for the tilt (Angle), 1 in Acro
    double Throttle(Drone d, double u, double weight, double level) {
      double t = Hold ? Level : u >= 0 ? Hover + (1 - Hover)*Soft(u) : Hover*(1 + u); if (!Hold) Level = t;
      return Math.Min(Spec.Thrust(Spec.IdleDuty + (1 - Spec.IdleDuty)*t, d.Volt)*level, Spec.Thrust(1, d.Volt));
    }
    // Angle: the forward slide of the cap sets the speed over the ground along the nose. Returns the tilt for it, rad: pitch in Y, roll in X.
    // As soon as the pilot tilts the cap, that counts alone; with the cap let go the drone brakes and stops (Brake) or slides on.
    V3 Pace(Drone d, Quat face) {
      double tilt = Math.Sqrt(Cap[3]*Cap[3] + Cap[4]*Cap[4]), tip = 1 - Drone.Smooth(0.10, 0.35, Math.Abs(Cap[3])), ask = Drone.Smooth(0, 0.10, Math.Abs(Cap[1]))*(Cap[1]*Cap[3] < 0 ? tip : 1), hands = Brake ? 1 - Drone.Smooth(0.02, 0.22, tilt) : 0, on = Math.Max(ask, hands); V3 v = face.Inv*d.V;
      if (fresh) pace = v.X; double want = Cap[1]*MaxSpeed*(Cap[1] < 0 ? 0.35 : 1), most = 9*Dt; pace += Math.Clamp(want - pace, -most, most); if (on < 0.01) pace = v.X; pace = Math.Clamp(pace, v.X - 9, v.X + 9); if (fresh || on < 0.5) trim = V3.Zero; else { V3 e = new V3(Math.Clamp(want - v.X, -2, 2), Math.Clamp(-v.Y, -2, 2), 0); trim += e*(Dt*0.8); if (trim.Len > 2.5) trim = trim.Unit*2.5; if (Math.Abs(want - v.X) > 4) trim.X *= 1 - 3*Dt; } if (on < 0.001) return V3.Zero;
      double side = on*(1 - Drone.Smooth(0.02, 0.22, Math.Abs(Cap[4]))), most2 = ask > 0.5 ? 8.5 : 6.5; V3 a = new V3(Math.Clamp((pace - v.X)*2.2, -most2, most2), Math.Clamp(-v.Y*1.6, -5, 5), 0), air = face.Inv*(d.At.R*d.Air) + new V3((want - v.X)*0.7, -v.Y, 0); a += new V3(air.X, air.Y, 0)*(0.20 + 0.012*air.Len) + trim; if (Cap[1]*Cap[3] > 0 && a.X*Cap[1] < 0) a.X *= tip; // a hand that tilts and slides together never brakes itself
      V3 t = new V3(-Math.Atan(a.Y/Spec.G)*side, Math.Atan(a.X/Spec.G)*on, 0); return t.Len > 44*Deg ? t.Unit*(44*Deg) : t;
    }
    double pace, sink; V3 trim; // trim: what wind and drag still take away, learned slowly
    // Angle with the lift of the cap in the centre: the throttle keeps the height by itself, whatever tilt and speed do to the lift. m/s2 upwards
    double Keep(Drone d, double u) { double on = 1 - Drone.Smooth(0.02, 0.15, Math.Abs(u)); if (fresh || on < 0.01) sink = 0; else sink = Math.Clamp(sink + (u*6 - d.V.Z)*Dt*2.0, -3, 5); return on*Math.Clamp(sink + (u*6 - d.V.Z)*2.8, -5, 7); }
    // shares thrust and torques among the motors; when a motor would need more than it has, all move together so that turning keeps working (air mode)
    void Mix(Drone d, double push, double tx, double ty, double tz) {
      double most = 0.62*(push + 1.0), lo = Spec.Thrust(Spec.IdleDuty, d.Volt), hi = Spec.Thrust(1, d.Volt), k = 1/(4*Spec.Arm), yaw = Math.Clamp(tz/(4*0.0128), -most, most); double min = 1e9, max = -1e9;
      for (int i = 0; i < 4; i++) { V3 h = Spec.Hub[i]; t[i] = tx*k*Math.Sign(h.Y) - ty*k*Math.Sign(h.X) - Spec.Spin[i]*yaw; min = Math.Min(min, t[i]); max = Math.Max(max, t[i]); }
      double span = max - min, room = hi - lo, s = span > room ? room/span : 1; push = Math.Max(lo - min*s, Math.Min(hi - max*s, push)); for (int i = 0; i < 4; i++) Out[i] = Math.Clamp(Spec.Duty(push + t[i]*s, d.Volt), Spec.IdleDuty, 1);
    }
    readonly double[] t = new double[4];
  }
}
