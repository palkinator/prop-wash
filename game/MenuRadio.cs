// The page about RC transmitters: what arrives from it, which channel is which stick and switch, and the calibration. What is done with it is in sim/Radio.cs and MainPad.cs.
namespace Wash {
  using System; using Godot;

  // what Main reads from the transmitter and the page shows
  public class RadioDesk {
    public string Name = "", Key = ""; public bool Here, InUse; public Radio Radio; public Radio.Setup Setup; public readonly double[] Raw = new double[Radio.Axes]; public readonly bool[] Down = new bool[Radio.Buttons]; public Action<Radio> Keep; // Here: one is connected; Radio: how it is laid out, null if nobody knows yet; InUse: it steers
    (bool, string, Radio, Radio.Setup, int) seen; public bool Changed() { var now = (Here, Key, Radio, Setup, Setup == null ? -1 : Setup.Step); if (now.Equals(seen)) return false; seen = now; return true; }
  }

  public partial class Menu {
    public readonly RadioDesk Desk = new RadioDesk();
    void RadioPage(Pen p) {
      var d = Desk; var r = d.Setup != null ? d.Setup.R : d.Radio; const float x = 40, g = 150; float y = 92; if (!d.Here && d.Setup != null) d.Setup = null;
      Head(p, "TRANSMITTER", x, y, W); y += 34; p.Text(p.Fit(d.Here ? d.Name : "None connected", 17, W, true), x, y, 17, d.Here ? Ui.Accent : Ui.Text, -1, true); y += 26;
      p.Para(!d.Here ? "Connect it with a USB cable and switch it on. RadioMaster, Jumper, FrSky, TBS and others with EdgeTX or OpenTX then ask what the port is for: choose \"USB Joystick (HID)\". DJI, FlySky, BetaFPV and receivers with a USB plug work too, after the calibration."
        : d.Radio == null ? "Its channels are not known yet. Calibrate it once, then it steers the drone. It is remembered." : d.Radio.Done ? "Calibrated. Do it again when you change the order of the channels or the switches." : "Works with the usual order of channels: roll, pitch, throttle, yaw. Calibrate it if another stick moves here, and to set the switches.", x, y, W, 15, 20, Ui.Dim, 4); y = 252;
      // both sticks as they arrive, in the layout of "mode 2", and every channel
      for (int k = 0; k < 2; k++) { float a = x + k*(g + 60); p.Box(a, y, g, g, Ui.Line); p.HLine(a, y + g/2, g, faint); p.VLine(a + g/2, y, g, faint); p.Text(k == 0 ? "yaw, throttle" : "roll, pitch", a + g/2, y + g + 16, 14, Ui.Dim, 0); if (d.Here && d.Radio != null && d.Setup == null) { float sx = (float)d.Radio.Stick(2*k, d.Raw), sy = (float)d.Radio.Stick(2*k + 1, d.Raw); p.Fill(a + g/2 + sx*g/2 - 5, y + g/2 - sy*g/2 - 5, 10, 10, Ui.Accent); } }
      y += g + 46; Head(p, "CHANNELS", x, y, W); y += 26; for (int i = 0; i < Radio.Axes; i++) { float a = x + i%2*(W/2 + 8), b = y + i/2*22, w = W/2 - 110; p.Text((i + 1).ToString(), a, b, 14, Ui.Dim); p.Fill(a + 24, b - 3, w, 6, Ui.Track); if (d.Here) { float v = (float)d.Raw[i]; p.Fill(a + 24 + w/2 + Math.Min(0, v)*w/2, b - 3, Math.Abs(v)*w/2, 6, Ui.Accent); p.Fill(a + 24 + w/2, b - 6, 1, 12, Ui.Dim); p.Text(Ui.F(v*100, 0), a + 24 + w + 44, b, 14, Ui.Text, 1); } }
      string lit = ""; if (d.Here) for (int i = 0; i < Radio.Buttons; i++) if (d.Down[i]) lit += (lit == "" ? "" : ", ") + (i + 1); p.Say(lit == "" ? "No button is on." : p.Fit("Buttons that are on: " + lit, 14, W, Style.Body), x, y + 116, 14, Ui.Dim);

      y = 92; if (d.Setup != null) { var s = d.Setup; Head(p, "CALIBRATION, STEP " + Math.Min(Radio.Setup.Steps, s.Step + 1) + " OF " + Radio.Setup.Steps, X2, y, W); p.Para(s.Say, X2, y + 46, W, 24, 32, Ui.Text, 4); p.Fill(X2, 232, W, 6, Ui.Track); p.Fill(X2, 232, W*(float)s.Part, 6, Ui.Accent); p.Say(s.Warn, X2, 258, 15, Ui.Amber);
        if (s.MaySkip) p.Para("Without a switch the key does it: " + new[] { "Space", "Esc", "R", "C", "1, 2, 3" }[s.Step - 6] + ".", X2, 262, W, 15, 20, Ui.Dim, 2); y = 300;
      } else {
        Head(p, "STICKS", X2, y, W); y += 30; foreach (int i in new[] { Radio.Throttle, Radio.Yaw, Radio.Pitch, Radio.Roll }) { p.Text(Radio.Sticks[i], X2, y, 16, Ui.Text); p.Text(r == null ? "\u2013" : "channel " + (r.Axis[i] + 1), X2 + 330, y, 16, r == null ? Ui.Dim : Ui.Text); y += 26; } y += 12;
        Head(p, "SWITCHES", X2, y, W); p.Text("KEY", X2 + 486, y, 14, Ui.Dim, -1, true); y += 30; for (int j = 0; j < Radio.Jobs.Length; j++) { bool on = r != null && d.Here && r.Flipped(j, d.Raw, d.Down); p.Text(Radio.Jobs[j], X2, y, 16, Ui.Text); int w = r == null ? 0 : r.Switch[j]; p.Text(w == 0 ? "\u2013" : Radio.Where(w), X2 + 330, y, 16, w == 0 ? Ui.Dim : on ? Ui.Accent : Ui.Text, -1, on); p.Text(new[] { "Space", "Esc", "R", "C", "1, 2, 3" }[j], X2 + 486, y, 16, Ui.Text); y += 26; } y += 16;
        p.Para("The throttle stick is the throttle: at the bottom the motors are off, at the top they give everything. Put it down before you take off, the motors wait for that. In the lessons in Angle and with the free camera its middle keeps the height. In menus the right stick chooses.", X2, y, W, 15, 20, Ui.Dim, 5);
      }
      int row = 1; Button(p, x, 648, 140, "Back", row, () => { d.Setup = null; Return(); }, true); if (!d.Here) return;
      if (d.Setup == null) Button(p, x + 152, 648, 200, d.Radio != null && d.Radio.Done ? "Calibrate again" : "Calibrate", row, () => d.Setup = new Radio.Setup(d.Key, d.Name), d.Radio == null || !d.Radio.Done); else { Button(p, x + 152, 648, 200, "Stop, change nothing", row, () => d.Setup = null); if (d.Setup.MaySkip) Button(p, x + 364, 648, 200, "No switch for this", row, () => d.Setup?.Skip()); }
    }
  }
}
