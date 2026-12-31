// The throttle stick of a transmitter: its place is the throttle.
namespace Wash {
  using System; using System.Linq;

  public static partial class Tests {
    static void Lever(Check c) {
      foreach (var m in new[] { Mode.Acro, Mode.Angle }) {
        var d = New(Drone.Stand); var f = new Fc { Mode = m, Lever = 0.5 }; f.Reset(); Run(d, f, 1); c.Is(m + ": in the middle after a start: nothing happens", f.Landed && f.Waiting && f.Level == 0); f.Lever = 0; Run(d, f, 0.1); c.Is("  taken over at the bottom", !f.Waiting && f.Landed);
        f.Lever = 0.1; Run(d, f, 1); c.Is("  below hover it stays on the ground, motors faster", f.Landed && d.Rpm.Min() > 300); f.Lever = f.Hover + 0.1; Run(d, f, 1); c.Is("  above it flies", !f.Landed && d.Ground > 0.5); foreach (double t in new[] { 0.0, 0.5, 1.0, 0.2 }) { f.Lever = t; Run(d, f, 0.02); c.In("  throttle at " + t, f.Level, t, t); }
        f.Loosen(); f.Lever = 0.6; Run(d, f, 0.05); c.In("  let go in a pause: it stays", f.Level, 0.2, 0.2); f.Lever = 0.15; Run(d, f, 0.01); c.In("  taken over in passing", f.Level, 0.15, 0.15);
      }
      { var d = New(20); var f = new Fc { Mode = Mode.Acro, Lever = 0.5 }; f.Airborne(); Spin(d, 0.25); Run(d, f, 1); c.In("put into the air, stick in the middle: hovers, climb", d.V.Z, -1, 1, "m/s"); }
    }
  }
}
