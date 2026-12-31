// The drone itself: battery, motors, propellers, air, contacts. One step is a millisecond.
// Nothing is scripted: hover throttle, top speed, flight time, the wobble in its own wash all follow from the numbers in Spec.
namespace Wash {
  using System; using System.Collections.Generic;

  // 5 inch freestyle drone, 6S. The numbers are typical for this class; docs/PHYSICS.md says where they come from.
  public static class Spec {
    public const double Mass = 0.68, G = 9.81, Rho = 1.225;
    public static readonly V3 Inertia = new V3(0.0027, 0.0031, 0.0048);                 // about roll, pitch, yaw
    public const double Arm = 0.080, PropR = 0.0635, PropZ = 0.022, Disc = Math.PI*PropR*PropR; // motors at (+-Arm, +-Arm)
    public static readonly V3[] Hub = { new V3(-Arm, -Arm, PropZ), new V3(Arm, -Arm, PropZ), new V3(-Arm, Arm, PropZ), new V3(Arm, Arm, PropZ) }; // rear right, front right, rear left, front left, like Betaflight
    public static readonly double[] Spin = { 1, -1, -1, 1 };                            // +1: turns anticlockwise seen from above
    // propeller 5.1 x 4.3 x 3: thrust = Lift*w*(w*Pitch - inflow)
    public const double Lift = 1.40e-4, Pitch = 0.0173, Stall = 0.0195, Friction = 5.0e-9, Waste = 1.37, Side = 3.6e-5;
    // Waste: the downwash costs more power than the theory says
    // motor 2207, 1750 KV with speed controller
    public const double Ke = 60/(2*Math.PI*1750), Rm = 0.11, Idle = 1.15, Jr = 7.5e-6, MaxAmp = 55, IdleDuty = 0.055;
    // battery 6S 1300 mAh
    public const int Cells = 6; public const double Capacity = 1.3, Rcell = 0.0042, Rslow = 0.0022, SlowTau = 9;
    public static readonly V3 CdA = new V3(0.0085, 0.0100, 0.0190);                     // drag areas from the front, side, top
    public static double Ocv(double q) { double[] v = { 3.20, 3.55, 3.68, 3.73, 3.77, 3.81, 3.86, 3.93, 4.01, 4.09, 4.19 }; q = Math.Clamp(q, 0, 1)*10; int i = Math.Min(9, (int)q); return v[i] + (v[i+1] - v[i])*(q - i); } // cell voltage at rest

    // thrust and torque of a propeller standing still in still air
    public static double StaticThrust(double w) { double t = 0; for (int i = 0; i < 40; i++) t = 0.5*t + 0.5*Math.Max(0, Lift*w*(w*Pitch - Math.Sqrt(t/(2*Rho*Disc)))); return t; }
    public static double StaticTorque(double w, double t) { return w < 1 ? 0 : t*Waste*Math.Sqrt(t/(2*Rho*Disc))/w + Friction*w*w; }
    const int N = 256; const double WMax = 4600; static readonly double[] tw = Table(); static double[] Table() { var t = new double[N + 1]; for (int i = 0; i <= N; i++) t[i] = StaticThrust(WMax*i/N); return t; }
    public static double SpeedFor(double thrust) { if (thrust <= 0) return 0; int a = 0, b = N; while (b - a > 1) { int m = (a + b)/2; if (tw[m] < thrust) a = m; else b = m; } return WMax*(a + Math.Min(1, (thrust - tw[a])/Math.Max(1e-9, tw[b] - tw[a])))/N; }
    // duty cycle that holds this thrust in still air at the given battery voltage, and the other way round
    public static double Duty(double thrust, double volt) { double w = SpeedFor(thrust); return (Ke*w + Rm*(StaticTorque(w, thrust)/Ke + Idle))/Math.Max(6, volt); }
    public static double Thrust(double duty, double volt) { double a = 0, b = 40; for (int i = 0; i < 22; i++) { double m = (a + b)/2; if (Duty(m, volt) < duty) a = m; else b = m; } return a; }
  }

  public class Drone {
    public const double Dt = 0.001;
    public World W; public Pose At; public V3 V, Om; // position and attitude, speed (world), turn rate (own axes)
    public readonly double[] Rpm = new double[4], Duty = new double[4], Push = new double[4], Prop = { 1, 1, 1, 1 }; // Rpm in rad/s; Prop: 1 whole, 0 gone
    public double Charge = 1, Volt = 25.1, Amp, UsedAh; double slow; readonly double[] amp = new double[4], down = new double[4], shake = new double[4];
    public bool Damage = true, Endless; // Endless: the battery never runs down
    public V3 Acc, Air; public double Dirty; // felt acceleration (own axes), speed against the air (own axes), 0..1 how much the props are in their own wash
    public bool Touching, InLeaves; public double HitSpeed, StrikeSpeed; // since the last look by the game, which clears them
    readonly Random rnd = new Random(11); public double Ground; // height above the ground
    static readonly M3 I = M3.Diag(Spec.Inertia.X, Spec.Inertia.Y, Spec.Inertia.Z), Iinv = M3.Diag(1/Spec.Inertia.X, 1/Spec.Inertia.Y, 1/Spec.Inertia.Z);

    public Drone(World w) { W = w; }
    public const double Stand = 0.020; // height of the centre when it stands on its arms
    public void Place(V3 p, double yaw) { At = new Pose(p, Quat.Axis(V3.UZ, yaw)); V = Om = V3.Zero; Array.Clear(Rpm, 0, 4); Array.Clear(down, 0, 4); Acc = V3.UZ*Spec.G; Touching = InLeaves = false; Dirty = 0; }
    public void Repair() { for (int i = 0; i < 4; i++) Prop[i] = 1; }
    public void NewBattery() { Charge = 1; slow = 0; UsedAh = 0; Volt = Spec.Cells*Spec.Ocv(1); Amp = 0; }
    public double CellVolt { get { return Volt/Spec.Cells; } } public double Speed { get { return V.Len; } } public V3 Up { get { return At.Z; } }

    public void Step(double[] duty) {
      const double dt = Dt; W.Blow(dt); Quat inv = At.R.Inv; Air = inv*(V - W.Wind(At.P)); Ground = At.P.Z - W.Ground(At.P.X, At.P.Y);
      V3 f = V3.Zero, t = V3.Zero; double spin = 0, load = 1.5; Dirty = 0; V3 upW = At.Z; bool nearGround = upW.Z > 0.3 && Ground < 0.7;
      for (int i = 0; i < 4; i++) {
        V3 r = Spec.Hub[i], u = Air + Om.Cross(r); double w = Rpm[i], flat = Math.Sqrt(u.X*u.X + u.Y*u.Y), vi = down[i];
        // ground effect: close to the ground the air can't get away, less downwash, more lift
        double ge = 1; if (nearGround) { V3 h = At*r; double z = Math.Max(0.01, (h.Z - W.Ground(h.X, h.Y))/upW.Z); ge = 1 - 0.5*Math.Exp(-z/0.13); }
        double flow = u.Z + vi*ge, bite = Math.Clamp(w*Spec.Pitch - flow, -Spec.Stall*w*0.6, Spec.Stall*w), blade = Prop[i] > 0 ? 0.25 + 0.75*Prop[i] : 0, thrust = Spec.Lift*w*bite*blade;
        // downwash by momentum theory, with the measured curve where the theory fails: sinking into the own wash (vortex ring)
        double vh = Math.Sqrt(Math.Max(0, thrust)/(2*Spec.Rho*Spec.Disc)), want = 0, dirty = 0;
        if (vh > 0.3) {
          double x = u.Z/vh, mu = flat/vh, still = x >= 0 ? -x/2 + Math.Sqrt(x*x/4 + 1) : x > -2 ? 1 + x*(-1.125 + x*(-1.372 + x*(-1.718 - 0.655*x))) : -x/2 - Math.Sqrt(x*x/4 - 1);
          double slide = 1/Math.Sqrt(mu*mu + Math.Max(0.05, (x + vi/vh)*(x + vi/vh))), b = Smooth(0.3, 1.3, mu); want = vh*(still*(1 - b) + Math.Min(slide, 1.9)*b);
          dirty = Smooth(-0.3, -1.2, x)*(1 - Smooth(-1.3, -2.0, x))*(1 - Smooth(0.5, 1.6, mu));
        }
        want *= 1 + 0.15*dirty; down[i] += (want - vi)*dt/Math.Max(0.003, 0.212*Spec.PropR/Math.Max(1, Math.Abs(vi))); // the air follows almost at once
        shake[i] += -shake[i]*dt/0.018 + Math.Sqrt(2*dt/0.018)*World.Normal(rnd); Dirty += dirty/4; thrust *= 1 + 0.16*dirty*Math.Clamp(shake[i], -2.2, 2.2);
        // motor; switched off it turns freely in the wind
        double q = w < 1 ? 0 : Math.Max(-0.02, Spec.Lift*bite*blade*(flow + vi*(Spec.Waste - 1))) + Spec.Friction*w*w*blade, a = duty[i] <= 0 ? 0 : Math.Clamp((Math.Min(duty[i], 1)*Volt - Spec.Ke*w)/Spec.Rm, -30, Spec.MaxAmp), drive = Spec.Ke*(a - Spec.Idle*Math.Min(1, w/20));
        amp[i] = a; load += Math.Clamp(duty[i], 0, 1)*a; Rpm[i] = Math.Max(0, w + (drive - q)/Spec.Jr*dt); Duty[i] = duty[i]; Push[i] = thrust;
        // on the body: thrust, drag of the turning blades in the side wind, reaction of the motor; a broken prop shakes the frame
        V3 side = new V3(-u.X, -u.Y, 0)*(Spec.Side*w*Prop[i]), p = new V3(side.X, side.Y, thrust); f += p; t += r.Cross(p) + V3.UZ*(-Spec.Spin[i]*drive); spin += Spec.Spin[i]*Spec.Jr*w;
        if (Prop[i] < 1) { phase[i] += w*dt; double k = (1 - Prop[i])*3.2e-7*w*w; f += new V3(Math.Cos(phase[i]), Math.Sin(phase[i]), 0)*k; t += r.Cross(new V3(Math.Cos(phase[i]), Math.Sin(phase[i]), 0)*k); }
      }
      t -= Om.Cross(V3.UZ*spin); // the props are gyroscopes
      double va = Air.Len; f -= new V3(Spec.CdA.X*Air.X, Spec.CdA.Y*Air.Y, Spec.CdA.Z*Air.Z)*(0.5*Spec.Rho*va); t -= Om*(2.0e-5*Om.Len);
      Tangle(ref f, ref t);
      // battery
      Amp = Math.Max(0, load); slow += (Amp*Spec.Rslow*Spec.Cells - slow)*dt/Spec.SlowTau; if (!Endless) { Charge = Math.Max(0, Charge - Amp*dt/3600/Spec.Capacity); UsedAh += Amp*dt/3600; }
      double rest = Spec.Cells*Spec.Ocv(Charge); if (Charge <= 0) rest *= 0.4; Volt += (Math.Max(0, rest - slow - Amp*(Spec.Rcell*Spec.Cells + 0.006)) - Volt)*0.25; // the capacitor on the speed controller smooths it; without that the sum swings from step to step
      // motion
      V3 acc = At.R*f/Spec.Mass, v0 = V; V += (acc - V3.UZ*Spec.G)*dt; Om += Iinv*(t - Om.Cross(I*Om))*dt;
      Contacts(); if (Om.Len > 70) Om *= 70/Om.Len; At.P += V*dt; At.R = (At.R*Quat.Exp(Om*dt)).Unit; Acc = At.R.Inv*((V - v0)/dt + V3.UZ*Spec.G);
    }
    readonly double[] phase = new double[4];
    public static double Smooth(double a, double b, double x) { double t = Math.Clamp((x - a)/(b - a), 0, 1); return t*t*(3 - 2*t); }

    void Tangle(ref V3 f, ref V3 t) {
      InLeaves = false; double thick = 0; foreach (var g in W.GreenAt(At.P)) { double d = (At.P - g.P).Len; if (d < g.R) thick = Math.Max(thick, g.Thick*Math.Min(1, (g.R - d)/0.25)); } if (thick <= 0) return;
      InLeaves = true; V3 v = At.R.Inv*V; f -= v*(Spec.Mass*thick*(1.5 + 0.5*v.Len)); t += new V3(World.Normal(rnd), World.Normal(rnd), World.Normal(rnd))*(0.02*thick*Math.Min(6, v.Len)); t -= Om*(0.004*thick);
      for (int i = 0; i < 4; i++) { Rpm[i] *= 1 - 0.012*thick; if (Damage && rnd.NextDouble() < 0.0006*thick*Math.Min(1, Rpm[i]/1500)) Break(i, 0.25); }
    }
    void Break(int i, double how) { Prop[i] = Math.Max(0, Prop[i] - how); }

    // ---------- contacts: small balls on the frame and the rims of the four propeller discs ----------
    static readonly V3[] ball = { new V3(-Spec.Arm, -Spec.Arm, -0.006), new V3(Spec.Arm, -Spec.Arm, -0.006), new V3(-Spec.Arm, Spec.Arm, -0.006), new V3(Spec.Arm, Spec.Arm, -0.006), new V3(0, 0, 0.004), new V3(0.030, 0, 0.040), new V3(-0.030, 0, 0.040), new V3(0.060, 0, 0.018) };
    static readonly double[] ballR = { 0.014, 0.014, 0.014, 0.014, 0.020, 0.020, 0.020, 0.013 };
    struct Hit { public V3 R, N; public double D, Pn, Pt, V0, Mu; public int Prop; public V3 S; } readonly List<Hit> hits = new List<Hit>(32); readonly List<Solid> close = new List<Solid>(); readonly List<(Mover M, Solid S)> moving = new List<(Mover, Solid)>(); public Mover On; // S: speed of the surface that was hit; On: what drives and is touched right now
    void Contacts() {
      hits.Clear(); Touching = false; bool ground = Ground < 0.25 + 0.5*V.Len*Dt; close.Clear(); V3 q; foreach (var s in W.SolidsAt(At.P)) if (s.Dist(At.P, out q) < 0.22) close.Add(s);
      moving.Clear(); On = null; foreach (var m in W.Movers) if ((m.At.P - At.P).Len2 < (m.Reach + 0.3)*(m.Reach + 0.3)) { V3 l = m.At.Inv*At.P; foreach (var s in m.Parts) if (s.Dist(l, out q) < 0.22) moving.Add((m, s)); } if (!ground && close.Count == 0 && moving.Count == 0) return;
      for (int k = 0; k < 12; k++) {
        bool prop = k >= 8; if (prop && Prop[k-8] <= 0) continue; V3 p = At*(prop ? Spec.Hub[k-8] : ball[k]); double r = prop ? 0 : ballR[k];
        if (ground) { V3 n = W.GroundN(p.X, p.Y); V3 e = prop ? Rim(p, n) : p; double d = (e.Z - W.Ground(e.X, e.Y))*n.Z - r; if (d < 0) Add(e - n*r, n, d, Stuff.Grass, prop ? k - 8 : -1); }
        foreach (var s in close) { V3 n; double d = s.Dist(p, out n); V3 e = p; if (prop) { if (d > Spec.PropR) continue; e = Rim(p, n); d = s.Dist(e, out n); } d -= r; if (d < 0) Add(e - n*r, n, d, s.On, prop ? k - 8 : -1); }
        foreach (var (m, s) in moving) { V3 l = m.At.Inv*p, n; double d = s.Dist(l, out n); n = m.At.R*n; V3 e = p; if (prop) { if (d > Spec.PropR) continue; e = Rim(p, n); d = s.Dist(m.At.Inv*e, out n); n = m.At.R*n; } d -= r; if (d < 0) { V3 c = e - n*r; Add(c, n, d, s.On, prop ? k - 8 : -1, m.Speed(c)); On = m; } }
      }
      if (hits.Count == 0) return; Touching = true;
      for (int pass = 0; pass < 10; pass++) for (int i = 0; i < hits.Count; i++) {
        Hit h = hits[i]; V3 v = V + At.R*Om.Cross(h.R) - h.S; double vn = v.Dot(h.N), bounce = h.V0 < -0.5 ? -h.V0*(h.Prop >= 0 ? 0.15 : 0.32) : 0, j = (bounce - vn)*Eff(h.R, h.N), old = h.Pn; h.Pn = Math.Max(0, old + j); Kick(h.R, h.N*(h.Pn - old));
        v = V + At.R*Om.Cross(h.R) - h.S; V3 vt = v - h.N*v.Dot(h.N); double s = vt.Len; if (s > 1e-6) { V3 d = vt/s; double g = Math.Min(s*Eff(h.R, d), Math.Max(0, h.Mu*h.Pn - h.Pt)); h.Pt += g; Kick(h.R, d*(-g)); } hits[i] = h;
      }
      V3 push = V3.Zero; foreach (var h in hits) {
        push += h.N*Math.Max(0, -h.D - 0.001 - push.Dot(h.N))*0.25; double hard = h.Pn/Spec.Mass; if (h.Prop < 0) { HitSpeed = Math.Max(HitSpeed, hard); continue; }
        int m = h.Prop; double w = Rpm[m]; V3 rim = h.R - Spec.Hub[m], tip = V3.UZ.Cross(rim)*(Spec.Spin[m]*w); Kick(Spec.Hub[m], At.R*tip.Unit*(-Spec.Jr*0.035*w/Spec.PropR)); Rpm[m] = w*0.965; StrikeSpeed = Math.Max(StrikeSpeed, Math.Min(1, w/2500)*(1 + hard)); // the blade claws at what it hits and stalls the motor
        if (Damage && (-h.V0 > 2.2 && w > 500 || -h.V0 > 7)) Break(m, 0.34);
      }
      At.P += push;
    }
    V3 Rim(V3 c, V3 n) { V3 u = At.Z, d = -n + u*n.Dot(u); return d.Len2 < 1e-8 ? c : c + d.Unit*Spec.PropR; }
    void Add(V3 p, V3 n, double d, Stuff on, int prop, V3 s = default) { V3 r = At.R.Inv*(p - At.P); hits.Add(new Hit { R = r, N = n, D = d, Prop = prop, S = s, V0 = (V + At.R*Om.Cross(r) - s).Dot(n), Mu = prop >= 0 ? 0.2 : on == Stuff.Metal ? 0.35 : on == Stuff.Grass || on == Stuff.Straw ? 0.75 : 0.55 }); }
    double Eff(V3 r, V3 n) { V3 b = At.R.Inv*n, a = Iinv*r.Cross(b); return 1/(1/Spec.Mass + b.Dot(a.Cross(r))); }
    void Kick(V3 r, V3 j) { V += j/Spec.Mass; Om += Iinv*r.Cross(At.R.Inv*j); }
  }
}
