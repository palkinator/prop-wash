// The display of real FPV goggles: what the flight controller writes into the picture, laid out as in Betaflight, in letters made of 12 x 18 dots with a black edge. Digital goggles have 53 x 20 places for
// letters over the whole picture, analog ones 30 x 16 in the 4:3 middle. At the very bottom is the line that the goggles write themselves. Lessons, races and games add their own panels (HudTask.cs, HudGame.cs).
namespace Wash {
  using System; using System.Collections.Generic; using Godot;

  public partial class Hud {
    HudPane fixedText, moving; bool Osd { get { return st.Osd && Fpv && !Loose; } } double onTime, landedFor, airFor, blink; bool blinkOn = true; double topSpeed, topHigh, topFar, topAmp, lowCell; bool counted;
    float cw, ch, ox; int cols, rows; // size of one place, where the first one begins, how many there are; units of the design
    const string Sym = "\uE000\uE001\uE002\uE003\uE004\uE005\uE006\uE007\uE008\uE009\uE00A\uE00B\uE00C\uE00D\uE00E\uE00F\uE010\uE011\uE012\uE013\uE014\uE015\uE016\uE017\uE018"; const char Bat0 = '\uE000', Kmh = '\uE007', Metre = '\uE008', Volts = '\uE009', Amps = '\uE00A', Mah = '\uE00B', Lq = '\uE00C', Ant = '\uE00D', Thr = '\uE00E', On = '\uE00F', Fly = '\uE010', Alt = '\uE011', Up = '\uE012', Down = '\uE013', Cel = '\uE014', Dbm = '\uE015', Dash = '\uE016', Tick_ = '\uE017', Hour = '\uE018';

    void ReadyGoggles() { fixedText = Add(PaintFixed, 0.1); moving = Add(PaintMoving, 0); }
    void LayoutGoggles() { bool analog = st.Kind == 2; cols = analog ? 30 : 53; rows = analog ? 16 : 20; cw = analog ? Math.Min(w, h*4/3)/30 : w/53.4f; ch = h/rows; if (!analog) cw = Math.Min(cw, ch*0.68f); ox = (w - cols*cw)/2; fixedText.Visible = moving.Visible = Osd; }
    void SyncGoggles(double dt) {
      onTime += dt; if (!st.Landed && !st.Crashed && !Loose) { if (landedFor > 0.5 && airFor <= 0) { topSpeed = topHigh = topFar = topAmp = 0; lowCell = 9; } airFor += dt; landedFor = 0; topSpeed = Math.Max(topSpeed, st.Speed); topHigh = Math.Max(topHigh, st.Height); topFar = Math.Max(topFar, st.Distance); topAmp = Math.Max(topAmp, st.Amp); lowCell = Math.Min(lowCell, st.CellVolt); } else { if (st.Landed && landedFor == 0) { counted = airFor > 5; if (!counted) airFor = 0; } landedFor += dt; }
      if (landedFor > 15 || !st.Landed) { if (landedFor > 15) airFor = 0; counted &= st.Landed && landedFor <= 15; } if (!Osd) return; blink = (blink + dt)%0.6; bool on = blink < 0.4; if (on != blinkOn) { blinkOn = on; if (list.Count > 0) warn.QueueRedraw(); }
    }
    bool Stats { get { return counted && st.Landed && landedFor > 1 && landedFor < 15 && st.Task == null && !st.Replay; } }

    // text on the grid: column and row of its first letter, or of its last one for side = 1, of its middle for 0
    void Put(Pen p, string s, float col, float row, int side = -1, Color? c = null, float size = 1) {
      if (p.C == null) return; var font = Dots.Sheet; float a = cw*size, b = ch*size; if (side == 0) col -= s.Length*size/2f; else if (side == 1) col -= s.Length*size - 1; float x = ox + col*cw, y = row*ch; var ink = c ?? Colors.White;
      foreach (char q in s) { int i = Dots.Index(q); if (i > 0) p.C.DrawTextureRectRegion(font, new Rect2(p.At(x, y), new Vector2(a, b)*p.S), Dots.Place(i), ink); x += a; }
    }
    static string N(double v, int dec = 0) { return Ui.F(v, dec); } static string Mins(double s) { int k = (int)Math.Clamp(s, 0, 5999); return (k/60).ToString("00") + ":" + (k%60).ToString("00"); }

    void PaintFixed(Pen p) {
      if (!Osd) return; int r = cols - 2, last = rows - 2; bool plain = Race == null && Game == null, lesson = Lesson != null, wide = cols > 40; double link = st.OutOfRange ? 0 : Math.Min(1, st.Signal*1.3);
      if (plain && !lesson) { Put(p, (st.Name ?? "").ToUpperInvariant(), 1, wide ? 1 : 2); Put(p, Lq + N(link*100), r, 1, 1, link < 0.45 && !blinkOn ? Colors.Transparent : null); Put(p, Ant + N(-42 - (1 - st.Signal)*58) + (wide ? "DBM" : ""), r, 2, 1); } if (plain) Put(p, st.Watching ? "TEACHER" : st.Mode == Mode.Acro ? "ACRO" : "ANGL", 1, lesson || !wide ? 1 : 2);
      if (Stats) { PaintStats(p); return; }
      int cell = Math.Clamp((int)Math.Round(st.Charge*6), 0, 6); bool low = (st.LowBattery || st.Empty) && !blinkOn; float up = lesson ? last - 3 : last; Color? warnInk = low ? Colors.Transparent : null; // in a lesson the picture of the cap needs the bottom
      Put(p, (char)(Bat0 + cell) + N(st.Volt, 1) + Volts, 1, up - 3, -1, warnInk); Put(p, Cel + N(st.CellVolt, 2) + Volts, 1, up - 2, -1, warnInk); Put(p, " " + N(st.Amp, 1) + Amps, 1, up - 1); Put(p, " " + N(st.UsedMah) + Mah, 1, up);
      Put(p, Thr + N(st.Throttle*100), r, up - 2, 1); Put(p, On + Mins(onTime), r, up - 1, 1); Put(p, Fly + Mins(st.Task != null ? st.Task.Time : st.Time), r, up, 1);
      if (!lesson) { bool analog = st.Kind == 2; string own = analog ? "R4  5769 MHz" : "CH 4     " + N(Math.Round(50*Math.Clamp(st.Signal*1.15, 0.05, 1))) + " Mbps     " + (st.Lag == 0 ? "no delay" : N(st.Lag) + " ms") + "     " + N(st.Fps) + " fps"; p.Text(own, w/2, h - 15, 14, Ui.Text, 0, Style.Plain, true); } // the goggles' own line
    }
    void PaintStats(Pen p) {
      float c = cols/2f, y = rows/2f - 5; Put(p, "--- STATS ---", c, y++, 0); var l = new (string, string)[] { ("ON TIME", Mins(onTime)), ("FLY TIME", Mins(airFor)), ("MAX SPEED", N(topSpeed) + Kmh), ("MAX ALTITUDE", N(topHigh) + Metre), ("MAX DISTANCE", N(topFar) + Metre), ("MIN BATTERY", N(lowCell, 2) + Volts), ("MAX CURRENT", N(topAmp) + Amps), ("USED", N(st.UsedMah) + Mah) };
      foreach (var (a, b) in l) { Put(p, a, c - 11, y); Put(p, b, c + 10, y++, 1); }
    }

    void PaintMoving(Pen p) {
      if (!Osd || Stats || p.C == null) return; float c = cols/2f, m = rows/2f; float lx = w/2, ly = h/2; bool free = st.Task == null, plain = Race == null && Game == null; var white = Colors.White;
      if (plain && Lesson == null) { bool wide = cols > 40; Compass(p, c, 1); if (free) Way(p, c, wide ? 2 : 3); }
      if (!st.Crashed && list.Count == 0) foreach (int k in new[] { -1, 1 }) for (int i = -3; i <= 3; i++) Put(p, i == 0 ? (k < 0 ? ">" : "<") : Dash.ToString(), c + k*7 - 0.5f, m + i - 0.5f); foreach (int k in new[] { -1, 1 }) p.Stroke(p.At(lx + k*cw*0.35f, ly), p.At(lx + k*cw*1.25f, ly), 3, white, true); p.Fill(lx - 4, ly - 4, 8, 8, Colors.Black); p.Fill(lx - 2.5f, ly - 2.5f, 5, 5, white); // the cross in the middle and the marks at both sides
      if (!st.Crashed) { double pitch = Math.Clamp(st.Pitch, -20, 20)*25/20, roll = Math.Clamp(st.Roll, -40, 40)*10; if (Math.Abs(st.Roll) > 90) pitch = -pitch; for (int x = -4; x <= 4; x++) { int y = (int)Math.Round(-roll*x/64 + pitch); if (x == 0 && Math.Abs(y) < 3) continue; float q = ly + y*ch/9; p.Stroke(p.At(lx + (x - 0.42f)*cw, q), p.At(lx + (x + 0.42f)*cw, q), 3, white, true); } } // the horizon in nine pieces that move in steps of a ninth of a line, to 20 degrees of pitch and 40 of roll, as Betaflight draws it
      float side = cols > 40 ? 9.5f : 9; Put(p, N(st.Speed) + Kmh, c - side, m - 0.5f, 1); Put(p, N(Math.Max(-99, st.Height), st.Height < 99.5 ? 1 : 0) + Metre, c + side - 1, m - 0.5f); if (Math.Abs(st.Climb) > 0.25) Put(p, (st.Climb > 0 ? Up : Down) + N(Math.Abs(st.Climb), 1), c + side - 1, m + 0.5f); if (wash > 0) Put(p, "PROP WASH", c, m + 3.5f, 0);
    }
    // nine places of a ribbon of 16: N . | . E . | . S …
    void Compass(Pen p, float c, float row) { const string ring = "N-|-E-|-S-|-W-|-"; int at = (int)Math.Round(st.Heading/22.5); for (int i = -4; i <= 4; i++) { char q = ring[((at + i)%16 + 16)%16]; Put(p, (q == '-' ? Dash : q == '|' ? Tick_ : q).ToString(), c + i - 0.5f, row); } }
    // home: an arrow in sixteen directions, and how far
    void Way(Pen p, float c, float row) {
      string t = N(st.Distance) + Metre; Put(p, t, c + 0.6f, row, 0); if (st.Distance < 3 || !double.IsFinite(st.HomeTurn)) return; double a = Math.Round(st.HomeTurn/(Math.PI/8))*Math.PI/8; float cs = (float)Math.Cos(a), sn = (float)Math.Sin(a), x = ox + (c + 0.6f - t.Length/2f - 0.7f)*cw, y = (row + 0.5f)*ch, k = ch/36;
      var mid = p.At(x, y); for (int pass = 0; pass < 2; pass++) { for (int i = 0; i < 4; i++) { Vector2 v = homeShape[i]*p.S*k; ring[i] = mid + new Vector2(v.X*cs - v.Y*sn, v.X*sn + v.Y*cs); } ring[4] = ring[0]; if (pass == 0) p.C.DrawPolyline(ring, Colors.Black, 6*p.S*k, true); else { Array.Copy(ring, tip, 4); p.C.DrawColoredPolygon(tip, Colors.White); } }
    }
    static readonly Vector2[] homeShape = { new Vector2(0, -12), new Vector2(9, 10), new Vector2(0, 4), new Vector2(-9, 10) };
  }

  // The letters: 5 x 7 dots doubled, units in small letters, symbols; each in a field of 12 x 18 with a black edge.
  static class Dots {
    const int A = 12, B = 18, Up = 4, Row = 16; static ImageTexture sheet; public static Texture2D Sheet { get { return sheet ??= Make(); } }
    public static int Index(char c) { return c >= ' ' && c <= 'Z' ? c - ' ' : c >= '\uE000' && c <= '\uE018' ? 59 + (c - '\uE000') : c == '\u00b0' ? 7 : 0; }
    public static Rect2 Place(int i) { return new Rect2(i%Row*A*Up, i/Row*B*Up, A*Up, B*Up); }
    const string Font = "0000000000" + "00005F0000" + "0007000700" + "147F147F14" + "242A7F2A12" + "2313086462" + "3649562050" + "0006090906" + "001C224100" + "0041221C00" + "2A1C7F1C2A" + "08083E0808" + "0080703000" + "0808080808" + "0000606000" + "2010080402" // space .. /   (the place of ' is a degree sign)
      + "3E5149453E" + "00427F4000" + "7249494946" + "2141494D33" + "1814127F10" + "2745454539" + "3C4A494931" + "4121110907" + "3649494936" + "464949291E" + "0000140000" + "0040340000" + "0008142241" + "1414141414" + "0041221408" + "0201590906" // 0 .. ?
      + "3E415D594E" + "7C1211127C" + "7F49494936" + "3E41414122" + "7F4141413E" + "7F49494941" + "7F09090901" + "3E41415173" + "7F0808087F" + "00417F4100" + "2040413F01" + "7F08142241" + "7F40404040" + "7F021C027F" + "7F0408107F" + "3E4141413E" + "7F09090906" + "3E4151215E" + "7F09192946" + "2649494932" + "03017F0103" + "3F4040403F" + "1F2040201F" + "3F4038403F" + "6314081463" + "0304780403" + "6159494D43"; // @ .. Z
    static readonly Dictionary<char, string> small = new Dictionary<char, string> { ['K'] = "101101110101101", ['M'] = "101111111101101", ['H'] = "101101111101101", ['/'] = "001001010100100", ['V'] = "101101101101010", ['A'] = "010101111101101", ['R'] = "110101110101101", ['T'] = "111010010010010", ['L'] = "100100100100111", ['Q'] = "111101101111001", ['O'] = "111101101101111", ['N'] = "111101101101101", ['F'] = "111100110100100", ['Y'] = "101101010010010", ['C'] = "111100100100111", ['E'] = "111100110100111", ['D'] = "110101101101110", ['B'] = "110101110101110" };

    static ImageTexture Make() {
      int n = 59 + 25, high = (n + Row - 1)/Row; var im = Image.CreateEmpty(Row*A*Up, high*B*Up, false, Image.Format.Rgba8); im.Fill(new Color(0, 0, 0, 0));
      for (int i = 1; i < n; i++) { var d = new bool[A, B]; if (i < 59) { for (int x = 0; x < 5; x++) { int bits = Convert.ToInt32(Font.Substring(i*10 + x*2, 2), 16); for (int y = 0; y < 8; y++) if ((bits >> y & 1) != 0) for (int q = 0; q < 4; q++) d[1 + 2*x + (q & 1), 2 + 2*y + (q >> 1)] = true; } } else Symbol(i - 59, d);
        for (int y = 0; y < B; y++) for (int x = 0; x < A; x++) { bool on = d[x, y], near = on; for (int q = 0; q < 9 && !near; q++) { int a = x + q%3 - 1, b = y + q/3 - 1; near = a >= 0 && b >= 0 && a < A && b < B && d[a, b]; } if (near) im.FillRect(new Rect2I((i%Row*A + x)*Up, (i/Row*B + y)*Up, Up, Up), on ? Colors.White : Colors.Black); } }
      im.GenerateMipmaps(); return ImageTexture.CreateFromImage(im);
    }
    static void Letter(bool[,] d, char c) { for (int x = 0; x < 5; x++) { int bits = Convert.ToInt32(Font.Substring((c - ' ')*10 + x*2, 2), 16); for (int y = 0; y < 7; y++) if ((bits >> y & 1) != 0) d[2 + x, 9 + y] = true; } } // a unit of one letter, half as large as the figures
    static void Word(bool[,] d, string s, int y) { int x0 = Math.Max(0, (A - (4*s.Length - 1) + 1)/2); for (int i = 0; i < s.Length; i++) for (int q = 0; q < 15; q++) if (small[s[i]][q] == '1' && x0 + 4*i + q%3 < A) d[x0 + 4*i + q%3, y + q/3] = true; }
    static void Box(bool[,] d, int x0, int y0, int x1, int y1) { for (int y = y0; y <= y1; y++) for (int x = x0; x <= x1; x++) d[x, y] = true; }
    static void Symbol(int k, bool[,] d) {
      if (k < 7) { Box(d, 4, 1, 7, 2); for (int y = 3; y <= 16; y++) { d[2, y] = d[9, y] = true; } Box(d, 2, 3, 9, 3); Box(d, 2, 16, 9, 16); if (k > 0) Box(d, 4, 16 - 2*k, 7, 15); return; } // battery with 0 .. 6 bars
      switch (k) {
        case 7: Word(d, "KM", 4); Word(d, "/H", 11); break; case 8: Letter(d, 'M'); break; case 9: Letter(d, 'V'); break; case 10: Letter(d, 'A'); break; case 11: Word(d, "MA", 4); Word(d, "H", 11); break; case 12: Word(d, "LQ", 7); break;
        case 13: for (int i = 0; i < 4; i++) { d[2 + i, 2 + i] = d[9 - i, 2 + i] = true; } Box(d, 2, 2, 9, 2); Box(d, 5, 2, 6, 14); break; /* antenna */ case 14: Word(d, "TH", 4); Word(d, "R", 11); break; case 15: Word(d, "ON", 7); break; case 16: Word(d, "FL", 4); Word(d, "Y", 11); break; case 17: Word(d, "AL", 4); Word(d, "T", 11); break;
        case 18: case 19: for (int i = 0; i < 5; i++) { int y = k == 18 ? 3 + i : 14 - i; Box(d, 5 - i, y, 6 + i, y); } if (k == 18) Box(d, 5, 8, 6, 14); else Box(d, 5, 3, 6, 9); break; /* up, down */ case 20: Word(d, "CE", 4); Word(d, "L", 11); break; case 21: Word(d, "DB", 4); Word(d, "M", 11); break;
        case 22: Box(d, 2, 8, 9, 9); break; /* dash */ case 23: Box(d, 5, 5, 6, 12); break; case 24: Box(d, 5, 4, 6, 9); Box(d, 5, 9, 9, 10); break;
      }
    }
  }
}
