// The bar at the bottom of a replay: where in the flight one is, the cameras, the speed. Everything on it can be clicked; it goes away while nobody touches anything.
namespace Wash {
  using System; using System.Collections.Generic; using System.Linq; using Godot;

  public partial class Reel : Control {
    public Film Film; public double When, Speed = 1, Idle; public bool Playing, Pad, Cap, Blank; public Side Side; // what is shown; Idle: seconds since the last touch; Blank: switched off with H
    public string Note = ""; public double NoteLeft;
    public double A, B; public Texture2D Movie; public double Share; public string MovieText = ""; /* A, B: the part that becomes a video; Movie: the picture that is being written just now, null: none */
    public event Action<double> Seek; public event Action Toggle, Keep, Export, Back, Stop; public event Action<int> Faster, Zoomed; public event Action<Side> Choose; public event Action<Vector2> Turned;
    readonly List<(Rect2 R, Action<Vector2> Do)> spots = new List<(Rect2, Action<Vector2>)>(); int held = -1; bool turning; Film ticked; readonly List<(double T, bool Bad)> ticks = new List<(double, bool)>(); const float H = 108;

    public override void _Ready() { Ui.Init(); SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect); MouseFilter = MouseFilterEnum.Stop; Visible = false; }
    public bool Up { get { return !Blank && (!Playing || Idle < 3); } } // is the bar to be seen
    public void Touch() { Idle = 0; } public void Say(string s, double sec = 2) { Note = s; NoteLeft = sec; }
    public void Sync(double dt) { Idle += dt; NoteLeft -= dt; QueueRedraw(); }

    float S { get { return Mathf.Max(0.4f, Mathf.Min(Size.X/1280, Size.Y/720)); } }
    public override void _GuiInput(InputEvent e) {
      if (e is InputEventMouseMotion m) { if (m.Relative.Length() > 0.5f) Touch(); if (Movie != null) return; if (held >= 0 && held < spots.Count) spots[held].Do(m.Position); else if (turning) Turned?.Invoke(m.Relative/Math.Max(1, Size.Y)); return; }
      if (e is not InputEventMouseButton b) return; AcceptEvent(); if (b.Pressed) Touch(); if (b.ButtonIndex is MouseButton.WheelUp or MouseButton.WheelDown) { if (b.Pressed) Zoomed?.Invoke(b.ButtonIndex == MouseButton.WheelUp ? 1 : -1); return; }
      if (b.ButtonIndex != MouseButton.Left) return; if (Movie != null) { if (b.Pressed && spots.Count > 0 && spots[0].R.HasPoint(b.Position)) spots[0].Do(b.Position); return; } if (!b.Pressed) { held = -1; turning = false; return; } if (Up || Idle == 0) for (int i = 0; i < spots.Count; i++) if (spots[i].R.HasPoint(b.Position)) { if (i == 0) held = 0; spots[i].Do(b.Position); return; } if (!Up || b.Position.Y < Size.Y - H*S) turning = true;
    }

    public override void _Draw() {
      if (Film == null) return; float s = S, w = Size.X/s, h = Size.Y/s, y = h - H; var p = new Pen(this, s); spots.Clear(); if (NoteLeft > 0 && !Blank) p.Osd(Note, w/2, Side == Side.Goggles && Movie == null ? 100 : 34, 18, Ui.Text, 0); if (Movie != null) { Making(p, w, h); return; } if (!Up) return;
      p.Fill(0, y, w, H, new Color(Ui.Plate, 0.93f)); float x0 = 40, x1 = w - 40, len = x1 - x0, at = y + 20; double all = Math.Max(0.01, Film.Length); var line = p.Rect(x0, at - 12, len, 24); spots.Add((line, q => Seek?.Invoke(Math.Clamp((q.X - line.Position.X)/line.Size.X, 0, 1)*all)));
      if (ticked != Film) { ticked = Film; ticks.Clear(); foreach (var (t, name) in Film.Sounds()) if (name is "crash" or "splash") ticks.Add((t, true)); else if (name is "gate" or "lap" or "step" or "pop" or "zap" or "photo" or "drop") ticks.Add((t, false)); } // where something happened
      p.Fill(x0, at - 2, len, 4, Ui.Track); if (A > 0.01 || B < all - 0.01) { float a = x0 + (float)(len*A/all), b = x0 + (float)(len*B/all); p.Fill(a, at + 5, b - a, 3, Ui.Amber); p.Fill(a, at - 9, 2, 17, Ui.Amber); p.Fill(b - 2, at - 9, 2, 17, Ui.Amber); } // the part for the video p.Fill(x0, at - 2, (float)(len*When/all), 4, Ui.Accent); foreach (var (t, bad) in ticks) p.Fill(x0 + (float)(len*t/all) - 1, at - (bad ? 8 : 6), 2, bad ? 16 : 12, bad ? Ui.Amber : Ui.Dim); p.Fill(x0 + (float)(len*When/all) - 3, at - 9, 6, 18, Ui.Text);
      float x = x0, r = y + 38; const float bh = 30; Action<string, float, bool, Action> box = (t, wide, on, go) => { var q = p.Rect(x, r, wide, bh); if (on) p.Fill(x, r, wide, bh, Ui.Accent); else { p.Fill(x, r, wide, bh, new Color(1, 1, 1, 0.06f)); p.Box(x, r, wide, bh, Ui.Line); } p.Text(t, x + wide/2, r + bh/2, 15, on ? Ui.Dark : Ui.Text, 0, on); spots.Add((q, _ => go())); x += wide; };
      box(Playing ? "Pause" : "Play", 70, false, () => Toggle?.Invoke()); x += 14; p.Text(Ui.Lap(When), x, r + bh/2, 16, Ui.Text, -1, true); float when = p.Width("0:00.00", 16, Style.Table) + 8; p.Text("of " + Ui.Lap(Film.Length), x + when, r + bh/2, 15, Ui.Dim, -1, Style.Table); x += when + p.Width("of 0:00.00", 15, Style.Table) + 14; box(Speed.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture) + "x", 54, Speed != 1, () => Faster?.Invoke(0)); x += 24;
      float[] wide = { 74, 112, 68, 68, 66, 60, 50 }; for (int i = 0; i < 7; i++) { var side = (Side)i; box(Director.Names[i], wide[i], side == Side, () => Choose?.Invoke(side)); }
      string save = Film.State == Film.Saving ? "Saving" : Film.State == Film.Failed ? "Not saved" : Film.File != "" && Film.N <= Math.Max(Film.Kept, 1) || Film.File != "" && Film.Kept == 0 ? "Saved" : "Save"; float need = 84 + 84 + 64; x = x1 - need; box(save, 78, false, () => Keep?.Invoke()); x += 6; box("Video", 78, false, () => Export?.Invoke()); x += 6; box("Back", 64, false, () => Back?.Invoke());
      bool fly = Side == Side.Free, round = Side == Side.Around; string help = Pad ? (fly ? "Sticks: fly the camera     " : round ? "Sticks: go round, nearer, further     " : "Left stick: through time     ") + "A play, pause     Y camera     D-pad 5 s, speed     X save     B back"
        : (Cap ? (fly ? "Cap: fly the camera     " : round ? "Cap: go round, nearer, further     " : "Slide the cap sideways: through time     ") : fly ? "Arrows, W A S D, Q E: fly the camera     " : round ? "W A S D or mouse: go round     " : "") + "Space play, pause     " + (fly ? "J L" : "Left, right") + " 5 s     " + (fly ? "+ \u2212" : "Up, down") + " speed     C or 1 to 7 camera     I O part for the video     F save     H hide     Esc back"; if (Pad) help = Words.Say(help);
      p.Say(help, x0, y + 89, Math.Min(14, 14*len/Math.Max(1, p.Width(help, 14, Style.Body))), Ui.Dim);
    }
    void Making(Pen p, float w, float h) { // instead of the replay: how far the video is
      DrawRect(new Rect2(Vector2.Zero, Size), new Color(0.045f, 0.052f, 0.05f)); float pw = Math.Min(w - 80, (h - 190)*16/9), ph = pw*9/16, x = (w - pw)/2; p.Text("MAKING THE VIDEO", x, 36, 24, Ui.Text, -1, true); p.Text(MovieText, x + pw, 38, 16, Ui.Dim, 1); DrawTextureRect(Movie, p.Rect(x, 62, pw, ph), false); float y = 62 + ph + 26; p.Fill(x, y, pw, 6, Ui.Track); p.Fill(x, y, (float)(pw*Share), 6, Ui.Accent);
      var q = p.Rect(x, y + 24, 140, 34); p.Box(x, y + 24, 140, 34, Ui.Line); p.Text("Stop", x + 14, y + 41, 16, Ui.Text); spots.Add((q, _ => Stop?.Invoke())); p.Say(Pad ? "B: stop" : "Esc or button 1: stop", x + 156, y + 41, 14, Ui.Dim);
    }
  }
}
