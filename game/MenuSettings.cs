// The settings: what is kept in the file, and the page in three parts.
namespace Wash {
  using System; using System.Collections.Generic; using System.Globalization; using System.IO; using System.Text; using System.Threading.Tasks; using Godot;

  // Plain text file, one key=value per line. Unknown, missing or damaged lines leave the default value.
  public class Settings {
    public Mode Mode = Mode.Angle; public bool Hold, Damage = true, Endless, Mute, Fullscreen, Sticks = true;
    public double MaxRate = 600, CamUp = 25, Fov = 120, MoveSens = 1, TurnSens = 1, LiftSens = 1, DeadZone = 0.06, Curve = 1.6, StickDead = 0.08, StickExpo = 0.6, RadioDead = 0.02, RadioExpo = 0.6, Volume = 0.7; // Stick: Xbox controller; Radio: RC transmitter
    public double Power = 1, Weight = 680, YawRate = 360, Tilt = 55, TwistSens = 1, PadLift = 1, PadTilt = 1, PadYaw = 1; public bool PadFull; /* the place of the left stick is the throttle, as on a transmitter */ // motors against the standard drone; grams; deg/s for the twist in Acro; most tilt in Angle in degrees; sensitivity of the twist of the cap and of the sticks
    public double Cruise = 72; public bool Brake = true, Rivals = true, Ghost = true; public Mode RaceMode = Mode.Acro; public Where Place; public int Start; public int Model, Paint; // km/h at the full forward slide in Angle; Angle brakes when the cap is let go; show the opponents, the own best run; way of steering chosen last for a race or game; place of the free flight, Mill: in the city it begins in the foundry; which drone and which paint
    public int Osd; public double Screen = 54; public bool Worn = true; // the display of real goggles: 0 in the headset, 1 always, 2 never; width of the screen in the headset, degrees; it goes with the head
    public int Video = 1, Delay = 20, Wind = 0, Quality = 1;    // Video 0 clean, 1 digital, 2 analog; Delay 0, 20, 40 ms; Wind 0 calm, 1 light, 2 fresh
    public readonly bool[] Invert = new bool[6];                // right, forward, up, tilt, lean, twist

    class Entry { public string Key; public double Lo, Hi, Step; public Func<Settings, double> Get; public Action<Settings, double> Set; } // Step: only whole steps are valid, 0 = any number
    static Entry E(string key, double lo, double hi, double step, Func<Settings, double> get, Action<Settings, double> set) { return new Entry { Key = key, Lo = lo, Hi = hi, Step = step, Get = get, Set = set }; }
    static Entry B(string key, Func<Settings, bool> get, Action<Settings, bool> set) { return E(key, 0, 1, 1, s => get(s) ? 1 : 0, (s, v) => set(s, v > 0.5)); }
    static readonly List<Entry> all = new List<Entry> {
      E("Mode", 0, 2, 1, s => (int)s.Mode, (s, v) => s.Mode = (Mode)(int)v), B("Hold", s => s.Hold, (s, v) => s.Hold = v), E("MaxRate", 200, 1000, 0, s => s.MaxRate, (s, v) => s.MaxRate = v), E("MoveSens", 0.2, 2, 0, s => s.MoveSens, (s, v) => s.MoveSens = v), E("LiftSens", 0.2, 2, 0, s => s.LiftSens, (s, v) => s.LiftSens = v), E("TurnSens", 0.2, 2, 0, s => s.TurnSens, (s, v) => s.TurnSens = v),
      E("DeadZone", 0, 0.3, 0, s => s.DeadZone, (s, v) => s.DeadZone = v), E("Curve", 1, 3, 0, s => s.Curve, (s, v) => s.Curve = v), E("StickDead", 0, 0.3, 0, s => s.StickDead, (s, v) => s.StickDead = v), E("StickExpo", 0, 0.9, 0, s => s.StickExpo, (s, v) => s.StickExpo = v), E("RadioDead", 0, 0.3, 0, s => s.RadioDead, (s, v) => s.RadioDead = v), E("RadioExpo", 0, 0.9, 0, s => s.RadioExpo, (s, v) => s.RadioExpo = v), E("CamUp", 0, 50, 0, s => s.CamUp, (s, v) => s.CamUp = v), E("Fov", 90, 150, 0, s => s.Fov, (s, v) => s.Fov = v), E("Video", 0, 2, 1, s => s.Video, (s, v) => s.Video = (int)v), E("Delay", 0, 40, 20, s => s.Delay, (s, v) => s.Delay = (int)v),
      E("Wind", 0, 2, 1, s => s.Wind, (s, v) => s.Wind = (int)v), B("Damage", s => s.Damage, (s, v) => s.Damage = v), B("Endless", s => s.Endless, (s, v) => s.Endless = v), E("Volume", 0, 1, 0, s => s.Volume, (s, v) => s.Volume = v), B("Mute", s => s.Mute, (s, v) => s.Mute = v), E("Quality", 0, 2, 1, s => s.Quality, (s, v) => s.Quality = (int)v), B("Fullscreen", s => s.Fullscreen, (s, v) => s.Fullscreen = v), B("Sticks", s => s.Sticks, (s, v) => s.Sticks = v),
      E("Power", 0.4, 1.5, 0, s => s.Power, (s, v) => s.Power = v), E("Weight", 450, 1200, 0, s => s.Weight, (s, v) => s.Weight = v), E("YawRate", 100, 700, 0, s => s.YawRate, (s, v) => s.YawRate = v), E("Tilt", 25, 60, 0, s => s.Tilt, (s, v) => s.Tilt = v), E("TwistSens", 0.2, 2, 0, s => s.TwistSens, (s, v) => s.TwistSens = v),
      E("Osd", 0, 2, 1, s => s.Osd, (s, v) => s.Osd = (int)v), E("Screen", 36, 90, 0, s => s.Screen, (s, v) => s.Screen = v), B("Worn", s => s.Worn, (s, v) => s.Worn = v), B("PadFull", s => s.PadFull, (s, v) => s.PadFull = v), E("PadLift", 0.2, 2, 0, s => s.PadLift, (s, v) => s.PadLift = v), E("PadTilt", 0.2, 2, 0, s => s.PadTilt, (s, v) => s.PadTilt = v), E("PadYaw", 0.2, 2, 0, s => s.PadYaw, (s, v) => s.PadYaw = v),
      E("Cruise", 30, 110, 0, s => s.Cruise, (s, v) => s.Cruise = v), B("Brake", s => s.Brake, (s, v) => s.Brake = v), B("Mill", s => s.Start == 1, (s, v) => s.Start = v ? 1 : 0), E("Start", 0, City.Starts.Length - 1, 1, s => s.Start, (s, v) => s.Start = (int)v) /* in the city: which of City.Starts; "Mill" is how version 1.3 knew the foundry */, B("Rivals", s => s.Rivals, (s, v) => s.Rivals = v), B("Ghost", s => s.Ghost, (s, v) => s.Ghost = v), E("RaceMode", 0, 1, 1, s => (int)s.RaceMode, (s, v) => s.RaceMode = (Mode)(int)v), E("Place", 0, 1, 1, s => (int)s.Place, (s, v) => s.Place = (Where)(int)v), E("Model", 0, 999, 1, s => s.Model, (s, v) => s.Model = (int)v), E("Paint", 0, 999, 1, s => s.Paint, (s, v) => s.Paint = (int)v) };
    static Settings() { for (int i = 0; i < 6; i++) { int a = i; all.Add(B("Invert" + (i + 1), s => s.Invert[a], (s, v) => s.Invert[a] = v)); } }

    public static Settings Load(string path) {
      var s = new Settings(); string[] lines; try { lines = File.ReadAllLines(path); } catch (Exception) { return s; } // first start, or not readable
      bool yaw = false, twist = false; // a file from an older version: there the yaw rate followed the turn rate, and the twist had the sensitivity of the tilt
      foreach (var line in lines) {
        int e = line.IndexOf('='); if (e < 1) continue; string k = line.Substring(0, e).Trim(), v = line.Substring(e + 1).Trim().ToLowerInvariant().Replace(',', '.'); double d; var f = all.Find(o => string.Equals(o.Key, k, StringComparison.OrdinalIgnoreCase)); if (f == null) continue; // a comma typed by hand is accepted too
        if (v == "true" || v == "yes" || v == "on") v = "1"; else if (v == "false" || v == "no" || v == "off") v = "0"; if (!double.TryParse(v, NumberStyles.Float, CultureInfo.InvariantCulture, out d)) continue;
        if (d >= f.Lo && d <= f.Hi && (f.Step == 0 || Math.Abs(d/f.Step - Math.Round(d/f.Step)) < 1e-9)) { f.Set(s, d); yaw |= f.Key == "YawRate"; twist |= f.Key == "TwistSens"; } // the game never writes anything else, so such a line is damaged
      }
      if (!yaw) s.YawRate = Math.Clamp(s.MaxRate*0.6, 100, 700); if (!twist) s.TwistSens = s.TurnSens; s.Fit(); return s;
    }
    public void Fit() { int n = Models.All.Count; if (Model < 0 || Model >= n) Model = Paint = 0; if (n == 0 || Paint < 0 || Paint >= (Models.All[Model].Paints?.Length ?? 0)) Paint = 0; } // the file may come from a version with more drones
    // Written to a second file first, so a crash can't leave half a file. False when the disk refuses.
    public bool Save(string path) {
      var t = new StringBuilder(); foreach (var f in all) t.Append(f.Key).Append('=').Append(f.Get(this).ToString("0.###", CultureInfo.InvariantCulture)).Append("\r\n");
      try { File.WriteAllText(path + ".new", t.ToString()); File.Move(path + ".new", path, true); return true; } catch (Exception) { return false; }
    }
    public void Reset() { var d = new Settings(); foreach (var f in all) if (Array.IndexOf(keep, f.Key) < 0) f.Set(this, f.Get(d)); } static readonly string[] keep = { "Mode", "RaceMode", "Fullscreen", "Place", "Mill", "Start", "Model", "Paint" }; // these are chosen on other pages, so they stay as they are
    // The same for a stick of the Xbox controller, with the two values that FPV pilots know: dead zone and expo (0 a straight line; more makes small motions finer, the full motion stays). The last 3 % count as full, because worn sticks don't get there.
    public double Stick(double v, double sens = 1) { return Bend(v, sens, StickDead, StickExpo); } public double Gimbal(double v, double sens = 1) { return Bend(v, sens, RadioDead, RadioExpo); } // Gimbal: a stick of an RC transmitter
    public static double Bend(double v, double sens, double dead, double expo) { double a = Math.Abs(v); a = a <= dead ? 0 : Math.Min(1, (a - dead)/(0.97 - dead)); a *= 1 - expo + expo*a*a; return Math.Sign(v)*Math.Min(1, a*sens); }
    // deflection of the cap -1..1 to what the drone gets; the settings page draws this curve
    public double Shape(double m, double sens) { double a = Math.Abs(m); a = a <= DeadZone ? 0 : (a - DeadZone)/(1 - DeadZone); return Math.Sign(m)*Math.Min(1, Math.Pow(a, Curve)*sens); }
  }

  public partial class Menu {
    static readonly string[] hands = { "Right", "Forward", "Up", "Tilt", "Lean", "Twist" }, tabs = { "Drone", "Steering", "Picture, world, sound", "Goggles" };
    enum Curve { None, Slide, Lift, Tilt, Twist, PadLift, PadTilt, PadYaw }
    string help; bool sure; int tab; Curve curve; // help: text of the setting in focus; curve: what the graph shows; sure: reset was pressed once; tab: which part of the settings is open
    void SettingsPage(Pen p) {
      var s = Settings; const float a = 40, b = X2, step = 34; float y = 124; int row = 1; help = ""; curve = Curve.None; Title(p, "SETTINGS"); Action<int> turn = v => tab = Math.Clamp(v, 0, tabs.Length - 1);
      int id0 = Add(p, new Item { Row = 0, Adj = d => turn(tab + d), Ok = () => turn((tab + 1)%tabs.Length) }, a, 0, 0, 0); Seg(p, id0, a, 74, 176, 32, tabs, tab, turn); if (id0 == focus) help = "Left and right open the parts of the settings.";
      if (tab == 0) {
        Head(p, "MOTORS AND WEIGHT", a, y + 6, W); y += 40;
        Slider(p, a, y, row++, "Power", s.Power*100, 40, 150, 5, 0, " %", v => s.Power = v/100, "Thrust at full throttle. 100 % is the standard drone, less is easier to control. More than 100 % works in free flight only."); y += step;
        Slider(p, a, y, row++, "Weight", s.Weight, 450, 1200, 10, 0, " g", v => s.Weight = v, "With battery. The standard drone has 680 g. A heavy one keeps its speed longer and needs more throttle. Works in free flight only."); y += step + 14;
        Head(p, "ACRO", a, y, W); y += 34;
        Slider(p, a, y, row++, "Turn rate, flip and roll", s.MaxRate, 200, 1000, 50, 0, " \u00b0/s", v => s.MaxRate = v, "How fast the drone flips and rolls when the cap or the stick is tilted all the way. Start low."); y += step;
        Slider(p, a, y, row++, "Turn rate, yaw", s.YawRate, 100, 700, 20, 0, " \u00b0/s", v => s.YawRate = v, "How fast the drone turns to the left and right when the cap is twisted or the left stick is pushed aside all the way."); y += step + 14;
        Head(p, "ANGLE", a, y, W); y += 34;
        Slider(p, a, y, row++, "Speed", s.Cruise, 30, 110, 5, 0, " km/h", v => s.Cruise = v, "How fast the drone flies in Angle when the cap is slid all the way forward. The sticks set the tilt instead."); y += step;
        Slider(p, a, y, row++, "Most tilt", s.Tilt, 25, 60, 5, 0, "\u00b0", v => s.Tilt = v, "How far the drone leans in Angle at most. Less is calmer, more is faster and brakes harder."); y += step;
        Choice(p, a, y, row++, "Brake", onOff, s.Brake ? 1 : 0, v => s.Brake = v == 1, "On: the drone brakes and stops when you let go. Off: it levels and slides on."); y += step + 14;
        Head(p, "ACRO AND ANGLE", a, y, W); y += 34;
        Choice(p, a, y, row++, "Throttle when you let go", holds, s.Hold ? 1 : 0, v => s.Hold = v == 1, "Goes to hover: the centre of cap or stick carries the drone. Stays: lifting moves the throttle and it stays there.");
        Abilities(p, b, 130);
      } else if (tab == 1) {
        const string sens = " 1.0 is the usual value. With more the full effect comes before the end of the way.";
        Head(p, "3D MOUSE", a, y + 6, W); y += 40;
        if (Slider(p, a, y, row++, "Sensitivity, tilt and lean", s.TurnSens, 0.2, 2, 0.1, 1, "", v => s.TurnSens = v, "How strongly the drone answers when you tilt and lean the cap." + sens)) curve = Curve.Tilt; y += step;
        if (Slider(p, a, y, row++, "Sensitivity, twist", s.TwistSens, 0.2, 2, 0.1, 1, "", v => s.TwistSens = v, "How strongly the drone turns when you twist the cap." + sens)) curve = Curve.Twist; y += step;
        if (Slider(p, a, y, row++, "Sensitivity, lift", s.LiftSens, 0.2, 2, 0.1, 1, "", v => s.LiftSens = v, "How strongly lifting and pushing down changes the throttle or the height." + sens)) curve = Curve.Lift; y += step;
        if (Slider(p, a, y, row++, "Sensitivity, slide", s.MoveSens, 0.2, 2, 0.1, 1, "", v => s.MoveSens = v, "How strongly sliding the cap works: the speed in Angle, and the free camera." + sens)) curve = Curve.Slide; y += step;
        if (Slider(p, a, y, row++, "Dead zone", s.DeadZone*100, 0, 30, 1, 0, " %", v => s.DeadZone = v/100, "Small motion that is ignored. Raise it if the drone moves while your hand only rests on the cap.")) curve = Curve.Tilt; y += step;
        if (Slider(p, a, y, row++, "Curve", s.Curve, 1, 3, 0.1, 1, "", v => s.Curve = v, "1.0 is a straight line. A higher value makes small motions finer, the full motion stays the same.")) curve = Curve.Tilt; y += step;
        bool any = false; for (int i = 0; i < 6; i++) any |= items.Count + i == focus; Label(p, a, y, any, "Invert");
        for (int i = 0; i < 6; i++) {
          int k = i; float bx = a + 204 + i*62.6f; int id = Add(p, new Item { Row = row, Ok = () => { s.Invert[k] = !s.Invert[k]; Changed(); } }, bx, y - 13, 59, 26); bool on = s.Invert[i], f = id == focus;
          if (on) p.Fill(bx, y - 13, 59, 26, f ? Ui.Accent : chosen); if (f || !on) p.Box(bx, y - 13, 59, 26, f ? Ui.Accent : Ui.Line); p.Text(hands[i], bx + 29.5f, y, 14, on ? Ui.Dark : f ? Ui.Text : Ui.Dim, 0, on); if (f) help = "Reverses this one motion of the cap: " + hands[i].ToLowerInvariant() + ". Enter switches it on and off.";
        }
        row++; y = 124; bool rc = Desk.InUse; Head(p, rc ? "RC TRANSMITTER" : "XBOX CONTROLLER", b, y + 6, W); y += 40;
        if (Slider(p, b, y, row++, "Sensitivity, pitch and roll", s.PadTilt, 0.2, 2, 0.1, 1, "", v => s.PadTilt = v, "How strongly the drone answers to the right stick." + sens)) curve = Curve.PadTilt; y += step;
        if (Slider(p, b, y, row++, "Sensitivity, yaw", s.PadYaw, 0.2, 2, 0.1, 1, "", v => s.PadYaw = v, "How strongly the drone turns when the left stick goes aside." + sens)) curve = Curve.PadYaw; y += step;
        if (Slider(p, b, y, row++, "Sensitivity, throttle", s.PadLift, 0.2, 2, 0.1, 1, "", v => s.PadLift = v, "How strongly the left stick changes the throttle or the height." + sens)) curve = Curve.PadLift; y += step;
        if (Slider(p, b, y, row++, "Dead zone", (rc ? s.RadioDead : s.StickDead)*100, 0, 30, 1, 0, " %", v => { if (rc) s.RadioDead = v/100; else s.StickDead = v/100; }, "Small motion of the sticks that is ignored. Raise it if the drone turns while you touch nothing.")) curve = Curve.PadTilt; y += step;
        if (Slider(p, b, y, row++, "Expo", (rc ? s.RadioExpo : s.StickExpo)*100, 0, 90, 5, 0, " %", v => { if (rc) s.RadioExpo = v/100; else s.StickExpo = v/100; }, "0 is a straight line. More makes small motions of the sticks finer, the full motion stays the same. For both sticks.")) curve = Curve.PadTilt; y += step;
        if (rc) { p.Text("Throttle stick", b + 14, y, 16, Ui.Text); p.Say("Bottom is off, the top is full throttle", b + W, y, 15, Ui.Dim, 1); } else Choice(p, b, y, row++, "Throttle stick", new[] { "Centre is hover", "Transmitter" }, s.PadFull ? 1 : 0, v => s.PadFull = v == 1, "Transmitter: bottom is no throttle, the centre 50 %, the top full. Hold the stick yourself. In Angle the height is yours too, except in lessons.");
        Head(p, "FROM THE HAND TO THE DRONE", b, 370, W); Graph(p, b, 394, 200);
      } else if (tab == 3) GogglesTab(p, a, b, step, ref row); else {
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
      if (help == "" && focus < items.Count && items[focus].Row == row) help = focus == items.Count - 1 ? "Puts everything on all these pages back to the values of a new game, except full screen." : "Every change works at once and is saved."; p.HLine(a, 602, 1200, Ui.Line); p.Say(p.Fit(help, 16, 1200, Style.Body), a, 622, 16, Ui.Text); p.Say(Words.Say2(pad, keysHelp), 1240, 667, 14, Ui.Dim, 1);
    }
    void Graph(Pen p, float x, float y, float g) { // what dead zone, curve and sensitivity do together
      var s = Settings; var c = curve == Curve.None ? pad ? Curve.PadTilt : Curve.Tilt : curve; bool stick = c >= Curve.PadLift, rc = Desk.InUse; Func<double, double, double> push = (v, k) => rc ? s.Gimbal(v, k) : s.Stick(v, k); Func<double, double> to = v => c switch { Curve.Slide => s.Shape(v, s.MoveSens), Curve.Lift => s.Shape(v, s.LiftSens), Curve.Twist => s.Shape(v, s.TwistSens), Curve.PadLift => push(v, s.PadLift), Curve.PadTilt => push(v, s.PadTilt), Curve.PadYaw => push(v, s.PadYaw), _ => s.Shape(v, s.TurnSens) };
      p.Box(x, y, g, g, Ui.Line); for (int i = 1; i < 4; i++) { p.VLine(x + i*g/4, y, g, new Color(1, 1, 1, 0.07f)); p.HLine(x, y + i*g/4, g, new Color(1, 1, 1, 0.07f)); } p.Fill(x, y, (float)(stick ? rc ? s.RadioDead : s.StickDead : s.DeadZone)*g, g, new Color(1, 1, 1, 0.07f));
      if (p.C != null) { var pts = new Vector2[61]; for (int i = 0; i <= 60; i++) pts[i] = p.At(0, 0) + new Vector2(x + i*g/60, y + g - (float)to(i/60.0)*g)*p.S; p.C.DrawPolyline(pts, Ui.Accent, Mathf.Max(1.5f, 2*p.S), true); }
      float t = x + g + 20, w = W - g - 20; p.Text(c switch { Curve.Slide => "Slide of the cap", Curve.Lift => "Lift of the cap", Curve.Twist => "Twist of the cap", Curve.PadLift => "Left stick, throttle", Curve.PadTilt => "Right stick, pitch and roll", Curve.PadYaw => "Left stick, yaw", _ => "Tilt and lean of the cap" }, t, y + 8, 16, Ui.Accent, -1, true);
      bool spin = c is Curve.Tilt or Curve.PadTilt or Curve.Twist or Curve.PadYaw; double full = c is Curve.Twist or Curve.PadYaw ? s.YawRate : spin ? s.MaxRate : 100; string unit = spin ? " \u00b0/s" : " %"; float q = y + 38; p.Text("How far you go", t, q, 15, Ui.Dim); p.Text(spin ? "Turn rate in Acro" : "Effect", t + w, q, 15, Ui.Dim, 1); q += 24;
      foreach (var (n, v) in new[] { ("a quarter", 0.25), ("half", 0.5), ("three quarters", 0.75), ("all the way", 1.0) }) { p.Text(n, t, q, 16, Ui.Text); p.Text(Ui.F(to(v)*full, 0) + unit, t + w, q, 16, Ui.Text, 1); q += 24; }
      p.Para("The grey strip is the dead zone. A flat line at the top: moving further changes nothing.", t, q + 6, w, 15, 20, Ui.Dim, 3);
    }
    // what the drone can do with these motors and this weight, next to the standard one; worked out in the background, because it is flown for that
    Figures yours, usual; Task<(double, double, Figures)> flown; (double, double) shownFor = (-1, -1);
    void Abilities(Pen p, float x, float y) {
      var s = Settings; double power = s.Power, mass = s.Weight/1000; if (flown != null && flown.IsCompleted) { var (o, m, f) = flown.Result; yours = f; shownFor = (o, m); usual ??= Figures.Of(Wash.Build.Standard); flown = null; } if (flown == null && shownFor != (power, mass)) flown = Task.Run(() => { Figures.Of(Wash.Build.Standard); return (power, mass, Figures.Of(Wash.Build.Of(power, mass))); });
      Head(p, "WHAT THIS DRONE CAN DO", x, y, W); y += 34; float c1 = x + W - 130, c2 = x + W; p.Text("This drone", c1, y, 15, Ui.Dim, 1); p.Text("Standard", c2, y, 15, Ui.Dim, 1); y += 30;
      foreach (var (n, f) in new (string, Func<Figures, string>)[] { ("Full thrust against the weight", f => Ui.F(f.Lift, 1) + " : 1"), ("Throttle for hovering", f => Ui.F(f.Hover, 0) + " %"), ("Top speed, level", f => Ui.F(f.Top, 0) + " km/h"), ("One battery, hovering", f => Ui.F(f.Minutes, 0) + " min") }) { p.Text(n, x, y, 16, Ui.Text); p.Text(yours == null ? "" : f(yours), c1, y, 16, Ui.Text, 1, true); p.Text(usual == null ? "" : f(usual), c2, y, 16, Ui.Dim, 1); y += 30; p.HLine(x, y - 15, W, new Color(1, 1, 1, 0.07f)); }
      p.Para("In lessons, races and games the drone has the standard weight and at most the standard power, so that times and medals stay comparable. Less power works everywhere.", x, y + 14, W, 16, 22, Ui.Text, 4);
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
