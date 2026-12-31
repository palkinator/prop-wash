// Xbox controller, laid out like an FPV transmitter in "mode 2": left stick throttle and yaw, right stick pitch and roll. The sticks move the same six
// axes as the cap of the 3D mouse, so the flight controller, lessons, races and games know no difference. The page Controls in the menu must agree with this file.
namespace Wash {
  using System; using System.Linq; using Godot;

  public partial class Main {
    int pad = -1; bool onPad, testPad; uint held, pressed; readonly double[] stick = new double[6]; double padWait; bool padRest = true, ready; // onPad: the controller was used last, so texts and pictures speak of sticks; stick: left x, y, right x, y, triggers left, right; up and right positive
    static readonly JoyButton[] padButtons = { JoyButton.A, JoyButton.B, JoyButton.X, JoyButton.Y, JoyButton.LeftShoulder, JoyButton.RightShoulder, JoyButton.Back, JoyButton.Start, JoyButton.DpadUp, JoyButton.DpadDown, JoyButton.DpadLeft, JoyButton.DpadRight };
    const uint PA = 1, PB = 2, PX = 4, PY = 8, PL = 16, PR = 32, PView = 64, PMenu = 128, PUp = 256, PDown = 512, PLeft = 1024, PRight = 2048;

    void StartPad() { Input.JoyConnectionChanged += PadChanged; FindPad(); onPad = pad >= 0 && !mouse.Connected; }
    void StopPad() { Input.JoyConnectionChanged -= PadChanged; }
    void PadChanged(long device, bool connected) { int before = pad; FindPad(); if (before >= 0 && pad < 0) { bool flying = onPad && !demo && !menu.Open && shown == null; onPad = false; if (flying) Pause(); } else if (before < 0 && pad >= 0 && !mouse.Connected) onPad = true; } // pulled out in flight: pause
    void FindPad() { pad = testing && testPad ? 5 : -1; if (testing) return; foreach (int id in Input.GetConnectedJoypads()) if (IsPad(id)) { pad = id; break; } }
    static bool IsPad(int id) { string n = Input.GetJoyName(id).ToLowerInvariant(); return Input.IsJoyKnown(id) && !n.Contains("3dconnexion") && !n.Contains("space"); } // Windows lists the 3D mouse as a kind of joystick too

    double Full { get { return Math.Clamp((stick[1] + 0.97)/1.94, 0, 1); } } // the left stick as the throttle of a transmitter
    // Reads the controller once per frame; true when a stick is out of its middle
    bool ReadPad(double dt) {
      bool lever = !double.IsNaN(fc.Lever); fc.Lever = double.NaN; pressed = 0; if (pad < 0 || !Heard) { Array.Clear(stick, 0, 6); held = pad < 0 ? 0 : uint.MaxValue; return false; } // uint.MaxValue: what is held while the window comes back is no new press
      uint now = 0; for (int i = 0; i < padButtons.Length; i++) if (Input.IsJoyButtonPressed(pad, padButtons[i])) now |= 1u << i; pressed = held == uint.MaxValue ? 0 : now & ~held; held = now;
      stick[0] = Input.GetJoyAxis(pad, JoyAxis.LeftX); stick[1] = -Input.GetJoyAxis(pad, JoyAxis.LeftY); stick[2] = Input.GetJoyAxis(pad, JoyAxis.RightX); stick[3] = -Input.GetJoyAxis(pad, JoyAxis.RightY); stick[4] = Input.GetJoyAxis(pad, JoyAxis.TriggerLeft); stick[5] = Input.GetJoyAxis(pad, JoyAxis.TriggerRight);
      if (pressed != 0 || stick.Any(v => Math.Abs(v) > 0.35)) onPad = true; else if (raw.Any(v => Math.Abs(v) > 0.25) || keys.Any(k => Math.Abs(k) > 0.05)) onPad = false;
      if (menu.Open) { if (lever) fc.Lever = Full; fc.Loosen(); ready = false; /* stays connected, so the throttle is the same after the pause */ PadMenu(dt); return true; } if (shown != null) { if (lever) fc.Lever = Full; fc.Loosen(); ready = false; Func<double, double> bend = v => S.Stick(v); cap[0] += bend(stick[2]); cap[1] += bend(stick[3]); cap[2] += bend(stick[1]); cap[5] += bend(stick[0]); cap[3] += bend(stick[4]) - bend(stick[5]); return cap.Any(v => v != 0); } double lx = S.Stick(stick[0], S.PadYaw), ly = S.Stick(stick[1], S.PadLift), rx = S.Stick(stick[2], S.PadTilt), ry = S.Stick(stick[3], S.PadTilt), look = S.Stick(stick[4]) - S.Stick(stick[5]);
      if (S.PadFull && onPad && !demo && coach == null && hand == null && fc.Mode != Mode.Free && !(task is Lesson && task.Mode == Mode.Angle)) { ly = 0; cap[2] = stick[1]; double t = Full; if (task == null || task.Stage != Stage.Count) { fc.Lever = t; ready = false; } else if (fc.Landed) { ready |= t < 0.05; if (ready) fc.Lever = 0; } } // like a transmitter: no dead zone, no expo. During the countdown the motors only idle, and what the stick says at the signal counts if it has been down before
      cap[2] += ly; cap[5] += lx; if (fc.Mode == Mode.Free) { cap[0] += rx; cap[1] += ry; cap[3] += look; } else { cap[4] += rx; cap[3] += ry; } return lx != 0 || ly != 0 || rx != 0 || ry != 0 || fc.Mode == Mode.Free && look != 0;
    }
    void PadMenu(double dt) { // left stick and D-pad move, repeated while held; A is OK, B is back
      padWait -= dt; int dx = (held & PRight) != 0 ? 1 : (held & PLeft) != 0 ? -1 : 0, dy = (held & PDown) != 0 ? 1 : (held & PUp) != 0 ? -1 : 0; if (dx == 0 && dy == 0) { if (Math.Abs(stick[0]) > Math.Abs(stick[1])) dx = Math.Abs(stick[0]) > 0.5 ? Math.Sign(stick[0]) : 0; else dy = Math.Abs(stick[1]) > 0.5 ? -Math.Sign(stick[1]) : 0; }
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
