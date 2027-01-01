// The picture of the cap at the bottom of the display. Four instruments, drawn the way the hand moves: a field for sliding, one for
// tilting, a dial for twisting, a slot for lifting. Blue: what the cap does now. Amber: what a lesson asks for; the hand brings the blue mark into the amber frame.
namespace Wash {
  using System; using System.Collections.Generic; using Godot;

  public partial class Hud {
    const float slideX = 10, tiltX = 190, twistX = 420, liftX = 598, B = 60, T = 8; // left edges; size and top of the fields
    static readonly string[][] does = { // slide, tilt and lean, twist, lift: what happens, and what when the cap is let go. Must agree with Fc.Step and FreeCam.Step
      new[] { null, "flips and rolls", "turns", "throttle" }, new[] { "sets the speed", "tilts the drone", "turns", "climbs, sinks" }, new[] { "moves", "looks up, down, tips", "turns", "up, down" } };
    static readonly string[][] after = { new[] { null, "let go: stays tilted", "let go: stops", null }, new[] { "let go: slows", "let go: levels", "let go: stops", "let go: holds height" }, new[] { "let go: stops", "let go: stops", "let go: stops", "let go: stops" } };
    static readonly string[] names = { "SLIDE", "TILT AND LEAN", "TWIST", "LIFT" }; static readonly float[] textX = { slideX + B + 10, tiltX + B + 10, twistX + B + 14, liftX + 66 };
    bool Lever { get { return st.Mode == Mode.Acro || st.Hold && st.Mode != Mode.Free; } } // the lift of the cap is the throttle; otherwise the controller keeps the height
    // what the lesson wants from one motion of the cap: -2 much, -1 a little, 0 nothing, 1, 2
    int Wanted(int i) { double v = st.Task is Lesson l && l.Stage != Stage.Done ? l.Cue[i] : 0; return !(Math.Abs(v) > 0.02) ? 0 : (Math.Abs(v) > 0.55 ? 2 : 1)*Math.Sign(v); }
    static readonly string[,] ask = { { "left", "right" }, { "back", "forward" }, { "push down", "lift" }, { "tilt back", "tilt forward" }, { "lean left", "lean right" }, { "left", "right" } };
    string Ask(int i) { // the wish in words, for instrument i
      int a = i == 0 ? 1 : i == 1 ? 3 : i == 2 ? 5 : 2, b = i == 0 ? 0 : i == 1 ? 4 : -1, u = Wanted(a), v = b < 0 ? 0 : Wanted(b); if (u == 0 && v == 0) return null; if (u != 0 && v != 0) return i == 1 ? ask[a, u > 0 ? 1 : 0] + ", " + (v > 0 ? "right" : "left") : ask[a, u > 0 ? 1 : 0] + ", " + ask[b, v > 0 ? 1 : 0];
      int one = u != 0 ? a : b, k = u != 0 ? u : v; return ask[one, k > 0 ? 1 : 0] + (Math.Abs(k) == 1 && (i == 1 || i == 3) ? " a little" : ""); }

    void PaintStrip(Pen p) {
      if (st.Pad) { PadStrip(p); return; }
      int m = (int)st.Mode; bool free = Loose; p.Fill(0, 0, StripW, StripH, Ui.Plate); if (st.Watching) p.Fill(0, 0, StripW, 3, Ui.Amber);
      for (int i = 0; i < 4; i++) {
        string a = Ask(i); bool on = does[m][i] != null, want = a != null; float x = textX[i]; if (i < 2) Field(p, i == 0 ? slideX : tiltX, on && (i == 1 || free), on, want);
        else if (i == 2) { if (p.C != null) { Vector2 c = Dial(p); p.C.DrawArc(c, 32*p.S, Mathf.DegToRad(-150), Mathf.DegToRad(-30), 24, want ? Ui.Amber : Ui.Dim, Mathf.Max(1.2f, (want ? 2 : 1.2f)*p.S), true); for (int k = -1; k <= 1; k++) { var d = Vector2.Up.Rotated(k*Mathf.Pi/3); p.Stroke(c + d*28*p.S, c + d*36*p.S, 1.2f, Ui.Dim); } } }
        else { p.Fill(liftX, T, 14, B, Ui.Track); if (want) p.Box(liftX - 2, T - 2, 18, B + 4, Ui.Amber); p.HLine(liftX - 3, T + B/2, 20, Ui.Dim); }
        p.Text(names[i], x, 18, 14, want ? Ui.Amber : on ? Ui.Text : Ui.Off, -1, Style.Head);
        if (want) p.Text(a, x, 39, 16, Ui.Amber, -1, true); else p.Text(on ? does[m][i] : "not used", x, 38, 14, !on ? Ui.Off : i == 3 && Lever ? Ui.Dim : Ui.Text);
        if (on && !(i == 3 && Lever)) p.Text(after[m][i], x, 58, 14, Ui.Dim); if (i > 0) p.VLine((i == 1 ? tiltX : i == 2 ? twistX : liftX) - 12, T, B, Ui.Line);
      }
    }
    static void Field(Pen p, float x, bool across, bool along, bool want) { p.Fill(x, T, B, B, new Color(0, 0, 0, 0.22f)); p.Box(x, T, B, B, want ? Ui.Amber : across || along ? Ui.Off : Ui.Line); p.HLine(x + 5, T + B/2, B - 10, across ? Ui.Dim : Ui.Line); p.VLine(x + B/2, T + 5, B - 10, along ? Ui.Dim : Ui.Line); }
    static Vector2 Dial(Pen p) { return p.At(twistX + B/2 + 2, T + B - 14); }
    double Cap(int i) { double v = st.Cap[i]; return double.IsFinite(v) ? Math.Clamp(v, -1, 1) : 0; }
    // where the amber frame stands: a small wish is drawn at least this far from the middle, so that its side can be seen
    double Goal(int i) { int k = Wanted(i); if (k == 0) return 0; double v = Math.Clamp(st.Task.Cue[i], -1, 1); return Math.Sign(v)*Math.Max(Math.Abs(v), 0.36); }
    void PaintMarks(Pen p) {
      if (st.Pad) { PadMarks(p); return; } if (p.C == null) return; Color on = st.Recentre ? Ui.Off : Ui.Accent; bool acro = st.Mode == Mode.Acro, lean = Math.Abs(Cap(3)) > 0.2 || Math.Abs(Cap(4)) > 0.2; // in Angle a tilted cap counts instead of the slide
      if (Wanted(0) != 0 || Wanted(1) != 0) Frame(p, slideX, Goal(0), Goal(1)); if (Wanted(3) != 0 || Wanted(4) != 0) Frame(p, tiltX, Goal(4), Goal(3)); Vector2 c = Dial(p);
      if (Wanted(5) != 0) { var g = Vector2.Up.Rotated((float)Goal(5)*Mathf.Pi/3); Vector2 q = c + g*32*p.S; p.Stroke(c + g*12*p.S, q, 2, new Color(Ui.Amber, 0.6f)); Ring(p, q, 7); } if (Wanted(2) != 0) { float gy = T + B/2 - (float)Goal(2)*(B/2 - 4); for (float k = 0; k < 2; k++) p.Box(liftX - 4 - k, gy - 6 - k, 22 + 2*k, 12 + 2*k, Ui.Amber); }
      if (Loose) Dot(p, slideX, Cap(0), Cap(1), on); else Dot(p, slideX, 0, Cap(1), acro || lean ? Ui.Off : on); Dot(p, tiltX, Cap(4), Cap(3), on);
      Vector2 d = Vector2.Up.Rotated((float)Cap(5)*Mathf.Pi/3); p.Stroke(c, c + d*30*p.S, 3, on); p.C.DrawRect(new Rect2(c - new Vector2(3, 3)*p.S, new Vector2(6, 6)*p.S), on);
      float y = T + B/2 - (float)Cap(2)*(B/2 - 3); p.Fill(liftX, Math.Min(y, T + B/2), 14, Math.Abs(y - T - B/2), new Color(on, 0.45f)); p.Fill(liftX - 1, y - 3, 16, 6, on); if (Loose) return;
      // throttle: filled up to where it is now, the line across is where the drone neither climbs nor sinks
      const float gx = liftX + 28; float t = (float)Math.Clamp(double.IsFinite(st.Throttle) ? st.Throttle : 0, 0, 1)*B, hv = T + B - (float)Math.Clamp(double.IsFinite(st.Hover) ? st.Hover : 0, 0, 1)*B; p.Fill(gx, T, 14, B, Ui.Track); if (t*p.S >= 0.5f) p.Fill(gx, T + B - t, 14, t, Ui.Text);
      p.Fill(gx - 5, hv - 1.5f, 24, 3, Ui.Dark); p.Fill(gx - 5, hv - 1, 24, 2, Lever ? Hov : Ui.Dim);
    }
    Color Hov { get { return Lesson != null ? Ui.Dim : Ui.Amber; } } // in a lesson amber means: do this
    static void Dot(Pen p, float x, double r, double f, Color c) { Vector2 m = p.At(x + B/2, T + B/2), q = m + new Vector2((float)r, -(float)f)*(B/2 - 5)*p.S; if (m.DistanceTo(q) > 1) p.Stroke(m, q, 2, new Color(c, c.A*0.6f)); float e = 4*p.S; p.C.DrawRect(new Rect2(q - new Vector2(e, e), new Vector2(2*e, 2*e)), c); }
    static void Frame(Pen p, float x, double r, double f) { Ring(p, p.At(x + B/2, T + B/2) + new Vector2((float)r, -(float)f)*(B/2 - 7)*p.S, 7.5f); }
    static void Ring(Pen p, Vector2 q, float half) { float e = half*p.S; p.C.DrawRect(new Rect2(q - new Vector2(e, e), new Vector2(2*e, 2*e)), Ui.Amber, false, Mathf.Max(1.5f, 2*p.S)); }
    void PaintFigures(Pen p) {
      if (st.Pad) { PadFigures(p); return; } if (!Lever) return; float x = textX[3]; if (Wanted(2) == 0) p.Text(num[15].Get(st.Throttle*100, 0, " %"), x + p.Width("throttle ", 14) + 3, 38, 14, Ui.Text, -1, Style.Plain); float a = p.Text(st.Hold ? "let go: stays, " : "let go: ", x, 58, 14, Ui.Dim); p.Text(num[16].Get(st.Hover*100, 0, " %"), x + a + p.Text("hover ", x + a, 58, 14, Hov), 58, 14, Hov, -1, Style.Plain);
    }
  }
}
