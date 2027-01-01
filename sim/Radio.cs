// An RC transmitter on the USB port. Windows sees it as a joystick with up to ten axes and a row of buttons, and every maker lays them out in his own way: this file knows which axis is which stick,
// how far it goes, which switch does what, and how to find all that out (Setup). EdgeTX and OpenTX (RadioMaster, Jumper, FrSky, TBS) send channels 1 to 8 as axes, the rest as buttons; in the usual order channel 1 is roll, 2 pitch,
// 3 throttle, 4 yaw, and more means up or right. All others, and everybody who has another order of channels, calibrate once. No Godot here; MainPad.cs reads the joystick, MenuRadio.cs shows the page.
namespace Wash {
  using System; using System.Collections.Generic; using System.Globalization; using System.Linq; using System.Text;

  public class Radio {
    public const int Axes = 10, Buttons = 128, Yaw = 0, Throttle = 1, Roll = 2, Pitch = 3; public static readonly string[] Sticks = { "Yaw", "Throttle", "Roll", "Pitch" }; // in the order of Main.stick: left x, left y, right x, right y of "mode 2"
    public static readonly string[] Jobs = { "Back in the air, OK in menus", "Menu, back", "To the pad, from the start", "Camera", "Way of steering" };
    public string Key = "", Name = ""; public bool Done; // Key: maker, product and name; Done: calibrated by the player
    public readonly int[] Axis = { 3, 2, 0, 1 }; public readonly double[] Lo = { -1, -1, -1, -1 }, Mid = new double[4], Hi = { 1, 1, 1, 1 }; // what the axis says with the stick at the left or bottom, at rest, at the right or top. Hi < Lo: it runs the other way. The throttle has no middle
    public readonly int[] Switch = new int[5]; public readonly double[] Off = new double[5], On = new double[5]; // for each job: 0 nothing, 1 .. 10 an axis, 11 .. a button; what it says when it is off and on

    public double Stick(int i, double[] raw) {
      double v = raw[Axis[i]], lo = Lo[i], hi = Hi[i]; if (Math.Abs(hi - lo) < 0.1) return 0; if (i == Throttle) return Math.Clamp(2*(v - lo)/(hi - lo) - 1, -1, 1);
      double m = Mid[i], up = (v - m)/(hi - m), down = (v - m)/(m - lo); return Math.Clamp((v - m)*(hi - lo) >= 0 ? up : down, -1, 1);
    }
    static double Read(int w, double[] raw, bool[] down) { return w <= Axes ? raw[w - 1] : down[w - Axes - 1] ? 1 : 0; }
    public bool Flipped(int job, double[] raw, bool[] down) { int w = Switch[job]; return w > 0 && (Read(w, raw, down) - (Off[job] + On[job])/2)*(On[job] - Off[job]) > 1e-6; }
    public static string Where(int w) { return w <= 0 ? "" : w <= Axes ? "channel " + w : "button " + (w - Axes); }

    // ---------- which devices are transmitters ----------
    static bool Has(string n, params string[] parts) { return parts.Any(p => n.Contains(p, StringComparison.OrdinalIgnoreCase)); }
    public static bool Never(int maker, int product, string n) { return maker == 0xBEEF || maker == 0x256F || Has(n, "3dconnexion", "space"); }                       // the 3D mouse, and the joystick that its driver pretends to be
    public static bool Usual(int maker, int product, string n) { return maker == 0x1209 && product == 0x4F54 || Has(n, "edgetx", "opentx", "freedomtx", "taranis"); } // these send the channels as described above: they fly at once
    public static bool Likely(string n) { return Has(n, "radiomaster", "jumper", "frsky", "tbs", "tango", "mambo", "flysky", "fs-i", "betafpv", "literadio", "dji", "spektrum", "futaba", "radiolink", "turnigy", "fatshark", "iflight", "hglrc", "ppm", "transmitter", "simulator", "betaflight", "stm32", "elrs", "expresslrs", "rc "); }
    public static string KeyOf(int maker, int product, string n) { return maker.ToString("x4") + ":" + product.ToString("x4") + ":" + new string((n ?? "").Where(c => c >= ' ' && c != '|').ToArray()).Trim(); }

    // ---------- one line of the file radio.txt ----------
    static readonly CultureInfo Inv = CultureInfo.InvariantCulture; static string N(double v) { return v.ToString("0.####", Inv); }
    public string Line() { var t = new StringBuilder(Key); for (int i = 0; i < 4; i++) t.Append('|').Append(Axis[i]).Append(',').Append(N(Lo[i])).Append(',').Append(N(Mid[i])).Append(',').Append(N(Hi[i])); for (int j = 0; j < Jobs.Length; j++) t.Append('|').Append(Switch[j]).Append(',').Append(N(Off[j])).Append(',').Append(N(On[j])); return t.ToString(); }
    public static Radio Parse(string line) { // null: damaged
      var p = (line ?? "").Split('|'); if (p.Length != 1 + 4 + Jobs.Length || p[0].Length < 10) return null; var r = new Radio { Key = p[0], Name = p[0].Substring(10), Done = true };
      for (int k = 1; k < p.Length; k++) { var q = p[k].Split(','); bool stick = k < 5; var v = new double[q.Length]; if (q.Length != (stick ? 4 : 3)) return null; for (int i = 0; i < q.Length; i++) if (!double.TryParse(q[i], NumberStyles.Float, Inv, out v[i]) || !(Math.Abs(v[i]) <= 1.01) && i > 0) return null;
        if (v[0] != Math.Floor(v[0]) || v[0] < 0 || v[0] > (stick ? Axes - 1 : Axes + Buttons)) return null; if (stick) { int i = k - 1; r.Axis[i] = (int)v[0]; r.Lo[i] = v[1]; r.Mid[i] = v[2]; r.Hi[i] = v[3]; if (Math.Abs(v[3] - v[1]) < 0.2 || i != Throttle && (v[2] - v[1])*(v[3] - v[2]) <= 0.001) return null; } else { int j = k - 5; r.Switch[j] = (int)v[0]; r.Off[j] = v[1]; r.On[j] = v[2]; } }
      return r.Axis.Distinct().Count() == 4 ? r : null;
    }

    // ---------- calibration ----------
    // The player moves, this looks on: first round the edges for the travel of every axis, then at rest, then one stick after the other, then the switches, which may be skipped. Works for every mode and every order of channels.
    public class Setup {
      public readonly Radio R; public int Step { get; private set; } public const int Steps = 11; public bool Over { get { return Step >= Steps; } } public string Warn { get; private set; } = ""; public double Part { get; private set; } // Part: how much of this step is done
      readonly double[] min = new double[Axes], max = new double[Axes], rest = new double[Axes], start = new double[Axes], last = new double[Axes]; readonly bool[] began = new bool[Buttons]; double still, held; int lead = -1; bool back, fresh = true; static readonly int[] order = { Throttle, Yaw, Pitch, Roll };
      public Setup(string key, string name) { R = new Radio { Key = key, Name = name }; for (int i = 0; i < 4; i++) R.Axis[i] = -1; for (int i = 0; i < Axes; i++) { min[i] = 9; max[i] = -9; } }
      static readonly string[] says = { "Move both sticks round along their edges, a few times.", "Now let go. The throttle all the way down, the other sticks in the middle.", "Throttle: all the way up.", "Yaw: all the way to the right.", "Pitch: all the way forward.", "Roll: all the way to the right." };
      public string Say { get { return Over ? "Done." : Step > 1 && Step < 6 && back ? Step == 3 ? "Good. Throttle down again." : "Good. Let go." : Step < 6 ? says[Step] : "Flip a switch or press a button for: " + Jobs[Step - 6] + "."; } }
      public bool MaySkip { get { return Step >= 6 && !Over; } } public void Skip() { if (MaySkip) Next(); }
      void Next() { Step++; still = held = Part = 0; lead = -1; fresh = true; back = Step > 2 && Step < 6; Warn = ""; if (Step == 6) for (int i = 0; i < 4; i++) { int a = R.Axis[i]; bool up = R.Hi[i] > R.Lo[i]; R.Lo[i] = up ? min[a] : max[a]; R.Hi[i] = up ? max[a] : min[a]; } if (Over) R.Done = true; }
      double Span(int a) { return Math.Max(0, max[a] - min[a]); } int Moved { get { int n = 0; for (int a = 0; a < Axes; a++) if (Span(a) > 0.5) n++; return n; } }

      public void Feed(double[] raw, bool[] down, double dt) {
        if (Over) return; bool calm = true; for (int a = 0; a < Axes; a++) if (Math.Abs(raw[a] - last[a]) > 0.02) { calm = false; last[a] = raw[a]; } still = calm ? still + dt : 0;
        if (Step == 0) { for (int a = 0; a < Axes; a++) { min[a] = Math.Min(min[a], raw[a]); max[a] = Math.Max(max[a], raw[a]); } Part = Math.Min(1, Moved/4.0); if (Moved >= 4 && still > 0.8) Next(); return; }
        if (Step < 6) for (int a = 0; a < Axes; a++) { min[a] = Math.Min(min[a], raw[a]); max[a] = Math.Max(max[a], raw[a]); } // somebody who didn't go to the corners does it now
        if (Step == 1) { int ends = 0, mids = 0; for (int a = 0; a < Axes; a++) if (Span(a) > 0.5) { double f = (raw[a] - min[a])/Span(a); if (f < 0.1 || f > 0.9) ends++; else if (f > 0.3 && f < 0.7) mids++; } bool ok = ends >= 1 && mids >= 3; Part = ok ? Math.Min(1, still/0.8) : 0; if (still > 1.5 && !ok) Warn = mids < 3 ? "One of the other sticks is not in the middle." : "The throttle is not all the way down."; else if (ok) Warn = ""; if (ok && still > 0.8) { Array.Copy(raw, rest, Axes); Next(); } return; }
        if (Step < 6) {
          if (back) { for (int a = 0; a < Axes; a++) if (Span(a) > 0.5 && Math.Abs(raw[a] - rest[a]) > 0.15*Span(a)) return; back = false; return; }
          int s = order[Step - 2]; double most = 0; int best = -1; for (int a = 0; a < Axes; a++) { if (Span(a) < 0.5 || Array.IndexOf(R.Axis, a) >= 0) continue; double f = (raw[a] - rest[a])/Span(a); if (Math.Abs(f) > Math.Abs(most)) { most = f; best = a; } }
          double want = s == Throttle ? 0.85 : 0.4; Part = Math.Min(1, Math.Abs(most)/want); if (best != lead || Math.Abs(most) < want) { lead = best; held = 0; return; } held += dt; if (held < 0.25) return;
          R.Axis[s] = best; R.Mid[s] = s == Throttle ? (min[best] + max[best])/2 : rest[best]; R.Lo[s] = most > 0 ? min[best] : max[best]; R.Hi[s] = most > 0 ? max[best] : min[best]; Next(); return;
        }
        if (fresh) { if (still < 0.3) return; Array.Copy(raw, start, Axes); Array.Copy(down, began, Buttons); fresh = false; lead = -1; return; }
        int w = 0; for (int b = 0; b < Buttons && w == 0; b++) if (down[b] != began[b] && Free(Axes + 1 + b)) w = Axes + 1 + b; for (int a = 0; a < Axes && w == 0; a++) if (Array.IndexOf(R.Axis, a) < 0 && Math.Abs(raw[a] - start[a]) > 0.5 && Free(a + 1)) w = a + 1;
        if (w == 0 || w <= Axes && (w != lead || still < 0.08)) { lead = w; return; } int job = Step - 6; R.Switch[job] = w; R.Off[job] = w <= Axes ? start[w - 1] : began[w - Axes - 1] ? 1 : 0; R.On[job] = Read(w, raw, down); Next();
      }
      bool Free(int w) { return Array.IndexOf(R.Switch, w) < 0; }
    }
  }
}
