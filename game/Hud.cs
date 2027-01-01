// What the pilot reads while flying. In the FPV view it looks like the text a flight controller writes into the goggles; in the other
// two views the same numbers stand on a small plate. Below, in every view: what the cap is doing and what each motion means right now.
// Split into panes that redraw at their own pace: only the horizon and the marks of the cap need every frame.
// This file: the drone itself, warnings, notes. HudTask.cs: lesson, race, free camera, arrow to the next gate. HudGame.cs: games. HudCap.cs: the picture of the cap.
namespace Wash {
  using System; using System.Collections.Generic; using Godot;

  public partial class Hud : Control {
    public double Fov = 120; // horizontal angle of view in the goggles, degrees: Settings.Fov, not the wider angle that is rendered. The horizon goes through the same lens as the picture (Video.Place)
    public Vector2 Aim; public string AimText = ""; // direction on the screen towards the next gate or mark when it is outside the picture, right and up positive, zero = none; and a few words beside the arrow, for example its distance
    public Vector2 Mark; public bool Marked; // seen from the ground: where the drone is in the picture, 0..1; whether it is far enough away to need a frame

    const float M = 14, StripW = 828, StripH = 76, PanelW = 214, PanelH = 256, MidW = 680;
    HudPane horizon, osd, fast, panel, strip, marks, figures, warn, note, task, race, clocks, count, aimWord, loose; Arrow aim; HudState st = new HudState(); Vector2 size; float s = 1, w = 1280, h = 720, left, right; readonly Num[] num = new Num[20];
    bool Fpv { get { return st.Camera == Cam.Fpv; } } bool Loose { get { return st.Mode == Mode.Free; } } Lesson Lesson { get { return st.Task as Lesson; } } Race Race { get { return st.Task as Race; } } // Loose: free camera, there is no drone
    public double Spent { get { double t = own; foreach (var n in GetChildren()) if (n is HudPane p) t += p.Spent; return t; } } double own; // seconds spent since the start, for the performance test

    public override void _Ready() {
      Ui.Init(); MouseFilter = MouseFilterEnum.Ignore; SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect); for (int i = 0; i < num.Length; i++) num[i] = new Num();
      horizon = Add(PaintHorizon, 0); osd = Add(PaintOsd, 0.1); fast = Add(PaintFast, 0.066); panel = Add(PaintPanel, 0.2); strip = Add(PaintStrip, 0); marks = Add(PaintMarks, 0); figures = Add(PaintFigures, 0.1); note = Add(PaintNote, 0); warn = Add(PaintWarn, 0);
      task = Add(PaintTask, 0.1); race = Add(PaintRace, 0.15); clocks = Add(PaintClocks, 0.05); count = Add(PaintCount, 0); AddChild(aim = new Arrow()); aimWord = Add(PaintAimWord, 0); aim.Visible = aimWord.Visible = false; loose = Add(PaintLoose, 0.1); play = Add(PaintGame, 0.1); chain = Add(PaintChain, 0); bonus = Add(PaintBonus, 1e9); chain.Visible = bonus.Visible = false;
      ReadyGoggles(); osd.Age = 0.03; figures.Age = 0.07; // spread the work over different frames
    }
    HudPane Add(Action<Pen> paint, double every) { var p = new HudPane { Paint = paint, Every = every }; AddChild(p); return p; }

    (Cam, bool, Mode, bool, bool, Challenge, bool, bool, bool, int) look; int warnKey = -1, countKey = -1; double cueKey; string noteShown; double wash, weak;
    public void Sync(HudState state, double dt) {
      if (state == null || warn == null) return; long t0 = System.Diagnostics.Stopwatch.GetTimestamp(); st = state;
      Vector2 now = GetViewportRect().Size; var l = (st.Camera, st.Sticks, st.Mode, st.Hold, st.Direct, st.Task, st.Watching, st.Pad, st.Osd, st.Kind); if (now != size || !l.Equals(look)) { size = now; look = l; noteShown = null; Layout(); }
      wash = st.Dirty > 0.3 && !st.Landed ? 0.7 : Math.Max(0, wash - dt); weak = st.OutOfRange ? 0 : st.Signal < 0.3 ? 1 : st.Signal > 0.4 ? 0 : weak; // both hold on a little, so that the words don't flicker
      int key = (st.Crashed ? 1 : 0) | (st.Recentre ? 2 : 0) | (st.OutOfRange ? 4 : 0) | (weak > 0 ? 8 : 0) | (st.Empty ? 16 : 0) | (st.LowBattery ? 32 : 0) | (st.Off ? 64 : 0) | (st.Mouse ? 128 : 0) | (st.Pad ? 1 << 20 : 0) | (st.CanFlip ? 1 << 21 : 0) | (st.Flipping ? 1 << 22 : 0) | (st.Replay ? 1 << 23 : 0) | Math.Clamp(st.Broken, 0, 4) << 8 | (st.Task == null ? 0 : st.Task.Stage == Stage.Done ? 3 : st.Task.Stage == Stage.Count ? 2 : 1) << 12; if (key != warnKey) { warnKey = key; Warnings(); warn.QueueRedraw(); }
      SyncGoggles(dt); SyncGame(dt); bool stands = st.Landed && !st.Replay && !st.Crashed && !st.Off && !st.Recentre && !Loose; string n = !string.IsNullOrEmpty(st.Note) ? st.Note : st.Take && !st.Recentre ? st.Landed ? "Left stick all the way down first, then raise it." : "Move the left stick to the throttle mark to take over." : stands && (st.Task == null || Race != null && st.Task.Stage == Stage.Fly && st.Task.Time > 1.2) ? TakeOff() : ""; if (n != noteShown) { noteShown = n; note.QueueRedraw(); } // how to take off: in a game it stands in the place of the hint, see PaintGame
      int c = CountNow(); if (c != countKey) { countKey = c; count.Visible = c != 0; count.QueueRedraw(); } double cue = 0; if (st.Task != null && Lesson != null) for (int i = 0; i < 6; i++) cue = cue*7 + Wanted(i) + 2; if (cue != cueKey) { cueKey = cue; strip.QueueRedraw(); }
      MoveAim();
      foreach (var p in new ReadOnlySpan<HudPane>(ticking ??= new[] { horizon, osd, fast, fixedText, moving, panel, marks, figures, task, race, clocks, loose, play, chain })) p.Tick(dt);
      own += System.Diagnostics.Stopwatch.GetElapsedTime(t0).TotalSeconds;
    }
    HudPane[] ticking; bool Strip { get { return st.Sticks && !Osd || Lesson != null; } } // in a lesson the picture of the cap says what to do, so it is always there
    string TakeOff() { return st.Direct ? "Raise the left stick past the hover mark to take off." : st.Hold ? (st.Mouse ? "Lift the cap and hold it up until the throttle passes the hover mark." : "Hold Page Up until the throttle passes the hover mark.") : st.Mouse ? "Lift the cap to take off." : "Hold Page Up to take off."; }

    void Layout() {
      s = Mathf.Max(0.4f, Mathf.Min(size.X/1280, size.Y/720)); w = size.X/s; h = size.Y/s; float ow = Mathf.Min(w, 2*h); left = (w - ow)/2 + M + 4; right = (w + ow)/2 - M - 4; // very wide windows: the figures stay in sight
      LayoutGoggles(); foreach (var p in new[] { horizon, osd, fast, fixedText, moving, note, warn, task, race, clocks, count, loose, play }) p.Place(0, 0, w, h, s); PlaceGame(); aim.S = s; aim.QueueRedraw(); aimWord.Place(0, 0, 1, 1, s); panel.Place(M, M, PanelW, PanelH, s); foreach (var p in new[] { strip, marks, figures }) { p.Place((w - StripW)/2, h - M - StripH, StripW, StripH, s); p.Visible = Strip; }
      horizon.Visible = st.Camera != Cam.Chase && !Loose && !Osd; osd.Visible = fast.Visible = Fpv && !Loose && !Osd; panel.Visible = !Fpv && !Loose; loose.Visible = Loose; task.Visible = Lesson != null; race.Visible = Race != null; play.Visible = Game != null; clocks.Visible = Race != null || Game != null; figures.Visible &= !Loose; count.Visible = CountNow() != 0;
    }

    // ---------- FPV: crosshair and artificial horizon ----------
    readonly Vector2[][] sides = { new Vector2[8], new Vector2[8] }; V3 up; double side; // up: the world's "up" seen by the camera, X along its view, Y to the right, Z up; side: how far it is from the line of sight
    // where a direction lands in the picture, pixels from the middle; the lens bends the horizon, so it is drawn as a curve
    Vector2 Spot(V3 d) { double flat = Math.Sqrt(d.Y*d.Y + d.Z*d.Z); if (flat < 1e-9) return Vector2.Zero; double r = Video.Place(Math.Atan2(flat, d.X), Fov)*size.X/2/flat; return new Vector2((float)(d.Y*r), -(float)(d.Z*r)); }
    V3 Along(double t) { return new V3(side*Math.Cos(t), (-up.X*up.Y*Math.Cos(t) + up.Z*Math.Sin(t))/side, (-up.X*up.Z*Math.Cos(t) - up.Y*Math.Sin(t))/side); } // the horizon, t = angle from its point nearest to the middle
    void PaintMark(Pen p) { if (!Marked || Mark.X < 0) return; Vector2 c = (Mark*size).Round(); float a = 17*s, b = 6*s; foreach (int i in new[] { -1, 1 }) foreach (int j in new[] { -1, 1 }) { var q = c + new Vector2(i*a, j*a*0.75f); p.Stroke(q, q - new Vector2(i*b, 0), 1.4f, Ui.Text, true); p.Stroke(q, q - new Vector2(0, j*b), 1.4f, Ui.Text, true); } }
    void PaintHorizon(Pen p) {
      if (!Fpv) { PaintMark(p); return; }
      Vector2 c = (size/2).Round(); float k = s; foreach (var d in cross) p.Stroke(c + d*5*k, c + d*13*k, 1.6f, Ui.Text, true);
      double g = Math.PI/180, th = st.Pitch*g, ph = st.Roll*g, cu = st.CamUp*g, bx = Math.Sin(th), bz = Math.Cos(th)*Math.Cos(ph); up = new V3(bx*Math.Cos(cu) + bz*Math.Sin(cu), -Math.Cos(th)*Math.Sin(ph), bz*Math.Cos(cu) - bx*Math.Sin(cu)); side = Math.Sqrt(up.Y*up.Y + up.Z*up.Z);
      if (!(side > 0.01) || st.Crashed) return; // looking straight up or down: no horizon
      Vector2 at = Spot(Along(0)); double per = k/(Video.Place(0.01, Fov)*50*size.X); // angle of one design unit near the middle
      if (Math.Abs(at.X) < size.X/2 - 60*k && Math.Abs(at.Y) < size.Y/2 - (at.Y > 0 && Strip ? M + StripH + 6 : 40)*k) {
        for (int i = 0; i < 2; i++) { double q = i == 0 ? -per : per; for (int j = 0; j < 7; j++) sides[i][j] = c + Spot(Along(q*(44 + j*106/6.0))); sides[i][7] = c + Spot(Along(q*150) - up*(9*per)); } // the ends point to the ground
        float w = Mathf.Max(1.4f, 1.8f*k); if (p.C != null) { foreach (var l in sides) p.C.DrawPolyline(l, Ui.Edge, w + 2*Mathf.Max(1, k), true); foreach (var l in sides) p.C.DrawPolyline(l, Ui.Text, w, true); }
      } else { Vector2 d = at.Normalized(), e = new Vector2(-d.Y, d.X), q = c + d*0.3f*size.Y; p.Stroke(q - e*10*k - d*8*k, q, 2, Ui.Text, true); p.Stroke(q + e*10*k - d*8*k, q, 2, Ui.Text, true); } // outside the picture: this way to the horizon
    }
    static readonly Vector2[] cross = { Vector2.Left, Vector2.Right, Vector2.Up, Vector2.Down };

    // ---------- FPV: figures ----------
    Color Bat { get { return st.Empty ? Ui.Red : st.LowBattery ? Ui.Amber : Ui.Text; } }
    void PaintOsd(Pen p) {
      float y = M + 12, b = h - M - 62, x = left; bool free = st.Task == null;
      if (Race == null && Game == null) {
        if (st.Watching) { p.Osd("TEACHER", left, y, 26, Ui.Amber); y += 28; } p.Osd(Ui.ModeCaps[(int)st.Mode], left, y, 22, Ui.Text); y += 25; if (st.Hold) { p.Osd("throttle stays", left, y, 16, Ui.Text); y += 22; } if (!st.Mouse && !st.Watching) p.Osd("keyboard", left, y, 16, Ui.Text); y = M + 12;
        p.Osd(Clock(), right, y, 22, Ui.Text, 1); Pair(p, "signal", num[0].Get(st.Signal*100, 0, " %"), y + 25, 16, st.OutOfRange ? Ui.Red : weak > 0 ? Ui.Amber : Ui.Text); p.Osd(st.Muted ? "sound off" : "", right, y + 47, 16, Ui.Text, 1); if (free) Home(p, w/2, y, 20, true);
      }
      if (!free) b += 30; Battery(p, x, b, 34, 16); x += 44; x += p.Osd(num[1].Get(st.CellVolt, 2, " V"), x, b, 24, Bat); p.Osd("cell", x + 6, b + 2, 16, Bat); Pair(p, "throttle", num[5].Get(st.Throttle*100, 0, " %"), b, 24, Ui.Text);
      if (free) { x = left; x += p.Osd(num[2].Get(st.Volt, 1, " V"), x, b + 28, 18, Ui.Text); p.Osd(num[3].Get(st.Amp, 0, " A"), left + 148, b + 28, 18, Ui.Text, 1); p.Osd(num[4].Get(st.UsedMah, 0, " mAh used"), left, b + 52, 18, Ui.Text); }
      p.Osd(num[7].Get(st.Fps, 0, " fps"), right, h - M - 10, 14, Ui.Dim, 1);
    }
    void Pair(Pen p, string label, string value, float y, float px, Color c) { float a = p.Osd(value, right, y, px, c, 1); p.Osd(label, right - a - 8, y + (px > 20 ? 2 : 0), 16, Ui.Text, 1); }
    void PaintFast(Pen p) {
      float x = left + 60, y = h/2; float a = p.Osd(num[8].Get(st.Speed, 0), x, y, 30, Ui.Text); p.Osd("km/h", x + a + 6, y + 4, 16, Ui.Text);
      x = right - 60; p.Osd("m", x, y + 4, 16, Ui.Text, 1); p.Osd(num[9].Get(st.Height, st.Height < 9.95 ? 1 : 0), x - 21, y, 30, Ui.Text, 1); p.Osd(num[10].Get(st.Climb, 1, " m/s", true), x, y + 30, 16, Ui.Text, 1); if (wash > 0) p.Osd("in own wash", x, y + 52, 16, Ui.Amber, 1);
    }
    string clock = ""; long clockKey = -1; string Clock() { double t = st.Task != null ? st.Task.Time : st.Time; long k = (long)Math.Clamp(t, 0, 1e6); if (k != clockKey) { clockKey = k; clock = Ui.Clock(t); } return clock; }
    void Battery(Pen p, float x, float y, float bw, float bh) {
      p.Fill(x - 1.5f, y - bh/2 - 1.5f, bw + 3, bh + 3, Ui.Edge); p.Fill(x + bw, y - 4.5f, 5, 9, Ui.Edge); p.Fill(x + bw, y - 3, 3.5f, 6, Bat); p.Box(x, y - bh/2, bw, bh, Bat); float f = (float)Math.Clamp(st.Charge, 0, 1)*(bw - 6); if (f*p.S >= 0.5f) p.Fill(x + 3, y - bh/2 + 3, f, bh - 6, Bat);
    }
    // arrow to the pad, up = straight ahead; none when the pad is right below
    void Home(Pen p, float x, float y, float px, bool edge) {
      string t = num[11].Get(st.Distance, 0, " m"); float tw = p.Width(t, px, Style.Fly); bool arrow = st.Distance >= 3 && double.IsFinite(st.HomeTurn); p.Text(t, x + (arrow ? 16 : 0), y, px, Ui.Text, 0, Style.Fly, edge); if (!arrow || p.C == null) return;
      float cs = (float)Math.Cos(st.HomeTurn), sn = (float)Math.Sin(st.HomeTurn); Vector2 c = p.At(x - tw/2 - 6, y); for (int i = 0; i < 4; i++) { Vector2 v = arrowShape[i]*p.S; ring[i] = c + new Vector2(v.X*cs - v.Y*sn, v.X*sn + v.Y*cs); } ring[4] = ring[0];
      if (edge) p.C.DrawPolyline(ring, Ui.Edge, 4.5f*p.S, true); Array.Copy(ring, tip, 4); p.C.DrawColoredPolygon(tip, Ui.Text);
    }
    static readonly Vector2[] arrowShape = { new Vector2(0, -12), new Vector2(9, 9), new Vector2(0, 4), new Vector2(-9, 9) }; readonly Vector2[] ring = new Vector2[5], tip = new Vector2[4];

    // ---------- outside views: the same figures on a plate ----------
    void PaintPanel(Pen p) {
      const float r = PanelW - 12; p.Fill(0, 0, PanelW, PanelH, Ui.Plate); p.Text(Ui.ModeCaps[(int)st.Mode], 12, 19, 18, Ui.Text, -1, true); p.Text(st.Watching ? "teacher" : st.Hold ? "throttle stays" : "", r, 20, 14, Ui.Dim, 1); p.HLine(0, 36, PanelW, Ui.Line);
      float y = 54; Row(p, ref y, "Time", Clock(), Ui.Text); Row(p, ref y, "Speed", num[12].Get(st.Speed, 0, " km/h"), Ui.Text); Row(p, ref y, "Height", num[13].Get(st.Height, st.Height < 9.95 ? 1 : 0, " m"), Ui.Text); Row(p, ref y, "Climb", num[14].Get(st.Climb, 1, " m/s", true), Ui.Text);
      if (st.Camera == Cam.Ground) Row(p, ref y, "To the pad", num[11].Get(st.Distance, 0, " m"), Ui.Text); else { p.Text("To the pad", 12, y, 15, Ui.Dim); Home(p, r - p.Width(num[11].Get(st.Distance, 0, " m"), 15, Style.Fly)/2 - (st.Distance >= 3 ? 16 : 0), y, 15, false); y += 21; } // from the ground an arrow relative to the nose means nothing
      Row(p, ref y, "Throttle", num[5].Get(st.Throttle*100, 0, " %"), Ui.Text); Row(p, ref y, "Current", num[3].Get(st.Amp, 0, " A"), Ui.Text); Row(p, ref y, "Cell", num[1].Get(st.CellVolt, 2, " V"), Bat); Row(p, ref y, "Used", num[17].Get(st.UsedMah, 0, " mAh"), Bat);
      p.Text(!st.Mouse ? "keyboard" : wash > 0 ? "" : st.Muted ? "sound off" : "", 12, y, 14, Ui.Dim); if (wash > 0) p.Text("in own wash", 12, y, 14, Ui.Amber); p.Text(num[7].Get(st.Fps, 0, " fps"), r, y, 14, Ui.Dim, 1, Style.Fly);
    }
    static void Row(Pen p, ref float y, string label, string value, Color c) { p.Text(label, 12, y, 15, Ui.Dim); p.Text(value, PanelW - 12, y, 15, c, 1, Style.Fly); y += 21; }

    // ---------- warnings and notes ----------
    readonly List<(string Text, Color C, string Hint, string Hint2)> list = new List<(string, Color, string, string)>();
    void Warnings() {
      string air = st.Mouse ? "Space or button 3" : "Space", pad = st.Mouse ? "R or button 4" : "R", back = Race != null ? ": the race from the start" : Game != null ? ": the game from the start" : Lesson != null ? ": the lesson from the start" : ": back to the pad"; list.Clear(); if (st.Replay) { if (st.Crashed) list.Add((st.Flipping ? "TURTLE MODE" : "CRASHED", st.Flipping ? Ui.Amber : Ui.Red, null, null)); else if (st.Off) list.Add(("MOTORS OFF", Ui.Amber, null, null)); else if (st.Empty || st.LowBattery) list.Add((st.Empty ? "LAND NOW" : "LOW BATTERY", st.Empty ? Ui.Red : Ui.Amber, null, null)); return; } if (st.Task != null && st.Task.Stage == Stage.Done) return; bool fly = st.Task == null || st.Task.Stage == Stage.Fly && !st.Watching;
      if (st.Crashed && fly && st.Flipping) list.Add(("TURTLE MODE", Ui.Amber, "Two motors run backwards. Keep the cap tilted until it falls over.", null));
      else if (st.Crashed && fly && st.CanFlip) list.Add(("CRASHED", Ui.Red, "Tilt the cap to any side: turn it over, turtle mode", air + (st.Task == null ? ": back in the air here     " : ": back in the air     ") + pad + back));
      else if (st.Crashed) list.Add(("CRASHED", Ui.Red, !fly ? pad + back : air + (st.Task == null ? ": back in the air here" : ": back in the air, the clock goes on"), !fly ? null : pad + back + (st.Task == null ? " with a new battery" : "")));
      else {
        if (st.Recentre) list.Add((st.Mouse ? "LET GO OF THE CAP" : "RELEASE THE KEYS", Ui.Amber, (Loose ? "The camera" : "The drone") + (st.Mouse ? " waits until the cap is back in the middle." : " waits until no key is pressed."), null));
        if (Loose) return; if (st.OutOfRange) list.Add(("SIGNAL LOST", Ui.Red, pad + back, null)); else if (weak > 0) list.Add(("WEAK SIGNAL", Ui.Amber, st.Task == null ? "Turn back towards the pad." : "Turn back, the pad is too far away.", null));
        if (st.Empty) list.Add(("LAND NOW", Ui.Red, "The battery is almost empty.", null)); else if (st.LowBattery) list.Add(("LOW BATTERY", Ui.Amber, null, null));
        if (st.Off && !st.OutOfRange) list.Add(("MOTORS OFF", Ui.Amber, fly ? air + ": back in the air" + (st.Task == null ? " here" : "") : pad + back, null));
        if (st.Broken > 0) list.Add(("PROP DAMAGED", Ui.Amber, st.Broken + " of 4", null));
      }
      if (list.Count > 3) list.RemoveRange(3, list.Count - 3);
    }
    void PaintWarn(Pen p) {
      float y = h*(st.Task == null ? 0.19f : 0.29f), big = Fpv ? 26 : 22; if (Fpv) { y = h/2 - 34; foreach (var a in list) y -= big + 10 + (a.Hint != null ? 22 : 0) + (a.Hint2 != null ? 22 : 0); } // in the goggles just above the crosshair: there is mostly sky, below it lies the way
      foreach (var a in list) { if (!Osd) p.Osd(a.Text, w/2, y, big, a.C, 0); else if (blinkOn) Put(p, a.Text, cols/2f, y/ch - 0.5f, 0); y += big; if (a.Hint != null) { p.Osd(a.Hint, w/2, y, 17, Ui.Text, 0); y += 22; } if (a.Hint2 != null) { p.Osd(a.Hint2, w/2, y, 17, Ui.Text, 0); y += 22; } y += 10; }
    }
    void PaintNote(Pen p) { float y = Game != null ? 184 : st.Task != null ? 168 : Loose ? 30 : Osd ? 3.6f*ch : Fpv ? 72 : 30; foreach (var l in p.Wrap(noteShown, 18, MidW, 2, Style.Call)) { p.Osd(l, w/2, y, 18, Ui.Text, 0); y += 24; } }
  }
}
