// Xbox controller, laid out like an FPV transmitter in "mode 2": left stick throttle and yaw, right stick pitch and roll. The sticks move the same six
// axes as the cap of the 3D mouse, so the flight controller, lessons, races and games know no difference. The page Controls in the menu must agree with this file.
namespace Wash {
  using System; using System.Collections.Generic; using System.IO; using System.Linq; using Godot;

  public partial class Main {
    int pad = -1; bool onPad, testPad; uint held, pressed; readonly double[] stick = new double[6], was = new double[4]; double padWait, padNew; Radio radio; int radioAt = -1; bool raised, testRadio; readonly Dictionary<string, Radio> radios = new Dictionary<string, Radio>(); bool padRest = true, ready; // onPad: the controller was used last, so texts and pictures speak of sticks; stick: left x, y, right x, y, triggers left, right; up and right positive. radio: an RC transmitter steers instead of an Xbox controller, 'stick' then holds its sticks; radioAt: the transmitter that is connected, even if it can't steer yet; raised: its throttle has been in the middle, so it may mean climbing and sinking
    static readonly JoyButton[] padButtons = { JoyButton.A, JoyButton.B, JoyButton.X, JoyButton.Y, JoyButton.LeftShoulder, JoyButton.RightShoulder, JoyButton.Back, JoyButton.Start, JoyButton.DpadUp, JoyButton.DpadDown, JoyButton.DpadLeft, JoyButton.DpadRight };
    const uint PA = 1, PB = 2, PX = 4, PY = 8, PL = 16, PR = 32, PView = 64, PMenu = 128, PUp = 256, PDown = 512, PLeft = 1024, PRight = 2048;

    string RadioFile { get { return Path.Combine(dir, "radio.txt"); } }
    void LoadRadios() { radios.Clear(); try { foreach (var line in File.ReadAllLines(RadioFile)) { var r = Radio.Parse(line); if (r != null) radios[r.Key] = r; } } catch (Exception) { } }
    void KeepRadio(Radio r) { radios[r.Key] = r; try { File.WriteAllLines(RadioFile + ".new", radios.Values.Select(q => q.Line())); File.Move(RadioFile + ".new", RadioFile, true); } catch (Exception) { } FindPad(); onPad = true; }
    void StartPad() { LoadRadios(); menu.Desk.Keep = KeepRadio; Input.JoyConnectionChanged += PadChanged; FindPad(); onPad = pad >= 0 && !mouse.Connected; }
    void StopPad() { Input.JoyConnectionChanged -= PadChanged; }
    void PadChanged(long device, bool connected) { int before = pad; FindPad(); if (before >= 0 && pad != before) { bool flying = onPad && !demo && !menu.Open && shown == null; onPad = false; if (flying) Pause(); } else if (before < 0 && pad >= 0 && !mouse.Connected) onPad = true; } // pulled out in flight: pause
    void FindPad() {
      var d = menu.Desk; radio = null; radioAt = -1; d.Here = d.InUse = Words.Radio = false; d.Radio = null; pad = testing && testPad ? 5 : -1; if (testing && !testRadio) return; int best = 0; var ids = testRadio ? new List<int> { 6 } : Input.GetConnectedJoypads().ToList();
      foreach (int id in ids) { // the transmitter that is known best; a joystick nobody knows is only offered for calibration and never steers by itself
        var (maker, product, n) = testRadio ? (0x1209, 0x4F54, "EdgeTX Test Joystick") : Maker(id); if (Radio.Never(maker, product, n)) continue; string key = Radio.KeyOf(maker, product, n); Radio r; radios.TryGetValue(key, out r); bool usual = Radio.Usual(maker, product, n); int k = r != null ? 4 : usual ? 3 : !testRadio && Input.IsJoyKnown(id) ? 0 : Radio.Likely(n) ? 2 : 1; if (k <= best) continue;
        best = k; radioAt = id; d.Here = true; d.Name = n; d.Key = key; d.Radio = r ?? (usual ? new Radio { Key = key, Name = n } : null); }
      if (d.Radio != null) { radio = d.Radio; pad = radioAt; d.InUse = true; } else if (!testing) foreach (int id in ids) if (IsPad(id)) { pad = id; break; }
      held = uint.MaxValue; padNew = 1; raised = false; Words.Radio = radio != null; // switches that are already on are no new press
    }
    static (int, int, string) Maker(int id) { var i = Input.GetJoyInfo(id); Func<string, int> n = k => i.ContainsKey(k) && int.TryParse(i[k].AsString(), out int v) ? v : 0; string name = i.ContainsKey("raw_name") ? i["raw_name"].AsString() : ""; return (n("vendor_id"), n("product_id"), name == "" ? Input.GetJoyName(id) : name); }
    static bool IsPad(int id) { string n = Input.GetJoyName(id).ToLowerInvariant(); return Input.IsJoyKnown(id) && !n.Contains("3dconnexion") && !n.Contains("space"); } // Windows lists the 3D mouse as a kind of joystick too

    double Full { get { return Math.Clamp((stick[1] + 0.97)/1.94, 0, 1); } } // the left stick as the throttle of a transmitter
    // Reads the controller once per frame; true when a stick is out of its middle
    bool ReadPad(double dt) {
      bool lever = !double.IsNaN(fc.Lever); fc.Lever = double.NaN; pressed = 0; var desk = menu.Desk; padNew -= dt; if (radioAt >= 0 && Heard) { for (int a = 0; a < Radio.Axes; a++) desk.Raw[a] = Input.GetJoyAxis(radioAt, (JoyAxis)a); for (int b = 0; b < Radio.Buttons; b++) desk.Down[b] = Input.IsJoyButtonPressed(radioAt, (JoyButton)b); if (desk.Setup != null) { desk.Setup.Feed(desk.Raw, desk.Down, dt); if (desk.Setup.Over) { var r = desk.Setup.R; desk.Setup = null; KeepRadio(r); sound.Play("click"); } else { held = uint.MaxValue; return false; } } }
      if (pad < 0 || !Heard) { Array.Clear(stick, 0, 6); held = pad < 0 ? 0 : uint.MaxValue; return false; } // uint.MaxValue: what is held while the window comes back is no new press
      uint now = 0; if (radio != null) { for (int j = 0; j < Radio.Jobs.Length; j++) if (radio.Flipped(j, desk.Raw, desk.Down)) now |= jobs[j]; if (padNew > 0) held = uint.MaxValue; } else for (int i = 0; i < padButtons.Length; i++) if (Input.IsJoyButtonPressed(pad, padButtons[i])) now |= 1u << i; pressed = held == uint.MaxValue ? 0 : now & ~held; held = now;
      bool moved; if (radio != null) { for (int i = 0; i < 4; i++) stick[i] = radio.Stick(i, desk.Raw); stick[4] = stick[5] = 0; moved = false; for (int i = 0; i < 4; i++) moved |= Math.Abs(stick[i] - was[i]) > 0.12; if (moved) Array.Copy(stick, was, 4); } // a throttle at the bottom is no motion
      else { stick[0] = Input.GetJoyAxis(pad, JoyAxis.LeftX); stick[1] = -Input.GetJoyAxis(pad, JoyAxis.LeftY); stick[2] = Input.GetJoyAxis(pad, JoyAxis.RightX); stick[3] = -Input.GetJoyAxis(pad, JoyAxis.RightY); stick[4] = Input.GetJoyAxis(pad, JoyAxis.TriggerLeft); stick[5] = Input.GetJoyAxis(pad, JoyAxis.TriggerRight); moved = stick.Any(v => Math.Abs(v) > 0.35); }
      if (pressed != 0 || moved) onPad = true; else if (raw.Any(v => Math.Abs(v) > 0.25) || keys.Any(k => Math.Abs(k) > 0.05)) onPad = false;
      if (menu.Open) { if (lever) fc.Lever = Full; fc.Loosen(); ready = false; /* stays connected, so the throttle is the same after the pause */ PadMenu(dt); return true; } if (shown != null) { if (lever) fc.Lever = Full; fc.Loosen(); ready = false; if (radio != null && !onPad) return false; Func<double, double> bend = v => Bend(v, 1); cap[0] += bend(stick[2]); cap[1] += bend(stick[3]); cap[2] += Climb(); cap[5] += bend(stick[0]); cap[3] += bend(stick[4]) - bend(stick[5]); return cap.Any(v => v != 0); } if (radio != null && !onPad) return false; /* the cap or the keys fly */ bool full = S.PadFull || radio != null; double lx = Bend(stick[0], S.PadYaw), ly = Climb(), rx = Bend(stick[2], S.PadTilt), ry = Bend(stick[3], S.PadTilt), look = S.Stick(stick[4]) - S.Stick(stick[5]);
      if (full && onPad && !demo && coach == null && hand == null && fc.Mode != Mode.Free && !(task is Lesson && task.Mode == Mode.Angle)) { ly = 0; raised = false; cap[2] = stick[1]; double t = Full; if (task == null || task.Stage != Stage.Count) { fc.Lever = t; ready = false; } else if (fc.Landed) { ready |= t < 0.05; if (ready) fc.Lever = 0; } } // like a transmitter: no dead zone, no expo. During the countdown the motors only idle, and what the stick says at the signal counts if it has been down before
      cap[2] += ly; cap[5] += lx; if (fc.Mode == Mode.Free) { cap[0] += rx; cap[1] += ry; cap[3] += look; } else { cap[4] += rx; cap[3] += ry; } return lx != 0 || ly != 0 || rx != 0 || ry != 0 || fc.Mode == Mode.Free && look != 0;
    }
    double Bend(double v, double sens) { return radio != null ? S.Gimbal(v, sens) : S.Stick(v, sens); }
    // the left stick where its middle keeps the height. The throttle of a transmitter stays at the bottom when nobody holds it: it counts only after it has been raised to the middle, and the middle is wide because no spring finds it
    double Climb() { if (radio == null) return S.Stick(stick[1], shown != null ? 1 : S.PadLift); if (recentre) raised = false; if (Math.Abs(stick[1]) < 0.12) raised = true; return raised ? Settings.Bend(stick[1], S.PadLift, 0.12, 0.5) : 0; }
    static readonly uint[] jobs = { PA, PMenu, PView, PY, PX };
    void PadMenu(double dt) { // left stick and D-pad move, repeated while held; A is OK, B is back
      padWait -= dt; int dx = (held & PRight) != 0 ? 1 : (held & PLeft) != 0 ? -1 : 0, dy = (held & PDown) != 0 ? 1 : (held & PUp) != 0 ? -1 : 0; if (radio != null) { if (Math.Max(Math.Abs(stick[2]), Math.Abs(stick[3])) > 0.5) { if (Math.Abs(stick[2]) > Math.Abs(stick[3])) dx = Math.Sign(stick[2]); else dy = -Math.Sign(stick[3]); } } else if (dx == 0 && dy == 0) { if (Math.Abs(stick[0]) > Math.Abs(stick[1])) dx = Math.Abs(stick[0]) > 0.5 ? Math.Sign(stick[0]) : 0; else dy = Math.Abs(stick[1]) > 0.5 ? -Math.Sign(stick[1]) : 0; }
      if (dx == 0 && dy == 0) { padRest = true; padWait = 0; } else if (padWait <= 0) { menu.Nav(dx, dx != 0 ? 0 : dy, false, false); padWait = padRest ? 0.40 : 0.13; padRest = false; }
    }
    void PadButtons() {
      uint p = pressed; pressed = 0; if (p == 0) return; if (shown != null) { ReplayPad(p); return; } if (menu.Open) { if ((p & PA) != 0) menu.Nav(0, 0, true, false); else if ((p & (PB | PMenu)) != 0) menu.Nav(0, 0, false, true); return; }
      if (demo) return; if ((p & (PA | PR)) != 0) Again(); if ((p & PX) != 0) NextWay(); if ((p & (PY | PL)) != 0) NextCam(); if ((p & PUp) != 0) ToggleHold(); if ((p & PView) != 0) ToPad(); if ((p & PMenu) != 0) Pause();
    }

    // --pad [seconds]: shows and prints which directions and buttons of the controller have arrived and which are still missing; ends when all are there
    async void PadReport(double seconds) {
      foreach (int id in Input.GetConnectedJoypads()) GD.Print("device ", id, ": ", Input.GetJoyName(id), ", known ", Input.IsJoyKnown(id), ", used ", IsPad(id)); var left = new System.Collections.Generic.List<string>(); string[] axes = { "left stick right", "left stick left", "left stick up", "left stick down", "right stick right", "right stick left", "right stick up", "right stick down", "LT", "", "RT", "" }, names = { "A", "B", "X", "Y", "LB", "RB", "View", "Menu", "D-pad up", "D-pad down", "D-pad left", "D-pad right" }; left.AddRange(axes.Where(a => a != "")); left.AddRange(names); menu.Settings.Quality = 0;
      for (double t = 0; t < seconds && left.Count > 0; t += GetProcessDeltaTime()) {
        int id = -1; foreach (int j in Input.GetConnectedJoypads()) if (IsPad(j)) { id = j; break; } var a = new[] { JoyAxis.LeftX, JoyAxis.LeftY, JoyAxis.RightX, JoyAxis.RightY, JoyAxis.TriggerLeft, JoyAxis.TriggerRight }; string now = "";
        if (id >= 0) { for (int i = 0; i < 6; i++) { double v = Input.GetJoyAxis(id, a[i]); if (i is 1 or 3) v = -v; if (Math.Abs(v) > 0.9) now += axes[2*i + (v > 0 ? 0 : 1)] + ", "; } for (int i = 0; i < padButtons.Length; i++) if (Input.IsJoyButtonPressed(id, padButtons[i])) now += names[i] + ", "; }
        foreach (var n in now.Split(", ")) if (left.Remove(n)) GD.Print(t.ToString("F1", Inv), " s  ", n); menu.ShowWait((id < 0 ? "No controller" : "Now: " + now.TrimEnd(' ', ',')) + "\nStill to try: " + string.Join(", ", left)); await Frames(1);
      }
      GD.Print(left.Count == 0 ? "all there" : "missing: " + string.Join(", ", left)); menu.ShowWait(left.Count == 0 ? "Everything works. Thank you.\n " : "Time is up.\n "); await Frames(50); Leave();
    }
  }
}
