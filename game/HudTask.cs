// What the display shows only in a lesson, in a race or with the free camera, and the arrow at the edge of the picture towards the next gate.
// The middle of the picture stays free; only the countdown stands there, when nobody flies yet.
namespace Wash {
  using System; using System.Collections.Generic; using System.Globalization; using Godot;

  public partial class Hud {
    // ---------- lesson: what to do now, at the top ----------
    void PaintTask(Pen p) {
      var l = Lesson; if (l == null) return; if (st.Watching) p.Call("The teacher's cap", (w - StripW)/2, h - M - StripH - 14, 16, Ui.Amber); float y = M + 10; const float wide = 780; bool done = l.Stage == Stage.Done;
      p.Osd(p.Fit(l.Title, 16, 460, Style.Call) + (l.Parts > 1 ? ", part " + l.Part + " of " + l.Parts : ""), w/2, y, 16, Ui.Text, 0); y += 31; string goal = done ? (l.Passed ? "Passed" : "Not passed") : l.Goal, hint = done ? l.Result : l.Hint; Color ink = !done ? Ui.Text : l.Passed ? Ui.Accent : Ui.Amber;
      if (!string.IsNullOrEmpty(goal)) { var t = p.Wrap(goal, 27, wide, 2, Style.Call); if (t.Length > 1) { t = p.Wrap(goal, 23, wide, 2, Style.Call); y -= 2; foreach (var q in t) { p.Osd(q, w/2, y, 23, ink, 0); y += 27; } } else { p.Osd(t[0], w/2, y, 27, ink, 0); y += 30; } }
      if (!string.IsNullOrEmpty(hint)) foreach (var q in p.Wrap(hint, 18, wide, 2, Style.Call)) { p.Osd(q, w/2, y, 18, done ? Ui.Text : Ui.Amber, 0); y += 23; }
      if (done) return; const float bar = 320; float k = (float)Math.Clamp(double.IsFinite(l.Progress) ? l.Progress : 0, 0, 1), x = w/2 - bar/2; y += 1; p.Fill(x - 2, y - 2, bar + 4, 10, Ui.Edge); p.Fill(x, y, bar, 6, Ui.Track); if (k > 0) p.Fill(x, y, bar*k, 6, Ui.Accent);
    }

    // ---------- race ----------
    readonly Num[] race1 = { new Num(), new Num(), new Num(), new Num(), new Num(), new Num() }; string nth = ""; int nthKey;
    void PaintRace(Pen p) {
      var r = Race; if (r == null || r.Stage == Stage.Count) return; bool done = r.Stage == Stage.Done; int all = r.Rivals.Count + 1, gates = Math.Max(1, r.Of/Math.Max(1, r.Laps)); float x = left + (Fpv ? 0 : PanelW + 8), y = M + 18;
      // left: place, and how far away the others are
      if (all > 1) { if (nthKey != r.Place) { nthKey = r.Place; nth = Ui.Nth(r.Place); } float a = p.Call(nth, x, y, 38, Ui.Text); p.Call("of", x + a + 8, y + 6, 18, Ui.Text); p.Call(race1[0].Get(all, 0), x + a + 28, y + 6, 18, Ui.Text); y += 36; }
      else y -= 4; if (double.IsFinite(r.Gap) && !string.IsNullOrEmpty(r.GapName)) { float a = p.Osd(race1[1].Get(Math.Abs(r.Gap), 2, " s"), x, y, 20, Ui.Text); a += p.Osd(r.Gap > 0 ? "behind" : "ahead of", x + a + 7, y + 1, 16, Ui.Text); p.Osd(p.Fit(r.GapName, 16, 150, Style.Fly), x + a + 13, y + 1, 16, Ui.Text); y += 26; }
      if (double.IsFinite(r.ToBest)) { float a = p.Osd(race1[2].Get(r.ToBest, 2, " s", true), x, y, 20, r.ToBest <= 0 ? Ui.Accent : Ui.Text); p.Osd("to your best", x + a + 7, y + 1, 16, Ui.Text); }
      // middle: lap and gate, below it a missed gate
      y = M + 14; Two(p, "LAP", race1[3].Get(Math.Min(r.Lap, r.Laps), 0), race1[4].Get(r.Laps, 0), w/2, y, 28, 20); y += 31; int g = r.Done >= r.Of ? gates : r.Done%gates + 1; if (!done) Two(p, "gate", race1[5].Get(g, 0), gatesText.Get(gates, 0), w/2, y, 18, 16);
      if (done) { p.Osd(r.Passed ? "FINISH" : "RACE OVER", w/2, y + 8, 34, r.Passed ? Ui.Accent : Ui.Amber, 0); if (!r.Passed) p.Osd(p.Fit(r.Result, 18, 700, Style.Call), w/2, y + 42, 18, Ui.Text, 0); }
      else if (!string.IsNullOrEmpty(r.Goal)) { y += 34; foreach (var q in p.Wrap(r.Goal, 26, 640, 2, Style.Call)) { p.Osd(q, w/2, y, 26, Ui.Amber, 0); y += 30; } }
    }
    void PaintClocks(Pen p) { // right
      if (Game != null) { PaintGameClock(p); return; } var r = Race; if (r == null || r.Stage == Stage.Count) return; bool done = r.Stage == Stage.Done; float y = M + 16; Clock2(p, 0, r.Time, y, 34, Ui.Text); y += 34; if (!done) { p.Osd("lap", right - Clock2(p, 1, r.LapTime, y, 20, Ui.Text) - 8, y + 1, 16, Ui.Text, 1); y += 27; } if (double.IsFinite(r.LastLap) && (r.LapTime < 5 || done)) { bool top = r.LastLap <= r.BestLap && r.Mine.Laps.Count > 1; PairOf(p, top ? "best lap" : "last lap", Ui.Lap(r.LastLap), y, 20, top ? Ui.Accent : Ui.Text); y += 27; }
      if (st.Signal < 0.5) PairOf(p, "signal", num[0].Get(st.Signal*100, 0, " %"), y, 16, weak > 0 ? Ui.Amber : Ui.Text);
    }
    readonly Num gatesText = new Num();
    void Two(Pen p, string word, string a, string b, float x, float y, float big, float small) { // LAP 2 of 3, centred as a whole
      float wo = p.Width(word, small, Style.Fly) + 8, wa = p.Width(a, big, Style.Fly) + 7, wf = p.Width("of", small, Style.Fly) + 7, d = big > small + 4 ? 3 : 0; x -= (wo + wa + wf + p.Width(b, small, Style.Fly))/2; p.Osd(word, x, y + d, small, Ui.Text); p.Osd(a, x + wo, y, big, Ui.Text); p.Osd("of", x + wo + wa, y + d, small, Ui.Text); p.Osd(b, x + wo + wa + wf, y + d, small, Ui.Text); }
    // a running clock in two pieces, so that only strings that have been laid out before are drawn. Returns its width
    static readonly string[] hundredths = Array.ConvertAll(new int[100], _ => ""); readonly long[] secs = { -1, -1 }; readonly string[] minutes = { "", "" };
    float Clock2(Pen p, int i, double t, float y, float px, Color c) {
      long k = double.IsFinite(t) && t > 0 ? (long)Math.Min(t*100 + 1e-6, 35999999) : 0; int f = (int)(k%100); if (hundredths[f] == "") hundredths[f] = f.ToString("00", CultureInfo.InvariantCulture); if (secs[i] != k/100) { secs[i] = k/100; minutes[i] = Ui.Clock(k/100) + "."; }
      float a = p.Osd(hundredths[f], right, y, px, c, 1); return a + p.Osd(minutes[i], right - a, y, px, c, 1); }
    void PairOf(Pen p, string label, string value, float y, float px, Color c) { float a = p.Osd(value, right, y, px, c, 1); p.Osd(label, right - a - 8, y + 1, 16, Ui.Text, 1); }

    // 3 2 1 GO
    int CountNow() { var t = st.Task; if (t == null || t is Lesson && t.Stage != Stage.Count) return 0; return t.Stage == Stage.Count ? Math.Max(1, (int)Math.Ceiling(Math.Min(t.Count, 99))) : t.Stage == Stage.Fly && t.Time < 0.9 ? -1 : 0; }
    void PaintCount(Pen p) {
      int c = CountNow(); var t = st.Task; if (c == 0 || t == null) return; float y = h*0.33f; p.Osd(c < 0 ? "GO" : c.ToString(CultureInfo.InvariantCulture), w/2, y, 130, c < 0 ? Ui.Accent : Ui.Text, 0); if (c < 0) return; var r = t as Race;
      p.Osd(t.Title, w/2, M + 18, 28, Ui.Text, 0); if (r != null) p.Osd((r.Laps == 1 ? "1 lap, " : r.Laps + " laps, ") + r.Of/Math.Max(1, r.Laps) + " gates each, " + Ui.Modes[(int)r.Mode] + (r.Rivals.Count > 0 ? ", " + (r.Rivals.Count + 1) + " drones" : ""), w/2, M + 50, 18, Ui.Text, 0); p.Osd("The drone listens from GO on.", w/2, M + 76, 18, Ui.Text, 0); if (t is Game g) { p.Osd(Menu.Rule(g.Info), w/2, M + 50, 18, Ui.Text, 0); if (!string.IsNullOrEmpty(g.Info.Press)) p.Osd((st.Mouse ? "Space or button 3 in the air: " : "Space in the air: ") + g.Info.Press, w/2, M + 102, 18, Ui.Accent, 0); }
    }

    // ---------- arrow to the next gate or mark, when it is outside the picture ----------
    // Two small panes that are drawn once and then only moved and turned: this has to follow every frame and must cost nothing.
    static readonly Vector2[] dart = { new Vector2(20, 0), new Vector2(-14, -15), new Vector2(-7, 0), new Vector2(-14, 15) }; string aimShown; int aimSide;
    void MoveAim() {
      Vector2 d = new Vector2(Aim.X, -Aim.Y); bool on = d.IsFinite() && d.LengthSquared() > 1e-9f && st.Task != null && st.Task.Stage == Stage.Fly && !st.Crashed; if (aim.Visible != on) aim.Visible = aimWord.Visible = on; if (!on) return; d = d.Normalized();
      float ow = Mathf.Min(w, 2*h), cx = w/2, cy = h*0.54f, rx = ow*0.335f, ry = h*0.27f; if (d.Y < 0 && Math.Abs(d.X)*rx < 340 && !string.IsNullOrEmpty(noteShown)) ry -= 48; aim.Position = new Vector2(cx + d.X*rx, cy + d.Y*ry)*s; aim.Rotation = d.Angle(); aimWord.Position = (new Vector2(cx + d.X*(rx - 34), cy + d.Y*(ry - 34))*s).Round(); // on an oval that keeps clear of the figures around it, and below a note
      int side = Math.Abs(d.X) < 0.5f ? 0 : d.X > 0 ? 1 : -1; if (side != aimSide || AimText != aimShown) { aimSide = side; aimShown = AimText; aimWord.QueueRedraw(); }
    }
    partial class Arrow : Node2D { public float S = 1; public override void _Draw() { var p = new Pen(this, S); var v = new Vector2[4]; for (int i = 0; i < 4; i++) v[i] = dart[i]*p.S; p.C.DrawPolyline(new[] { v[0], v[1], v[2], v[3], v[0] }, Ui.Edge, 6*p.S, true); p.C.DrawColoredPolygon(v, Ui.Accent); } } // not a Control: that is drawn anew whenever it is turned
    void PaintAimWord(Pen p) { p.Call(aimShown, 0, 0, 17, Ui.Text, aimSide); }

    // ---------- free camera: no drone, so no figures of one ----------
    void PaintLoose(Pen p) { float a = p.Osd("FREE CAMERA", left, M + 12, 18, Ui.Text); p.Osd(num[18].Get(st.Reach, 0, " m/s"), left + a + 14, M + 12, 18, Ui.Text); a = p.Osd("height", left, M + 36, 16, Ui.Text); p.Osd(num[19].Get(st.Height, st.Height < 9.95 ? 1 : 0, " m"), left + a + 8, M + 36, 16, Ui.Text); }
  }
}
