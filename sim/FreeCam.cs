// The free camera: the cap is the camera itself. All six motions work in the camera's own axes, there is no gravity and nothing breaks.
// It moves the drone's pose, so the view, the radio and the gates work as usual, but the motors stand still and the drone is not drawn.
namespace Wash {
  using System;

  public class FreeCam {
    public static readonly double[] Speeds = { 4, 12, 35 }; public int Gear = 1;       // m/s at the full push of the cap
    public double Turn = 110; V3 slide, spin; bool level; const double R = 0.30, Ceiling = 160;
    public bool Levelling { get { return level; } }
    public void Reset() { slide = spin = V3.Zero; level = false; }
    public void Level() { level = true; }                                               // turns the horizon straight and keeps the direction of view

    public void Step(Drone d, double[] cap, double dt) {
      if (Math.Abs(cap[4]) > 0.05) level = false; double k = 1 - Math.Exp(-dt/0.10), top = Speeds[Gear]; V3 way = new V3(cap[1], -cap[0], cap[2]); if (way.Len > 1) way = way.Unit;
      slide += (way*top - slide)*k; V3 turn = new V3(cap[4], cap[3], -cap[5])*(Turn*Math.PI/180); if (level) { V3 up = d.At.R.Inv*V3.UZ; double flat = Math.Sqrt(up.Y*up.Y + up.Z*up.Z), roll = Math.Atan2(up.Y, up.Z); if (flat < 0.05 || Math.Abs(roll) < 0.002 && Math.Abs(spin.X) < 0.01) level = false; else turn.X = Math.Clamp(-roll*6, -4, 4); }
      spin += (turn - spin)*(1 - Math.Exp(-dt/0.07)); d.At.R = (d.At.R*Quat.Exp(spin*dt)).Unit; V3 v = d.At.R*slide, p = d.At.P + v*dt; double g = d.W.Ground(p.X, p.Y); if (p.Z < g + R) p.Z = g + R; if (p.Z > g + Ceiling) p.Z = g + Ceiling;
      foreach (var s in d.W.SolidsAt(p)) { V3 n; double q = s.Dist(p, out n); if (q < R) p += n*(R - q); } double far = Math.Sqrt(p.X*p.X + p.Y*p.Y), Edge = d.W is Place pl ? pl.Edge : 370; if (far > Edge) { p.X *= Edge/far; p.Y *= Edge/far; } // slides along whatever is in the way
      d.V = (p - d.At.P)/dt; d.At.P = p; d.Om = spin; d.Air = V3.Zero; d.Ground = p.Z - g; d.Dirty = 0; d.Touching = d.InLeaves = false; for (int i = 0; i < 4; i++) d.Rpm[i] = d.Push[i] = 0;
    }
  }
}
