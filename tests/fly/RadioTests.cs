// The calibration of an RC transmitter, with transmitters of several makes: other orders of channels, reversed axes, short travel, drifting middles, switches on axes and on buttons.
namespace Wash {
  using System; using System.Linq;
  public static partial class Tests {
    // a transmitter: on which axis each stick is (yaw, throttle, roll, pitch), which way it runs, how far it goes, where its middle is
    class Maker_ { public int[] Axis; public double[] Way = { 1, 1, 1, 1 }, Mid = new double[4]; public double Reach = 1; public readonly double[] S = { 0, -1, 0, 0 }, Extra = new double[Radio.Axes]; public readonly bool[] Down = new bool[Radio.Buttons]; public Random R = new Random(5);
      public double[] Raw() { var a = (double[])Extra.Clone(); for (int i = 0; i < 4; i++) a[Axis[i]] = Math.Clamp((Mid[i] + S[i]*(Reach - Math.Abs(Mid[i])))*Way[i] + (R.NextDouble() - 0.5)*0.004, -1, 1); return a; } }
    static void Hold(Radio.Setup s, Maker_ m, double sec) { for (double t = 0; t < sec; t += 0.016) s.Feed(m.Raw(), m.Down, 0.016); }
    static void Go(Radio.Setup s, Maker_ m, int i, double to, double sec = 0.3) { double from = m.S[i]; for (double t = 0; t < sec; t += 0.016) { m.S[i] = from + (to - from)*t/sec; s.Feed(m.Raw(), m.Down, 0.016); } m.S[i] = to; }
    static void RadioTest(Check c) {
      var makers = new (string, Maker_)[] { ("roll, pitch, throttle, yaw", new Maker_ { Axis = new[] { 3, 2, 0, 1 } }), ("throttle, roll, pitch, yaw", new Maker_ { Axis = new[] { 3, 0, 1, 2 } }), ("pitch and throttle reversed, 80 % travel", new Maker_ { Axis = new[] { 5, 1, 3, 4 }, Way = new double[] { 1, -1, 1, -1 }, Reach = 0.8 }), ("drifting middles", new Maker_ { Axis = new[] { 0, 1, 2, 3 }, Mid = new[] { 0.06, 0, -0.08, 0.05 } }) };
      foreach (var (name, m) in makers) {
        var s = new Radio.Setup("1234:5678:Test", "Test"); Hold(s, m, 1); c.Is(name + ": waits for the sticks", s.Step == 0);
        for (double t = 0; t < 3; t += 0.016) { double a = t*Math.PI*2; m.S[0] = Math.Clamp(1.5*Math.Cos(a), -1, 1); m.S[1] = Math.Clamp(1.5*Math.Sin(a), -1, 1); m.S[2] = Math.Clamp(1.5*Math.Sin(a), -1, 1); m.S[3] = Math.Clamp(1.5*Math.Cos(a), -1, 1); s.Feed(m.Raw(), m.Down, 0.016); }
        m.S[0] = m.S[2] = m.S[3] = 0; m.S[1] = 0.3; Hold(s, m, 1.2); Hold(s, m, 2.5); c.Is("  throttle not down: waits and says so", s.Step == 1 && s.Warn.Contains("throttle")); Go(s, m, 1, -1); Hold(s, m, 1.2); c.Is("  at rest", s.Step == 2);
        m.S[0] = 0.2; Go(s, m, 1, 1); Hold(s, m, 0.5); c.Is("  throttle found", s.Step == 3); Hold(s, m, 0.5); c.Is("  waits until it is down again", s.Step == 3); m.S[0] = 0; Go(s, m, 1, -1); Hold(s, m, 0.2);
        Go(s, m, 0, 1); Hold(s, m, 0.5); Go(s, m, 0, 0); Hold(s, m, 0.2); Go(s, m, 3, 1); Hold(s, m, 0.5); Go(s, m, 3, 0); Hold(s, m, 0.2); Go(s, m, 2, 1); Hold(s, m, 0.5); Go(s, m, 2, 0); c.Is("  all four sticks, step " + s.Step, s.Step == 6);
        int free = Enumerable.Range(0, Radio.Axes).First(a => !m.Axis.Contains(a)); Hold(s, m, 0.5); m.Down[7] = true; Hold(s, m, 0.3); m.Down[7] = false; Hold(s, m, 0.5); m.Extra[free] = 1; Hold(s, m, 0.3); Hold(s, m, 0.5); s.Skip(); m.Down[3] = true; Hold(s, m, 0.6); s.Skip(); s.Skip(); c.Is("  over, step " + s.Step, s.Over && s.R.Done);
        m.Down[3] = false; m.Extra[free] = 0; var r = Radio.Parse(s.R.Line()); c.Is("  the line in the file gives the same again", r != null && r.Line() == s.R.Line() && r.Name == "Test"); if (r == null) continue;
        c.Is("  order of the channels " + string.Join(" ", r.Axis.Select(a => a + 1)), r.Axis.SequenceEqual(m.Axis)); double worst = 0; foreach (var v in new[] { -1, -0.5, 0, 0.5, 1 }) { for (int i = 0; i < 4; i++) m.S[i] = v; var raw = m.Raw(); for (int i = 0; i < 4; i++) worst = Math.Max(worst, Math.Abs(r.Stick(i, raw) - v)); } c.In("  sticks arrive as they are", worst, 0, 0.04);
        c.Is("  button 8 puts the drone back into the air", r.Switch[0] == Radio.Axes + 8 && !r.Flipped(0, m.Raw(), m.Down)); m.Down[7] = true; c.Is("  and counts when it is pressed", r.Flipped(0, m.Raw(), m.Down)); m.Down[7] = false; c.Is("  a switch on an axis is the menu", r.Switch[1] == free + 1 && !r.Flipped(1, m.Raw(), m.Down)); m.Extra[free] = 1; c.Is("  and counts when it is flipped", r.Flipped(1, m.Raw(), m.Down)); m.Extra[free] = 0;
        c.Is("  a button that was pressed between two steps is not taken for the next", r.Switch[2] == 0 && r.Switch[3] == 0 && r.Switch[4] == 0 || r.Switch[3] == Radio.Axes + 4);
      }
      c.Is("damaged lines give nothing", new[] { null, "", "x|1", "1234:5678:T|0,-1,0,1|0,-1,0,1|2,-1,0,1|3,-1,0,1|0,0,0|0,0,0|0,0,0|0,0,0|0,0,0", "1234:5678:T|0,-1,0,1|1,-1,0,1|2,-1,0,1|77,-1,0,1|0,0,0|0,0,0|0,0,0|0,0,0|0,0,0", "1234:5678:T|0,-1,0,NaN|1,-1,0,1|2,-1,0,1|3,-1,0,1|0,0,0|0,0,0|0,0,0|0,0,0|0,0,0" }.All(l => Radio.Parse(l) == null));
      c.Is("RadioMaster with EdgeTX is known", Radio.Usual(0x1209, 0x4F54, "Radiomaster TX16S Joystick")); c.Is("the 3D mouse is none", Radio.Never(0xBEEF, 0x046D, "0xbeef/0x046d") && Radio.Never(0x256F, 1, "") && Radio.Never(1, 1, "3Dconnexion KMJ Emulator"));
    }
  }
}
