// The settings: what is kept in the file, and the page in two halves.
namespace Wash {
  using System; using System.Collections.Generic; using System.Globalization; using System.IO; using System.Text; using Godot;

  // Plain text file, one key=value per line. Unknown, missing or damaged lines leave the default value.
  public class Settings {
    public Mode Mode = Mode.Angle; public bool Hold, Damage = true, Endless, Mute, Fullscreen, Sticks = true;
    public double MaxRate = 600, CamUp = 25, Fov = 120, MoveSens = 1, TurnSens = 1, LiftSens = 1, DeadZone = 0.06, Curve = 1.6, StickDead = 0.08, StickExpo = 0.6, Volume = 0.7; // Stick: Xbox controller
    public double Cruise = 72; public bool Brake = true, Rivals = true, Ghost = true; public Mode RaceMode = Mode.Acro; public Where Place; public int Model, Paint; // km/h at the full forward slide in Angle; Angle brakes when the cap is let go; show the opponents, the own best run; way of steering chosen last for a race or game; place of the free flight; which drone and which paint
    public int Video = 1, Delay = 20, Wind = 0, Quality = 1;    // Video 0 clean, 1 digital, 2 analog; Delay 0, 20, 40 ms; Wind 0 calm, 1 light, 2 fresh
    public readonly bool[] Invert = new bool[6];                // right, forward, up, tilt, lean, twist

    class Entry { public string Key; public double Lo, Hi, Step; public Func<Settings, double> Get; public Action<Settings, double> Set; } // Step: only whole steps are valid, 0 = any number
    static Entry E(string key, double lo, double hi, double step, Func<Settings, double> get, Action<Settings, double> set) { return new Entry { Key = key, Lo = lo, Hi = hi, Step = step, Get = get, Set = set }; }
    static Entry B(string key, Func<Settings, bool> get, Action<Settings, bool> set) { return E(key, 0, 1, 1, s => get(s) ? 1 : 0, (s, v) => set(s, v > 0.5)); }
    static readonly List<Entry> all = new List<Entry> {
      E("Mode", 0, 2, 1, s => (int)s.Mode, (s, v) => s.Mode = (Mode)(int)v), B("Hold", s => s.Hold, (s, v) => s.Hold = v), E("MaxRate", 200, 1000, 0, s => s.MaxRate, (s, v) => s.MaxRate = v), E("MoveSens", 0.2, 2, 0, s => s.MoveSens, (s, v) => s.MoveSens = v), E("LiftSens", 0.2, 2, 0, s => s.LiftSens, (s, v) => s.LiftSens = v), E("TurnSens", 0.2, 2, 0, s => s.TurnSens, (s, v) => s.TurnSens = v),
      E("DeadZone", 0, 0.3, 0, s => s.DeadZone, (s, v) => s.DeadZone = v), E("Curve", 1, 3, 0, s => s.Curve, (s, v) => s.Curve = v), E("StickDead", 0, 0.3, 0, s => s.StickDead, (s, v) => s.StickDead = v), E("StickExpo", 0, 0.9, 0, s => s.StickExpo, (s, v) => s.StickExpo = v), E("CamUp", 0, 50, 0, s => s.CamUp, (s, v) => s.CamUp = v), E("Fov", 90, 150, 0, s => s.Fov, (s, v) => s.Fov = v), E("Video", 0, 2, 1, s => s.Video, (s, v) => s.Video = (int)v), E("Delay", 0, 40, 20, s => s.Delay, (s, v) => s.Delay = (int)v),
      E("Wind", 0, 2, 1, s => s.Wind, (s, v) => s.Wind = (int)v), B("Damage", s => s.Damage, (s, v) => s.Damage = v), B("Endless", s => s.Endless, (s, v) => s.Endless = v), E("Volume", 0, 1, 0, s => s.Volume, (s, v) => s.Volume = v), B("Mute", s => s.Mute, (s, v) => s.Mute = v), E("Quality", 0, 2, 1, s => s.Quality, (s, v) => s.Quality = (int)v), B("Fullscreen", s => s.Fullscreen, (s, v) => s.Fullscreen = v), B("Sticks", s => s.Sticks, (s, v) => s.Sticks = v),
      E("Cruise", 30, 110, 0, s => s.Cruise, (s, v) => s.Cruise = v), B("Brake", s => s.Brake, (s, v) => s.Brake = v), B("Rivals", s => s.Rivals, (s, v) => s.Rivals = v), B("Ghost", s => s.Ghost, (s, v) => s.Ghost = v), E("RaceMode", 0, 1, 1, s => (int)s.RaceMode, (s, v) => s.RaceMode = (Mode)(int)v), E("Place", 0, 1, 1, s => (int)s.Place, (s, v) => s.Place = (Where)(int)v), E("Model", 0, 999, 1, s => s.Model, (s, v) => s.Model = (int)v), E("Paint", 0, 999, 1, s => s.Paint, (s, v) => s.Paint = (int)v) };
    static Settings() { for (int i = 0; i < 6; i++) { int a = i; all.Add(B("Invert" + (i + 1), s => s.Invert[a], (s, v) => s.Invert[a] = v)); } }

    public static Settings Load(string path) {
      var s = new Settings(); string[] lines; try { lines = File.ReadAllLines(path); } catch (Exception) { return s; } // first start, or not readable
      foreach (var line in lines) {
        int e = line.IndexOf('='); if (e < 1) continue; string k = line.Substring(0, e).Trim(), v = line.Substring(e + 1).Trim().ToLowerInvariant().Replace(',', '.'); double d; var f = all.Find(o => string.Equals(o.Key, k, StringComparison.OrdinalIgnoreCase)); if (f == null) continue; // a comma typed by hand is accepted too
        if (v == "true" || v == "yes" || v == "on") v = "1"; else if (v == "false" || v == "no" || v == "off") v = "0"; if (!double.TryParse(v, NumberStyles.Float, CultureInfo.InvariantCulture, out d)) continue;
        if (d >= f.Lo && d <= f.Hi && (f.Step == 0 || Math.Abs(d/f.Step - Math.Round(d/f.Step)) < 1e-9)) f.Set(s, d); // the game never writes anything else, so such a line is damaged
      }
      s.Fit(); return s;
    }
    public void Fit() { int n = Models.All.Count; if (Model < 0 || Model >= n) Model = Paint = 0; if (n == 0 || Paint < 0 || Paint >= (Models.All[Model].Paints?.Length ?? 0)) Paint = 0; } // the file may come from a version with more drones
    // Written to a second file first, so a crash can't leave half a file. False when the disk refuses.
    public bool Save(string path) {
      var t = new StringBuilder(); foreach (var f in all) t.Append(f.Key).Append('=').Append(f.Get(this).ToString("0.###", CultureInfo.InvariantCulture)).Append("\r\n");
      try { File.WriteAllText(path + ".new", t.ToString()); File.Move(path + ".new", path, true); return true; } catch (Exception) { return false; }
    }
    public void Reset() { var d = new Settings(); foreach (var f in all) if (Array.IndexOf(keep, f.Key) < 0) f.Set(this, f.Get(d)); } static readonly string[] keep = { "Mode", "RaceMode", "Fullscreen", "Place", "Model", "Paint" }; // these are chosen on other pages, so they stay as they are
    // The same for a stick of the Xbox controller, with the two values that FPV pilots know: dead zone and expo (0 a straight line; more makes small motions finer, the full motion stays). The last 3 % count as full, because worn sticks don't get there.
    public double Stick(double v) { double a = Math.Abs(v); a = a <= StickDead ? 0 : Math.Min(1, (a - StickDead)/(0.97 - StickDead)); a *= 1 - StickExpo + StickExpo*a*a; return Math.Sign(v)*a; }
    // deflection of the cap -1..1 to what the drone gets; the settings page draws this curve
    public double Shape(double m, double sens) { double a = Math.Abs(m); a = a <= DeadZone ? 0 : (a - DeadZone)/(1 - DeadZone); return Math.Sign(m)*Math.Min(1, Math.Pow(a, Curve)*sens); }
  }

  public partial class Menu {
    static readonly string[] hands = { "Right", "Forward", "Up", "Tilt", "Lean", "Twist" }, tabs = { "Steering", "Camera, world, races, sound" };
    string help; bool lift, slide, stick, sure; int tab; // help: text of the setting in focus; lift, slide: which sensitivity the curve shows; sure: reset was pressed once; tab: which half of the settings is open
    void SettingsPage(Pen p) {
      var s = Settings; const float a = 40, b = X2, step = 34; float y = 124; int row = 1; help = ""; lift = slide = stick = false; Title(p, "SETTINGS"); Action<int> turn = v => tab = Math.Clamp(v, 0, 1);
      int id0 = Add(p, new Item { Row = 0, Adj = d => turn(tab + d), Ok = () => turn(1 - tab) }, a, 0, 0, 0); Seg(p, id0, a, 74, 286, 32, tabs, tab, turn); if (id0 == focus) help = "Left and right open the two halves of the settings.";
      if (tab == 0) {
        Head(p, "STEERING", a, y + 6, W); y += 40;
        Slider(p, a, y, row++, "Turn rate in Acro", s.MaxRate, 200, 1000, 50, 0, " \u00b0/s", v => s.MaxRate = v, "How fast the drone flips and rolls when the cap or the stick is tilted all the way. Start low."); y += step;
        Slider(p, a, y, row++, "Speed in Angle", s.Cruise, 30, 110, 5, 0, " km/h", v => s.Cruise = v, "How fast the drone flies in Angle when the cap is slid all the way forward. The sticks set the tilt instead."); y += step;
        Choice(p, a, y, row++, "Brake in Angle", onOff, s.Brake ? 1 : 0, v => s.Brake = v == 1, "On: the drone brakes and stops when you let go. Off: it levels and slides on."); y += step;
        Choice(p, a, y, row++, "Throttle when you let go", holds, s.Hold ? 1 : 0, v => s.Hold = v == 1, "Acro and Angle. Goes to hover: the centre of cap or stick carries the drone. Stays: lifting moves the throttle and it stays there."); y += step;
        if (Slider(p, a, y, row++, "Sensitivity, slide", s.MoveSens, 0.2, 2, 0.1, 1, "", v => s.MoveSens = v, "How strongly sliding the cap works: the speed in Angle, and the free camera.")) slide = true; y += step;
        if (Slider(p, a, y, row++, "Sensitivity, lift", s.LiftSens, 0.2, 2, 0.1, 1, "", v => s.LiftSens = v, "How strongly lifting and pushing down changes the throttle or the height.")) lift = true; y += step;
        Slider(p, a, y, row++, "Sensitivity, turn", s.TurnSens, 0.2, 2, 0.1, 1, "", v => s.TurnSens = v, "How strongly the drone and the free camera answer when you tilt, lean and twist the cap."); y += step;
        Slider(p, a, y, row++, "Dead zone", s.DeadZone*100, 0, 30, 1, 0, " %", v => s.DeadZone = v/100, "Small motion that is ignored. Raise it if the drone moves while your hand only rests on the cap."); y += step;
        Slider(p, a, y, row++, "Curve", s.Curve, 1, 3, 0.1, 1, "", v => s.Curve = v, "1.0 is a straight line. A higher value makes small motions finer, the full motion stays the same."); y += step;
        bool any = false; for (int i = 0; i < 6; i++) any |= items.Count + i == focus; Label(p, a, y, any, "Invert");
        for (int i = 0; i < 6; i++) {
          int k = i; float bx = a + 204 + i*62.6f; int id = Add(p, new Item { Row = row, Ok = () => { s.Invert[k] = !s.Invert[k]; Changed(); } }, bx, y - 13, 59, 26); bool on = s.Invert[i], f = id == focus;
          if (on) p.Fill(bx, y - 13, 59, 26, f ? Ui.Accent : chosen); if (f || !on) p.Box(bx, y - 13, 59, 26, f ? Ui.Accent : Ui.Line); p.Text(hands[i], bx + 29.5f, y, 14, on ? Ui.Dark : f ? Ui.Text : Ui.Dim, 0, on); if (f) help = "Reverses this one motion of the cap: " + hands[i].ToLowerInvariant() + ". Enter switches it on and off.";
        }
        row++; Head(p, "FROM THE HAND TO THE DRONE", b, 130, W);
        y = 428; Head(p, "XBOX CONTROLLER", b, y, W); y += 34;
        if (Slider(p, b, y, row++, "Dead zone", s.StickDead*100, 0, 30, 1, 0, " %", v => s.StickDead = v/100, "Small motion of the sticks that is ignored. Raise it if the drone turns while you touch nothing.")) stick = true; y += step;
        if (Slider(p, b, y, row++, "Expo", s.StickExpo*100, 0, 90, 5, 0, " %", v => s.StickExpo = v/100, "0 is a straight line. More makes small motions of the sticks finer, the full motion stays the same. For all four: throttle, yaw, pitch and roll.")) stick = true; Graph(p, b, 160, 230);
      } else {
        Head(p, "CAMERA", a, y + 6, W); y += 40;
        Slider(p, a, y, row++, "Camera tilt", s.CamUp, 0, 50, 5, 0, "\u00b0", v => s.CamUp = v, "How far the camera looks up. A fast drone leans forward, so fast flying needs more. For slow flying 10 to 20."); y += step;
        Slider(p, a, y, row++, "Angle of view", s.Fov, 90, 150, 5, 0, "\u00b0", v => s.Fov = v, "How wide the FPV camera sees. Wide shows more and feels faster, but distances are harder to judge."); y += step;
        Choice(p, a, y, row++, "Video", new[] { "Clean", "Digital", "Analog" }, s.Video, v => s.Video = v, "Clean: perfect picture. Digital: blocks when the signal is weak. Analog: noise and snow, like older goggles."); y += step;
        Choice(p, a, y, row++, "Video delay", new[] { "0 ms", "20 ms", "40 ms" }, s.Delay/20, v => s.Delay = v*20, "How late the picture arrives. Real digital goggles need 20 to 40 ms. 0 is the easiest."); y += step;
        Choice(p, a, y, row++, "Show cap or sticks", onOff, s.Sticks ? 1 : 0, v => s.Sticks = v == 1, "Shows at the bottom of the picture what your hand is doing and what each motion means. In lessons it is always there."); y += step + 16;
        Head(p, "WORLD", a, y, W); y += 34;
        Choice(p, a, y, row++, "Wind", new[] { "Calm", "Light", "Fresh" }, s.Wind, v => s.Wind = v, "Wind pushes the drone away and shakes it near trees. Start with calm air. Races and games are always calm."); y += step;
        Choice(p, a, y, row++, "Damage", onOff, s.Damage ? 1 : 0, v => s.Damage = v == 1, "On: hard hits break propellers. Off: the drone survives everything."); y += step;
        Choice(p, a, y, row++, "Endless battery", onOff, s.Endless ? 1 : 0, v => s.Endless = v == 1, "On: the battery stays full. Off: it lasts a few minutes, as in a real drone.");
        y = 124; Head(p, "RACES", b, y + 6, W); y += 40;
        Choice(p, b, y, row++, "Show the other drones", onOff, s.Rivals ? 1 : 0, v => s.Rivals = v == 1, "On: recorded flights of other pilots race with you. Off: you race against the clock alone, without a place."); y += step;
        Choice(p, b, y, row++, "Show your best run", onOff, s.Ghost ? 1 : 0, v => s.Ghost = v == 1, "On: your own best race flies along as a thin shape of light."); y += step + 16;
        Head(p, "SOUND AND PICTURE", b, y, W); y += 34;
        Slider(p, b, y, row++, "Volume", s.Volume*100, 0, 100, 5, 0, " %", v => s.Volume = v/100, "Volume of the motors, the wind and all other sounds."); y += step;
        Choice(p, b, y, row++, "Mute", onOff, s.Mute ? 1 : 0, v => s.Mute = v == 1, "Switches all sound off. Key M does the same while you fly."); y += step;
        Choice(p, b, y, row++, "Graphics quality", new[] { "Low", "Medium", "High" }, s.Quality, v => s.Quality = v, "Low is for integrated graphics, high for a separate graphics card. If the picture jerks, go lower."); y += step;
        Choice(p, b, y, row++, "Full screen", onOff, s.Fullscreen ? 1 : 0, v => s.Fullscreen = v == 1, "Key F11 does the same at any time.");
      }
      Button(p, a, 648, 140, "Back", row, Return, true); if (focus != items.Count) sure = false; Button(p, a + 152, 648, 200, sure ? "Press again to reset" : "Reset all settings", row, () => { if (sure) { s.Reset(); Changed(); } sure = !sure; });
      if (help == "" && focus < items.Count && items[focus].Row == row) help = focus == items.Count - 1 ? "Puts everything on both pages back to the values of a new game, except full screen." : "Every change works at once and is saved."; p.HLine(a, 602, 1200, Ui.Line); p.Text(p.Fit(help, 16, 1200), a, 622, 16, Ui.Text); p.Text(Words.Say2(pad, keysHelp), 1240, 667, 14, Ui.Dim, 1);
    }
    void Graph(Pen p, float x, float y, float g) { // what dead zone, curve and sensitivity do together
      var s = Settings; double dead = stick ? s.StickDead : s.DeadZone, sens = slide ? s.MoveSens : lift ? s.LiftSens : s.TurnSens; p.Box(x, y, g, g, Ui.Line); for (int i = 1; i < 4; i++) { p.VLine(x + i*g/4, y, g, new Color(1, 1, 1, 0.07f)); p.HLine(x, y + i*g/4, g, new Color(1, 1, 1, 0.07f)); } p.Fill(x, y, (float)dead*g, g, new Color(1, 1, 1, 0.07f));
      if (p.C != null) { var pts = new Vector2[61]; for (int i = 0; i <= 60; i++) pts[i] = p.At(0, 0) + new Vector2(x + i*g/60, y + g - (float)(stick ? s.Stick(i/60.0) : s.Shape(i/60.0, sens))*g)*p.S; p.C.DrawPolyline(pts, Ui.Accent, Mathf.Max(1.5f, 2*p.S), true); }
      float t = x + g + 20, q = p.Para("From left to right: how far you move the " + (stick ? "stick" : "cap") + ". From bottom to top: how much the drone gets.", t, y + 8, W - g - 20, 16, 22, Ui.Text, 9) + 8;
      q = p.Para("The grey strip on the left is the dead zone. A flat line at the top means that moving further changes nothing.", t, q, W - g - 20, 16, 22, Ui.Text, 9) + 8; p.Text("Shown for: " + (stick ? "the sticks of the controller" : slide ? "slide" : lift ? "lift" : "tilt, lean and twist"), t, q, 15, Ui.Accent);
    }
    static void Label(Pen p, float x, float y, bool f, string label) { if (f) { p.Fill(x, y - 16, W + 8, 32, focusFill); p.Fill(x, y - 16, 4, 32, Ui.Accent); } p.Text(label, x + 14, y, 16, Ui.Text); }
    bool Slider(Pen p, float x, float y, int row, string label, double v, double lo, double hi, double step, int dec, string unit, Action<double> set, string text) {
      Action<double> put = q => { q = Math.Clamp(Math.Round(q/step)*step, lo, hi); if (Math.Abs(q - v) > 1e-9) { v = q; set(q); Changed(); } }; const float at = 204, w = 286; // whole steps, so the file stays readable
      int id = Add(p, new Item { Row = row, Adj = d => put(v + d*step), Set = f => put(lo + (hi - lo)*f) }, x + at, y - 14, w, 28); bool on = id == focus; if (on) help = text; Label(p, x, y, on, label); float t = (float)Math.Clamp((v - lo)/(hi - lo), 0, 1);
      p.Fill(x + at, y - 2, w, 4, Ui.Track); p.Fill(x + at, y - 2, w*t, 4, on ? Ui.Accent : Ui.Dim); p.Fill(x + at + t*(w - 6), y - 9, 6, 18, on ? Ui.Accent : Ui.Text); p.Text(Ui.F(v, dec) + unit, x + W - 4, y, 16, Ui.Text, 1); return on;
    }
    void Choice(Pen p, float x, float y, int row, string label, string[] names, int on, Action<int> set, string text) {
      int n = names.Length; Action<int> put = v => { v = Math.Clamp(v, 0, n - 1); if (v != on) { on = v; set(v); Changed(); } }; int id = Add(p, new Item { Row = row, Adj = d => put(on + d), Ok = () => put((on + 1)%n) }, x + 204, y - 13, 0, 0);
      if (id == focus) help = text; Label(p, x, y, id == focus, label); Seg(p, id, x + 204, y - 13, n == 3 ? 122 : 140, 26, names, on, put);
    }
  }
}
