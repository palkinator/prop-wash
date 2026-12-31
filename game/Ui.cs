// Drawing tools shared by Hud.cs and Menu.cs, taken over from Orbital Rigger. Everything is drawn by hand so that it stays sharp at
// any window size. Positions are in design units on a 1280 x 720 canvas and are scaled to the window (Pen).
namespace Wash {
  using System; using System.Collections.Generic; using System.Globalization; using Godot;

  public static class Ui {
    public static readonly Color Plate = new Color(0.055f, 0.063f, 0.060f, 0.76f), Line = new Color(1, 1, 1, 0.17f), Track = new Color(1, 1, 1, 0.14f), Edge = new Color(0.02f, 0.03f, 0.03f, 0.9f); // Edge: around text that has no box behind it
    public static readonly Color Text = new Color(0.93f, 0.94f, 0.92f), Dim = new Color(0.68f, 0.70f, 0.69f), Off = new Color(0.68f, 0.70f, 0.69f, 0.55f), Dark = new Color(0.03f, 0.05f, 0.06f);
    public static readonly Color Accent = new Color(0.45f, 0.80f, 0.90f), Amber = new Color(1.0f, 0.74f, 0.25f), Red = new Color(1.0f, 0.42f, 0.36f);
    public static readonly string[] Modes = { "Acro", "Angle", "Free" }, ModeCaps = { "ACRO", "ANGLE", "FREE" };
    public static Font Reg, Bold; static readonly Dictionary<(string, int, int, int, bool), string[]> wraps = new Dictionary<(string, int, int, int, bool), string[]>();

    public static void Init() { if (Reg != null) return; Reg = Face(400); Bold = Face(600); }
    static Font Face(int weight) {
      var f = new SystemFont { FontNames = new[] { "Bahnschrift", "Segoe UI", "Arial" }, FontWeight = weight, Antialiasing = TextServer.FontAntialiasing.Gray, Hinting = TextServer.Hinting.Light, SubpixelPositioning = TextServer.SubpixelPositioning.Disabled };
      // digits of equal width, so numbers don't jump while they change
      var v = new FontVariation { BaseFont = f, OpentypeFeatures = new Godot.Collections.Dictionary { { TextServerManager.GetPrimaryInterface().NameToTag("tnum"), 1 } } };
      v.SetCacheCapacity(1500, 16); return v; // the default keeps too few laid-out strings, then most of the drawing time goes into laying out the same text again
    }
    public static float Width(string t, int px, bool bold = false) { return string.IsNullOrEmpty(t) ? 0 : (bold ? Bold : Reg).GetStringSize(t, HorizontalAlignment.Left, -1, px).X; }

    // Breaks text into at most 'max' lines of the given pixel width; what doesn't fit ends in "...". Results are remembered.
    public static string[] Wrap(string text, int px, float width, int max = 99, bool bold = false) {
      if (string.IsNullOrEmpty(text)) return Array.Empty<string>(); text = Words.Of(text); var key = (text, px, (int)width, max, bold); string[] done; if (wraps.TryGetValue(key, out done)) return done;
      var lines = new List<string>();
      foreach (var para in text.Replace("\r", "").Split('\n')) {
        string line = "";
        foreach (var word in para.Split(' ', StringSplitOptions.RemoveEmptyEntries)) {
          string w = word, longer = line.Length == 0 ? w : line + " " + w; if (Width(longer, px, bold) <= width) { line = longer; continue; }
          if (line.Length > 0) lines.Add(line);
          while (Width(w, px, bold) > width && w.Length > 1) { int n = w.Length - 1; while (n > 1 && Width(w.Substring(0, n), px, bold) > width) n--; lines.Add(w.Substring(0, n)); w = w.Substring(n); } // one endless word
          line = w;
        }
        lines.Add(line);
      }
      if (lines.Count > max) { string last = lines[max - 1] + " " + lines[max]; lines.RemoveRange(max, lines.Count - max); while (last.Length > 1 && Width(last + "...", px, bold) > width) last = last.Substring(0, last.Length - 1); lines[max - 1] = last.TrimEnd() + "..."; }
      if (wraps.Count > 400) wraps.Clear(); return wraps[key] = lines.ToArray();
    }
    public static string F(double v, int dec) { return double.IsFinite(v) ? v.ToString(dec == 0 ? "0" : dec == 1 ? "0.0" : "0.00", CultureInfo.InvariantCulture) : "--"; }
    // 1:02.34, for races; hundredths are cut off, not rounded, as on a real race clock
    public static string Lap(double t) { if (!double.IsFinite(t) || t < 0) return "--"; long c = (long)Math.Min(t*100 + 1e-6, 35999999); return c/6000 + ":" + (c/100%60).ToString("00", CultureInfo.InvariantCulture) + "." + (c%100).ToString("00", CultureInfo.InvariantCulture); }
    public static string Diff(double d) { return double.IsFinite(d) ? (d < 0 ? "\u2212" : "+") + F(Math.Abs(d), 2) : ""; } // -0.35, +1.20
    public static string Nth(int n) { return n + (n%100 is 11 or 12 or 13 ? "th" : (n%10) switch { 1 => "st", 2 => "nd", 3 => "rd", _ => "th" }); }
    public static readonly string[] Medals = { "No medal", "Bronze", "Silver", "Gold" }; static readonly Color[] metal = { Line, new Color(0.80f, 0.54f, 0.34f), new Color(0.80f, 0.83f, 0.84f), Amber }; public static Color Metal(int m) { return metal[Math.Clamp(m, 0, 3)]; }
    public static string Clock(double t) { long s = double.IsFinite(t) && t > 0 ? (long)Math.Min(t, 359999) : 0; return s/60 + ":" + (s%60).ToString("00", CultureInfo.InvariantCulture); }
  }

  public class Num { // text of a number, remade only when the shown digits change
    long k = long.MinValue; int d; string t; public string Get(double v, int dec, string unit = "", bool sign = false) {
      double p = dec == 0 ? 1 : dec == 1 ? 10 : 100; long n = double.IsFinite(v) ? (long)Math.Round(Math.Clamp(v, -1e9, 1e9)*p) : long.MaxValue; if (n == k && dec == d) return t;
      k = n; d = dec; return t = n == long.MaxValue ? "--" : (n < 0 ? "\u2212" : sign && n > 0 ? "+" : "") + Ui.F(Math.Abs(n/p), dec) + unit; } }

  // Draws in design units with pixel-exact edges. With C == null it draws nothing, which Menu uses to find out where things are.
  public readonly struct Pen {
    public readonly CanvasItem C; public readonly float S, X0, Y0;
    public Pen(CanvasItem c, float s, float x0 = 0, float y0 = 0) { C = c; S = s; X0 = x0; Y0 = y0; }
    public float Hair { get { return Mathf.Max(1, Mathf.Round(S)); } }
    public int Px(float size) { return Mathf.Max(1, Mathf.RoundToInt(size*S)); }
    public Vector2 At(float x, float y) { return new Vector2(Mathf.Round(X0 + x*S), Mathf.Round(Y0 + y*S)); }
    public Rect2 Rect(float x, float y, float w, float h) { Vector2 a = At(x, y), b = At(x + w, y + h); return new Rect2(a, new Vector2(Mathf.Max(1, b.X - a.X), Mathf.Max(1, b.Y - a.Y))); }
    public void Fill(float x, float y, float w, float h, Color c) { if (C != null) C.DrawRect(Rect(x, y, w, h), c); }
    public void HLine(float x, float y, float w, Color c) { if (C == null) return; Vector2 a = At(x, y), b = At(x + w, y); C.DrawRect(new Rect2(a, new Vector2(b.X - a.X, Hair)), c); }
    public void VLine(float x, float y, float h, Color c) { if (C == null) return; Vector2 a = At(x, y), b = At(x, y + h); C.DrawRect(new Rect2(a, new Vector2(Hair, b.Y - a.Y)), c); }
    public void Box(float x, float y, float w, float h, Color c) { // thin frame along the inside of the rectangle
      if (C == null) return; Rect2 r = Rect(x, y, w, h); float t = Hair;
      C.DrawRect(new Rect2(r.Position, new Vector2(r.Size.X, t)), c); C.DrawRect(new Rect2(r.Position.X, r.End.Y - t, r.Size.X, t), c);
      C.DrawRect(new Rect2(r.Position.X, r.Position.Y + t, t, r.Size.Y - 2*t), c); C.DrawRect(new Rect2(r.End.X - t, r.Position.Y + t, t, r.Size.Y - 2*t), c);
    }
    // y is the middle of the capital letters; align: -1 starts at x, 0 centred on x, 1 ends at x. Returns the width in design units.
    public float Text(string t, float x, float y, float size, Color c, int align = -1, bool bold = false, bool edge = false) {
      if (C == null || string.IsNullOrEmpty(t)) return 0; t = Words.Of(t); int px = Px(size); Vector2 p = At(x, y); p.Y = Mathf.Round(Y0 + y*S + px*0.35f); float w = Ui.Width(t, px, bold);
      if (align >= 0) p.X = Mathf.Round(p.X - w*(align == 0 ? 0.5f : 1f)); Font f = bold ? Ui.Bold : Ui.Reg;
      if (edge) C.DrawStringOutline(f, p, t, HorizontalAlignment.Left, -1, px, Mathf.Max(4, Mathf.RoundToInt(px*0.28f)), Ui.Edge);
      C.DrawString(f, p, t, HorizontalAlignment.Left, -1, px, c); return w/S;
    }
    public float Osd(string t, float x, float y, float size, Color c, int align = -1) { return Text(t, x, y, size, c, align, true, true); } // for text straight on the picture: always bold, thin strokes drown in a bright sky
    // three plain marks, x = left edge of the first, y = middle; and one mark in the colour of a medal
    public void Stars(float x, float y, float size, int n) { for (int i = 0; i < 3; i++) { float a = x + i*size*1.45f; if (i < n) Fill(a, y - size/2, size, size, Ui.Accent); else Box(a, y - size/2, size, size, Ui.Off); } }
    public void Medal(float x, float y, float size, int m) { if (m > 0) Fill(x - size/2, y - size/2, size, size, Ui.Metal(m)); else Box(x - size/2, y - size/2, size, size, Ui.Line); }
    public string[] Wrap(string t, float size, float w, int max = 99, bool bold = false) { return Ui.Wrap(t, Px(size), w*S, max, bold); }
    public string Fit(string t, float size, float w, bool bold = false) { var l = Wrap(t, size, w, 1, bold); return l.Length > 0 ? l[0] : ""; }
    // wrapped paragraph, y = middle of the first line; returns the y below it
    public float Para(string t, float x, float y, float w, float size, float step, Color c, int max = 99, bool bold = false) { foreach (var l in Wrap(t, size, w, max, bold)) { Text(l, x, y, size, c, -1, bold); y += step; } return y; }
    // line between two points in pixels, with a dark edge when it lies straight on the picture
    public void Stroke(Vector2 a, Vector2 b, float wide, Color c, bool edge = false) { if (C == null) return; float w = Mathf.Max(1.4f, wide*S); if (edge) { Vector2 d = (b - a).Normalized()*Mathf.Max(1, S); C.DrawLine(a - d, b + d, Ui.Edge, w + 2*Mathf.Max(1, S), true); } C.DrawLine(a, b, c, w, true); }
  }

  public partial class HudPane : Control { // one independently redrawn part of the HUD
    public Action<Pen> Paint; public double Every, Age, Spent; public float S = 1; // Every: seconds between redraws, 0 = every frame; Spent: seconds spent drawing, for the performance test
    public HudPane() { MouseFilter = MouseFilterEnum.Ignore; }
    public void Place(float x, float y, float w, float h, float s) { S = s; Position = new Vector2(Mathf.Round(x*s), Mathf.Round(y*s)); Size = new Vector2(Mathf.Round(w*s), Mathf.Round(h*s)); QueueRedraw(); }
    public void Tick(double dt) { if (!Visible) return; Age += dt; if (Age < Every) return; Age = Age > 2*Every ? 0 : Age - Every; QueueRedraw(); }
    public override void _Draw() { long t = System.Diagnostics.Stopwatch.GetTimestamp(); Paint?.Invoke(new Pen(this, S)); Spent += System.Diagnostics.Stopwatch.GetElapsedTime(t).TotalSeconds; }
  }
}
