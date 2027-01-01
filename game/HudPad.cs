// The strip at the bottom of the display when an Xbox controller is in use: the two sticks of an FPV transmitter in the usual layout, "mode 2".
// Left: throttle up and down, yaw sideways. Right: pitch up and down, roll sideways. Colours as in HudCap.cs: blue is, amber should be.
namespace Wash {
  using System; using Godot;

  public partial class Hud {
    const float leftX = 10, barX = 80, leftT = 112, rightX = 426, rightT = 498; // edges of the fields and texts
    static readonly string[] leftDoes = { "throttle", "climbs, sinks, turns", "up, down, turns" }, rightDoes = { "flips and rolls", "tilts the drone", "moves; LT and RT look down, up" }, rightAfter = { "let go: stays tilted", "let go: levels", "let go: stops" };
    int Fore { get { return Wanted(3) != 0 ? 3 : 1; } } int Side { get { return Wanted(4) != 0 ? 4 : 0; } } // a lesson in Angle asks for the slide of the cap: that is pitch on the stick
    string AskStick(int a, int b, string plusA, string minusA, string plusB, string minusB) { int u = Wanted(a), v = Wanted(b); if (u == 0 && v == 0) return null; string x = u == 0 ? "" : u > 0 ? plusA : minusA, y = v == 0 ? "" : v > 0 ? plusB : minusB; return u != 0 && v != 0 ? x + ", " + y : x + y + (Math.Abs(u + v) == 1 ? " a little" : ""); }

    void PadStrip(Pen p) {
      int m = (int)st.Mode; string l = AskStick(2, 5, "throttle up", "throttle down", "yaw right", "yaw left"), r = AskStick(Fore, Side, "pitch forward", "pitch back", "roll right", "roll left"); p.Fill(0, 0, StripW, StripH, Ui.Plate); if (st.Watching) p.Fill(0, 0, StripW, 3, Ui.Amber);
      Field(p, leftX, true, true, l != null); Field(p, rightX, true, true, r != null); p.VLine(rightX - 16, T, B, Ui.Line); if (!Loose) p.Fill(barX, T, 14, B, Ui.Track);
      p.Text("THROTTLE AND YAW", leftT, 18, 14, l != null ? Ui.Amber : Ui.Text, -1, true); if (l != null) p.Text(l, leftT, 39, 16, Ui.Amber, -1, true); else p.Text(Lever ? "throttle" : leftDoes[m], leftT, 38, 14, Lever ? Ui.Dim : Ui.Text); if (!Lever) p.Text(Loose ? "let go: stops" : "let go: holds height", leftT, 58, 14, Ui.Dim);
      p.Text(Loose ? "RIGHT STICK" : "PITCH AND ROLL", rightT, 18, 14, r != null ? Ui.Amber : Ui.Text, -1, true); if (r != null) p.Text(r, rightT, 39, 16, Ui.Amber, -1, true); else p.Text(rightDoes[m], rightT, 38, 14, Ui.Text); p.Text(rightAfter[m], rightT, 58, 14, Ui.Dim);
    }
    void PadMarks(Pen p) {
      if (p.C == null) return; Color on = st.Recentre ? Ui.Off : Ui.Accent; if (Wanted(2) != 0 || Wanted(5) != 0) Frame(p, leftX, Goal(5), Goal(2)); if (Wanted(Fore) != 0 || Wanted(Side) != 0) Frame(p, rightX, Goal(Side), Goal(Fore));
      Dot(p, leftX, Cap(5), Cap(2), on); if (Loose) { Dot(p, rightX, Cap(0), Cap(1), on); return; } Dot(p, rightX, Cap(4), Math.Clamp(Cap(3) + Cap(1), -1, 1), on);
      float t = (float)Math.Clamp(double.IsFinite(st.Throttle) ? st.Throttle : 0, 0, 1)*B, hv = T + B - (float)Math.Clamp(double.IsFinite(st.Hover) ? st.Hover : 0, 0, 1)*B; if (t*p.S >= 0.5f) p.Fill(barX, T + B - t, 14, t, Ui.Text); p.Fill(barX - 5, hv - 1.5f, 24, 3, Ui.Dark); p.Fill(barX - 5, hv - 1, 24, 2, Lever ? Hov : Ui.Dim);
    }
    void PadFigures(Pen p) {
      if (!Lever) return; if (Wanted(2) == 0 && Wanted(5) == 0) { float a = p.Width("throttle ", 14) + 3; a += p.Text(num[15].Get(st.Throttle*100, 0, " %"), leftT + a, 38, 14, Ui.Text, -1, Style.Plain); p.Text(", turns", leftT + a, 38, 14, Ui.Text); }
      float b = p.Text(st.Direct ? "stick is throttle, " : st.Hold ? "let go: stays, " : "let go: ", leftT, 58, 14, Ui.Dim); b += p.Text("hover ", leftT + b, 58, 14, Hov); p.Text(num[16].Get(st.Hover*100, 0, " %"), leftT + b, 58, 14, Hov, -1, Style.Plain);
    }
  }
}
