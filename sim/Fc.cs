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
    public double Lever = double.NaN;                     // throttle stick of a transmitter, 0 bottom .. 1 top: its place is the throttle, in every way of steering. NaN: there is none, the lift of the cap counts
    public bool Waiting { get { return !double.IsNaN(Lever) && !taken && !Crashed && !Off; } } public void Loosen() { taken = false; levered = double.NaN; } // the stick counts only once it has been at the bottom (on the ground) or at the throttle that is set now (in the air), so nothing jumps after a start, a pause or a crash
    bool taken, poised; /* put into the air and not taken over yet: it hovers */ double levered = double.NaN; bool Set { get { return Hold || !double.IsNaN(Lever); } } // Set: Level is the throttle itself
    public double Level;                                  // throttle 0..1 as shown on the screen; in Hold it is the setting itself
    public bool Landed = true, Crashed, Off;
    public bool CanFlip, Flipping;                        // turtle mode: allowed at all (the player flies, there is signal, no water); two motors are turning it over right now
    public V3 Want;                                       // wanted turn rates (rad/s)
    V3 sum, last, dRate, wantLast, g1, g2, d1; double slowT, boost, surge; readonly Random noise = new Random(3); double calm, lying, heap, contact; V3 drift; const double Deg = Math.PI/180, Dt = Drone.Dt;

    public void Reset(double yaw = 0) { sum = last = dRate = wantLast = Want = V3.Zero; heap = contact = 0; drift = V3.Zero; calm = lying = pace = sink = 0; fresh = first = true; Loosen(); poised = false; Level = 0; Landed = true; Crashed = Off = Flipping = free = false; stand = 0; Array.Clear(Out, 0, 4); }
    public void Airborne() { Reset(); Landed = false; Level = Hover; poised = true; } // put into the air by the game
    public void Switch(Mode m) { if (m == Mode) return; Mode = m; fresh = true; if (Hold) Level = Landed ? 0 : Hover; }
    bool fresh = true; public double Hover = 0.25;        // throttle that carries the drone right now

    static double ToThrottle(double duty) { return (duty - Spec.IdleDuty)/(1 - Spec.IdleDuty); }
    public static double Yaw(Quat q) { return 2*Math.Atan2(q.Z, q.W); } // heading that stays sensible at any tilt

    public void Step(Drone d) {
      double weight = d.B.Mass*Spec.G/4, u = Cap[2]; Quat inv = d.At.R.Inv; Hover = ToThrottle(Spec.Duty(weight, d.Volt, d.B)); double upright = d.Up.Z;
      // on the ground, in a heap, or flying?
      bool still = d.Touching && (d.On == null ? d.V : d.V - d.On.Speed(d.At.P)).Len < 0.6 && d.Om.Len < 3; lying = still && upright < 0.5 || still && Off ? lying + Dt : 0; if (lying > 0.7) Crashed = Off = true;
      // with the motors running a drone on its back or side rattles and never lies quite still: it is a crash too when it does not get away from the place. So is one that stands upright but has lost a propeller: it can't take off any more
      contact = d.Touching ? 0 : contact + Dt; drift += (d.On == null ? d.V : d.V - d.On.Speed(d.At.P))*Dt; bool gone = d.Prop[0] <= 0 || d.Prop[1] <= 0 || d.Prop[2] <= 0 || d.Prop[3] <= 0; if (upright > 0.5 && !gone || contact > 0.25 || drift.Len > 0.3) { heap = 0; drift = V3.Zero; } else if ((heap += Dt) > 1.2) Crashed = Off = true;
      if (double.IsNaN(Lever)) Loosen(); else { if (!taken && !Crashed && !Off) taken = Landed ? Lever < 0.05 : Math.Abs(Lever - Level) < 0.03 || (Lever - Level)*(levered - Level) < 0; levered = Lever; if (taken) poised = false; if (taken && !Off) Level = Lever; else if (poised) Level = Hover; else if (Landed) Level = 0; }
      if (Hold && !Off && double.IsNaN(Lever)) Level = Math.Clamp(Level + u*Dt*0.9, 0, 1);
      if (Crashed && CanFlip && !gone) { if (Turtle(d, still, upright)) return; } else Flipping = free = false;
      if (Off) { Array.Clear(Out, 0, 4); Level = Hold ? Level : 0; Want = V3.Zero; return; }
      if (Landed) {
        if (Set ? Level > Hover*0.95 : u > 0.12) { Landed = false; fresh = true; sum = V3.Zero; calm = 0; }
        else { for (int i = 0; i < 4; i++) Out[i] = Spec.IdleDuty + (double.IsNaN(Lever) ? 0 : (1 - Spec.IdleDuty)*Level); if (!Set) Level = 0; Want = V3.Zero; last = inv*V3.Zero; return; }
      } else { bool low = Level < Hover*0.97; calm = still && upright > 0.8 && low ? calm + Dt : 0; if (calm > 0.35) { Landed = true; if (Hold) Level = 0; return; } }

      double push; // wanted thrust per motor
      if (Mode == Mode.Acro) { Want = new V3(Cap[4]*MaxRate, Cap[3]*MaxRate, -Cap[5]*MaxYaw)*Deg; push = Throttle(d, u, weight, 1); }
      else {
        double yaw = Yaw(d.At.R), turn = -Cap[5]*240*Deg; Quat face = Quat.Axis(V3.UZ, yaw); V3 lean = new V3(Cap[4], Cap[3], 0)*(MaxTilt*Deg) + Pace(d, face);
        if (lean.Len > MaxTilt*Deg) lean = lean.Unit*(MaxTilt*Deg); push = Throttle(d, u, weight, double.IsNaN(Lever) ? Math.Clamp(1 + 3*upright, 0.1, 1)/Math.Max(0.5, upright) : 1); if (!Set && upright > 0.3) { push = Math.Clamp(push + Keep(d, u)*d.B.Mass/4/Math.Max(0.5, upright), 0.15*weight, Spec.Thrust(1, d.Volt, d.B)); Level = Math.Clamp(ToThrottle(Spec.Duty(push, d.Volt, d.B)), 0, 1); }
        V3 err = (inv*face*Quat.Exp(lean)).Unit.Log; Want = new V3(err.X, err.Y, 0)*7.5; if (Want.Len > 9) Want = Want.Unit*9; Want += inv*V3.UZ*turn;
      }

      // Turn rates, built like Betaflight 4.5: P and I on the error, D on the measured rate, and a kick with the stick (feed forward). The sensor is a little noisy, so what it says
      // passes two filters, and D two more: that costs one to three thousandths of a second, and it is why a real drone can't hold itself perfectly still in dirty air.
      double thr = Math.Clamp(ToThrottle(Spec.Duty(Math.Max(0, push), d.Volt, d.B)), 0, 1), rpm = (d.Rpm[0] + d.Rpm[1] + d.Rpm[2] + d.Rpm[3])/10000, grain = Noise*(0.3 + 0.7*rpm)*Deg; V3 om = d.Om + new V3(World.Normal(noise), World.Normal(noise), World.Normal(noise))*grain;
      if (fresh) { g1 = g2 = d.Om; slowT = thr; boost = surge = 0; d1 = V3.Zero; } double hz = 250 + 250*Math.Min(1, thr*(1 - thr)*0.5 + thr); g1 += (om - g1)*(1 - Math.Exp(-2*Math.PI*hz*Dt)); g2 += (g1 - g2)*(1 - Math.Exp(-2*Math.PI*500*Dt)); om = g2;
      if (fresh) { last = om; wantLast = Want; dRate = V3.Zero; fresh = false; }
      V3 e = Want - om, raw = (om - last)/Dt, ff = (Want - wantLast)/Dt; last = om; wantLast = Want; d1 += (raw - d1)*(1 - Math.Exp(-2*Math.PI*(75 + 75*Math.Min(1, 1.5*thr))*Dt)); dRate += (d1 - dRate)*(1 - Math.Exp(-2*Math.PI*150*Dt)); ffs += (ff - ffs)*(1 - Math.Exp(-2*Math.PI*25*Dt));
      double relax = 1/(1 + ffs.Len*0.05); if (!d.Touching) sum += new V3(e.X, e.Y, Math.Abs(e.Z) > 1.2 ? 0 : e.Z)*(Dt*relax); sum = new V3(Math.Clamp(sum.X, -0.6, 0.6), Math.Clamp(sum.Y, -0.6, 0.6), Math.Clamp(sum.Z, -1.5, 1.5));
      // much throttle turns the propellers faster, then they answer more strongly, so D gives way (TPA); a quick change of throttle strengthens P and I for a moment (anti-gravity) and is itself sharpened a little (throttle boost)
      double jump = Math.Abs(thr - slowT); slowT += (thr - slowT)*(1 - Math.Exp(-2*Math.PI*5*Dt)); surge += (jump - surge)*(1 - Math.Exp(-2*Math.PI*8*Dt)); double tpa = 1 - 0.65*Math.Clamp((thr - 0.35)/0.65, 0, 1), kp = KP*(1 + 0.6*Math.Min(1, surge*3))*(1 - 0.25*Math.Clamp((thr - 0.35)/0.65, 0, 1)), kd = KD*tpa;
      double ax = kp*e.X + 260*(1 + 2*surge)*sum.X - kd*dRate.X + 0.55*ffs.X, ay = kp*e.Y + 260*(1 + 2*surge)*sum.Y - kd*dRate.Y + 0.55*ffs.Y, az = 34*e.Z + 60*sum.Z + 0.25*ffs.Z;
      // Falling flat and fast without throttle, the air drives the propellers and more duty on one pair hardly turns the drone. A controller that fights a drift of three degrees per second there
      // winds up to its limit, spins up that pair and brakes the fall by a fifth. So a slow drift is left alone; what the pilot turns, and stopping it, gets the full strength.
      if (push < 0.3*weight && Math.Abs(Want.Z) < 5*Deg) { double leave = Math.Clamp((-d.Air.Z - 10)/3, 0, 1)*Math.Clamp((Slack - Math.Abs(e.Z)/Deg)/8, 0, 1); if (leave > 0) { sum = new V3(sum.X, sum.Y, sum.Z*(1 - 8*Dt*leave)); az *= 1 - leave; } }
      Mix(d, push, ax*d.B.Inertia.X, ay*d.B.Inertia.Y, az*d.B.Inertia.Z);
    }
    // Turtle mode, the "flip over after crash" of Betaflight. After a crash the cap has to come back to the middle once; tilting it then makes the two motors on that side turn backwards. They
    // push the drone the way it would turn in the air, over the opposite arms and back onto its feet. Like in the newer versions the motors stop as soon as it tips over by itself, and slow
    // down when it turns too fast. On its feet and still it is ready again, exactly as after a landing. A lost propeller can't be helped this way.
    bool free; double stand, wasUp; bool Turtle(Drone d, bool still, double upright) {
      double tilt = Math.Min(1, Math.Sqrt(Cap[3]*Cap[3] + Cap[4]*Cap[4])), rate = (upright - wasUp)/Dt; wasUp = upright; Array.Clear(Out, 0, 4); Level = 0; Want = V3.Zero; if (tilt < 0.10) free = true; stand = still && upright > 0.75 ? stand + Dt : 0;
      if (stand > 0.35) { double h = Hover; Reset(); Hover = h; return true; } double turn = (d.Om.X*Cap[4] + d.Om.Y*Cap[3])/Math.Max(0.1, tilt); Flipping = free && tilt > FlipAt && upright < 0.7 && !(rate > 1 && upright + 0.12*rate > 0.2); if (!Flipping) return true;
      double p = (0.52 + 0.23*(tilt - FlipAt)/(1 - FlipAt))*Math.Clamp(1.3 - turn/9, 0, 1); for (int i = 0; i < 4; i++) { V3 h = Spec.Hub[i]; double m = (Cap[3]*Math.Sign(h.X) - Cap[4]*Math.Sign(h.Y))/tilt; Out[i] = m > 0.25 ? -Math.Min(0.85, p*m) : 0; } return true;
    }
    public const double FlipAt = 0.22;                    // how far the cap must be tilted

    V3 ffs; public static double Slack = 20, KP = 78, KD = 0.95, Noise = 5;

    // The motors lift eleven times the weight, so the first half of the way up has to be gentle; the full push is still full throttle.
    public static double Soft(double u) { return u*(0.3 + 0.7*u); } public static double Unsoft(double t) { return (-0.3 + Math.Sqrt(0.09 + 2.8*Math.Max(0, t)))/1.4; }
    // the cap's lift as throttle; level = thrust correction for the tilt (Angle), 1 in Acro
    double Throttle(Drone d, double u, double weight, double level) {
      double t = Set ? Level : u >= 0 ? Hover + (1 - Hover)*Soft(u) : Hover*(1 + u); if (!Set) Level = t;
      return Math.Min(Spec.Thrust(Spec.IdleDuty + (1 - Spec.IdleDuty)*t, d.Volt, d.B)*level, Spec.Thrust(1, d.Volt, d.B));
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
    // The mixer adds duty, not thrust, like a real one: with the propellers turning slowly the same command moves the drone less, so it feels softer without throttle and crisper with it.
    void Mix(Drone d, double push, double tx, double ty, double tz) {
      double k = d.B.Slope/(4*Spec.Arm), mid = Spec.Duty(push, d.Volt, d.B), yaw = tz/(4*0.0128)*d.B.Slope, most = 0.62*(push + 1)*d.B.Slope, min = 1e9, max = -1e9; yaw = Math.Clamp(yaw, -most, most);
      for (int i = 0; i < 4; i++) { V3 h = Spec.Hub[i]; t[i] = tx*k*Math.Sign(h.Y) - ty*k*Math.Sign(h.X) - Spec.Spin[i]*yaw; min = Math.Min(min, t[i]); max = Math.Max(max, t[i]); }
      double span = max - min, room = 1 - Spec.IdleDuty, s = span > room ? room/span : 1; boost += (mid - boost)*(1 - Math.Exp(-2*Math.PI*15*Dt)); if (first) { boost = mid; first = false; } mid += 0.5*(mid - boost); mid = Math.Max(Spec.IdleDuty - min*s, Math.Min(1 - max*s, mid)); for (int i = 0; i < 4; i++) Out[i] = Math.Clamp(mid + t[i]*s, Spec.IdleDuty, 1);
    }
    bool first = true;
    readonly double[] t = new double[4];
  }
}
