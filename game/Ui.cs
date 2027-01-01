// Drawing tools shared by Hud.cs and Menu.cs, taken over from Orbital Rigger. Everything is drawn by hand so that it stays sharp at
// any window size. Positions are in design units on a 1280 x 720 canvas and are scaled to the window (Pen).
namespace Wash {
  using System; using System.Collections.Generic; using System.Globalization; using Godot;

  public static class Ui {
    public static readonly Color Plate = new Color(0.055f, 0.063f, 0.060f, 0.76f), Line = new Color(1, 1, 1, 0.17f), Track = new Color(1, 1, 1, 0.14f), Edge = new Color(0.02f, 0.03f, 0.03f, 0.9f); // Edge: around text that has no box behind it
    public static readonly Color Text = new Color(0.93f, 0.94f, 0.92f), Dim = new Color(0.68f, 0.70f, 0.69f), Off = new Color(0.68f, 0.70f, 0.69f, 0.55f), Dark = new Color(0.03f, 0.05f, 0.06f);
    public static readonly Color Accent = new Color(0.45f, 0.80f, 0.90f), Amber = new Color(1.0f, 0.74f, 0.25f), Red = new Color(1.0f, 0.42f, 0.36f);
    public static readonly string[] Modes = { "Acro", "Angle", "Free" }, ModeCaps = { "ACRO", "ANGLE", "FREE" };
    static readonly Dictionary<(string, int, int, int, int), string[]> wraps = new Dictionary<(string, int, int, int, int), string[]>();

    // ---------- the fonts, one for every job ----------
    // All but the one of the menus lie in game/fonts and may be passed on with the game (licence OFL, see docs/FONTS.txt). Size makes them look equally large, Cap is the height of a capital letter.
    sealed class Kind { public Font F; public float Size = 1, Cap = 0.7f; } static Kind[] kinds;
    public static void Init() {
      if (kinds != null) return; var k = new Kind[11];
      k[Style.Plain.N] = new Kind { F = Ready(Windows(400)) }; k[Style.Bold.N] = new Kind { F = Ready(Windows(600)) };
      k[Style.Title.N] = new Kind { F = Ready(File("BarlowCondensed-ExtraBoldItalic")), Size = 1.1f }; k[Style.Head.N] = new Kind { F = Ready(File("Oswald"), 500), Cap = 0.81f };
      k[Style.Body.N] = new Kind { F = Ready(File("IBMPlexSans"), 400) }; k[Style.Strong.N] = new Kind { F = Ready(File("IBMPlexSans"), 600) }; k[Style.Table.N] = new Kind { F = Ready(File("IBMPlexMono-Medium")) };
      k[Style.Fly.N] = new Kind { F = Ready(File("ShareTechMono-Regular"), 0, 0, 0.35f), Size = 1.04f }; // a little fatter than it is drawn: thin strokes drown in a bright sky
      k[Style.Call.N] = new Kind { F = Ready(File("SairaCondensed-Bold"), 0, 0.2f), Size = 1.1f, Cap = 0.69f }; k[0] = k[Style.Plain.N]; k[1] = k[Style.Bold.N]; kinds = k;
    }
    static Font Windows(int weight) { return new SystemFont { FontNames = new[] { "Bahnschrift", "Segoe UI", "Arial" }, FontWeight = weight, Antialiasing = TextServer.FontAntialiasing.Gray, Hinting = TextServer.Hinting.Light, SubpixelPositioning = TextServer.SubpixelPositioning.Disabled }; }
    public static FontFile File(string name) { var f = GD.Load<FontFile>("res://game/fonts/" + name + ".ttf"); f.Antialiasing = TextServer.FontAntialiasing.Gray; f.Hinting = TextServer.Hinting.Light; f.SubpixelPositioning = TextServer.SubpixelPositioning.Disabled; return f; }
    public static FontVariation Ready(Font f, int weight = 0, float slant = 0, float fat = 0) {
      // digits of equal width, so numbers don't jump while they change
      var ts = TextServerManager.GetPrimaryInterface(); var v = new FontVariation { BaseFont = f, OpentypeFeatures = new Godot.Collections.Dictionary { { ts.NameToTag("tnum"), 1 } } };
      if (weight > 0) v.VariationOpentype = new Godot.Collections.Dictionary { { ts.NameToTag("wght"), weight } }; if (slant != 0) v.VariationTransform = new Transform2D(new Vector2(1, slant), new Vector2(0, 1), Vector2.Zero); v.VariationEmbolden = fat;
      v.SetCacheCapacity(1500, 16); return v; // the default keeps too few laid-out strings, then most of the drawing time goes into laying out the same text again
    }
    // A text that names no font: headlines are bold and large or all in capitals, figures are a number with its unit; everything else has the font of the menus
    public static Style Pick(string t, float size, Style f) { return f.N > 1 ? f : Figure(t) ? Style.Table : f.N == 1 && (size > 23 || Capitals(t)) ? Style.Head : f.N == 1 ? Style.Bold : Style.Plain; }
    static bool Capitals(string t) { int n = 0; foreach (char c in t) { if (char.IsLower(c)) return false; if (char.IsUpper(c)) n++; } return n > 1; }
    static bool Figure(string t) {
      int i = 0, n = t.Length; if (i < n && t[i] is '+' or '-' or '\u2212') i++; if (i >= n || !char.IsAsciiDigit(t[i])) return t is "--" or "\u2013"; while (i < n && (char.IsAsciiDigit(t[i]) || t[i] is '.' or ':' or ' ')) i++;
      if (n - i > 6) return false; for (; i < n; i++) if (!char.IsLetter(t[i]) && !(t[i] is '%' or '\u00b0' or '/')) return false; return true;
    }
    public static Font Of(Style f) { return kinds[f.N].F; } public static float Cap(Style f) { return kinds[f.N].Cap; } public static int Px(Style f, int px) { return Mathf.Max(1, Mathf.RoundToInt(px*kinds[f.N].Size)); }
    public static float Width(string t, int px, Style f) { return string.IsNullOrEmpty(t) ? 0 : Of(f).GetStringSize(t, HorizontalAlignment.Left, -1, Px(f, px)).X; }

    // Breaks text into at most 'max' lines of the given pixel width; what doesn't fit ends in "...". Results are remembered.
    public static string[] Wrap(string text, int px, float width, int max, Style face) {
      if (string.IsNullOrEmpty(text)) return Array.Empty<string>(); text = Words.Of(text); var key = (text, px, (int)width, max, face.N); string[] done; if (wraps.TryGetValue(key, out done)) return done;
      var lines = new List<string>();
      foreach (var para in text.Replace("\r", "").Split('\n')) {
        string line = "";
        foreach (var word in para.Split(' ', StringSplitOptions.RemoveEmptyEntries)) {
          string w = word, longer = line.Length == 0 ? w : line + " " + w; if (Width(longer, px, face) <= width) { line = longer; continue; }
          if (line.Length > 0) lines.Add(line);
          while (Width(w, px, face) > width && w.Length > 1) { int n = w.Length - 1; while (n > 1 && Width(w.Substring(0, n), px, face) > width) n--; lines.Add(w.Substring(0, n)); w = w.Substring(n); } // one endless word
          line = w;
        }
        lines.Add(line);
      }
      if (lines.Count > max) { string last = lines[max - 1] + " " + lines[max]; lines.RemoveRange(max, lines.Count - max); while (last.Length > 1 && Width(last + "...", px, face) > width) last = last.Substring(0, last.Length - 1); lines[max - 1] = last.TrimEnd() + "..."; }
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

  public readonly struct Style { // the job of a text, which decides its font (Ui.Init)
    public readonly int N; Style(int n) { N = n; } public static implicit operator Style(bool bold) { return new Style(bold ? 1 : 0); } // 0, 1: not said, only bold or not
    public static readonly Style Plain = new Style(2), Bold = new Style(3), Title = new Style(4), Head = new Style(5), Body = new Style(6), Strong = new Style(7), Table = new Style(8), Fly = new Style(9), Call = new Style(10);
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
    // y is the middle of the capital letters; align: -1 starts at x, 0 centred on x, 1 ends at x. Returns the width in design units. 'face' may also be true or false for bold or not, see Ui.Pick
    public float Text(string t, float x, float y, float size, Color c, int align = -1, Style face = default, bool edge = false) {
      if (C == null || string.IsNullOrEmpty(t)) return 0; t = Words.Of(t); Style f = Ui.Pick(t, size, face); int px = Px(size), fx = Ui.Px(f, px); Vector2 p = At(x, y); p.Y = Mathf.Round(Y0 + y*S + fx*Ui.Cap(f)/2); float w = Ui.Width(t, px, f);
      if (align >= 0) p.X = Mathf.Round(p.X - w*(align == 0 ? 0.5f : 1f)); Font font = Ui.Of(f);
      if (edge) C.DrawStringOutline(font, p, t, HorizontalAlignment.Left, -1, fx, Mathf.Max(4, Mathf.RoundToInt(fx*0.28f)), Ui.Edge);
      C.DrawString(font, p, t, HorizontalAlignment.Left, -1, fx, c); return w/S;
    }
    public float Say(string t, float x, float y, float size, Color c, int align = -1) { return Text(t, x, y, size, c, align, Style.Body); } // descriptions and advice
    // for text straight on the picture: calls in the middle, figures at the sides
    public float Osd(string t, float x, float y, float size, Color c, int align = -1) { return Text(t, x, y, size, c, align, align == 0 ? Style.Call : Style.Fly, true); }
    public float Call(string t, float x, float y, float size, Color c, int align = -1) { return Text(t, x, y, size, c, align, Style.Call, true); }
    public float Width(string t, float size, Style face = default) { return string.IsNullOrEmpty(t) ? 0 : Ui.Width(t, Px(size), Ui.Pick(t, size, face))/S; }
    // three plain marks, x = left edge of the first, y = middle; and one mark in the colour of a medal
    public void Stars(float x, float y, float size, int n) { for (int i = 0; i < 3; i++) { float a = x + i*size*1.45f; if (i < n) Fill(a, y - size/2, size, size, Ui.Accent); else Box(a, y - size/2, size, size, Ui.Off); } }
    public void Medal(float x, float y, float size, int m) { if (m > 0) Fill(x - size/2, y - size/2, size, size, Ui.Metal(m)); else Box(x - size/2, y - size/2, size, size, Ui.Line); }
    public string[] Wrap(string t, float size, float w, int max = 99, Style face = default) { return string.IsNullOrEmpty(t) ? Array.Empty<string>() : Ui.Wrap(t, Px(size), w*S, max, Ui.Pick(t, size, face)); }
    public string Fit(string t, float size, float w, Style face = default) { var l = Wrap(t, size, w, 1, face); return l.Length > 0 ? l[0] : ""; }
    // wrapped paragraph, y = middle of the first line; returns the y below it
    public float Para(string t, float x, float y, float w, float size, float step, Color c, int max = 99, bool bold = false) { Style f = !bold ? Style.Body : size > 23 ? Style.Head : Style.Strong; foreach (var l in Wrap(t, size, w, max, f)) { Text(l, x, y, size, c, -1, f); y += step; } return y; }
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
