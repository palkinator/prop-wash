// The page of the races: all courses on the left; map, times and the start of the chosen one on the right.
namespace Wash {
  using System; using System.Collections.Generic; using System.Globalization; using System.Linq; using Godot;

  public partial class Menu {
    int course; static readonly string[] raceWays = { "Acro", "Angle" };
    void OpenRaces(string at = null) { int i = Courses.All.FindIndex(c => c.Id == at); if (i >= 0) course = i; Sub(Page.Races); focus = Math.Clamp(course, 0, Math.Max(0, Courses.All.Count - 1)); follow = true; Build(); }
    static string NextCourse(string id) { int i = Courses.All.FindIndex(c => c.Id == id); return i >= 0 && i + 1 < Courses.All.Count ? Courses.All[i + 1].Id : null; }

    void RacesPage(Pen p) {
      var all = Courses.All; int n = all.Count; const float x = 40, y = 100, w = 556, h = 534; Title(p, "RACES", "The other drones are recorded flights, you cannot hit them."); if (n == 0) { Button(p, x, 648, 140, "Back", 0, Return); return; } course = Math.Clamp(course, 0, n - 1);
      const float cl = 236, cn = 330, cm = 408, ca = 466, cb = 516; p.Text("COURSE", x + 16, 84, 13, Ui.Dim, -1, true); p.Text("LEVEL", x + cl, 84, 13, Ui.Dim, -1, true); p.Text("LAPS", x + cn, 84, 13, Ui.Dim, -1, true); p.Text("LAP", x + cm - 26, 84, 13, Ui.Dim, -1, true); p.Text("ACRO", x + ca - 14, 84, 13, Ui.Dim, -1, true); p.Text("ANGLE", x + cb - 8, 84, 13, Ui.Dim, -1, true); p.HLine(x, 97, w, Ui.Line);
      int from, to; float step; Roll(p, x, y, w, h, n, course, out from, out to, out step); if (n*40 < h) { step = 40; from = 0; to = n; }
      for (int i = 0; i < n; i++) {
        int k = i; var c = all[i]; float ly = y + (i - from)*step, m = ly + step/2; if (!Entry(p, x, ly, w, step - 1, i, i >= from && i < to, i == course, () => course = k, () => Compete(c.Id, Settings.RaceMode))) continue;
        p.Text(p.Fit(c.Name, 16, cl - 26), x + 16, m, 16, Ui.Text); for (int j = 0; j < 5; j++) p.Fill(x + cl + j*9, m - 6, 5, 12, j < c.Level ? Ui.Text : Ui.Track); p.Text(c.Laps.ToString(CultureInfo.InvariantCulture), x + cn, m, 16, Ui.Text); p.Text(Ui.F(c.Length, 0) + " m", x + cm + 24, m, 16, Ui.Text, 1);
        p.Medal(x + ca - 2, m, 12, Mine(c.Id, Mode.Acro).Medal); p.Medal(x + cb + 6, m, 12, Mine(c.Id, Mode.Angle).Medal);
      }
      door[0] = course; Button(p, x, 648, 140, "Back", n, Return);

      var o = all[course]; p.Text(p.Fit(o.Name, 24, W, true), X2, 84, 24, Ui.Text, -1, true); float my = p.Para(o.Text ?? "", X2, 112, W, 15, 21, Ui.Text, 3) - 1; Map(p, o, X2, my, W, 422 - my);
      float q = 442; const float c1 = 276; p.Text("MEDAL TIMES", X2, q, 14, Ui.Dim, -1, true); p.HLine(X2, q + 13, 232, Ui.Line); for (int i = 3; i >= 1; i--) { float ly = q + 30 + (3 - i)*23; p.Medal(X2 + 6, ly, 12, i); p.Text(Ui.Medals[i], X2 + 24, ly, 15, Ui.Text); p.Text(Ui.Lap(o.Goal(i, Settings.RaceMode)), X2 + 232, ly, 15, Ui.Text, 1); }
      p.Text("YOUR BEST", X2 + c1, q, 14, Ui.Dim, -1, true); p.HLine(X2 + c1, q + 13, W - c1, Ui.Line);
      for (int m = 0; m < 2; m++) { var b = Mine(o.Id, (Mode)m); float cx = X2 + W - (1 - m)*102; bool any = double.IsFinite(b.Time); Color ink = any ? Ui.Text : Ui.Dim; p.Text(raceWays[m], cx, q, 14, m == (int)Settings.RaceMode ? Ui.Accent : Ui.Dim, 1, true); p.Text(any ? Ui.Lap(b.Time) : "\u2013", cx, q + 30, 15, ink, 1); p.Text(double.IsFinite(b.Lap) ? Ui.Lap(b.Lap) : "\u2013", cx, q + 53, 15, ink, 1); p.Text(b.Medal > 0 ? Ui.Medals[Math.Min(3, b.Medal)] : "\u2013", cx, q + 76, 15, ink, 1); p.Text(b.Place > 0 ? Ui.Nth(b.Place) : "\u2013", cx, q + 99, 15, ink, 1); }
      string[] what = { "Time", "Lap", "Medal", "Place" }; for (int i = 0; i < 4; i++) p.Text(what[i], X2 + c1, q + 30 + i*23, 15, Ui.Dim);
      Action<Mode> way = m => { if (m == Settings.RaceMode) return; Settings.RaceMode = m; Changed(); }; int id = Add(p, new Item { Row = 0, Zone = 1, Adj = d => { if (d < 0 && Settings.RaceMode == Mode.Acro) SetFocus(door[0]); else way(d > 0 ? Mode.Angle : Mode.Acro); }, Ok = () => way(Settings.RaceMode == Mode.Acro ? Mode.Angle : Mode.Acro) }, X2, 0, 0, 0); p.Text("Fly it in", X2, 586, 15, Ui.Dim); Seg(p, id, X2 + 76, 569, 100, 34, raceWays, (int)Settings.RaceMode, i => way((Mode)i));
      door[1] = Button(p, X2, 616, 276, "Race", 1, () => Compete(o.Id, Settings.RaceMode), true, 1);
      Foot(p, "Up, down: choose a course     Enter or push the cap down: race     Right: Acro or Angle     Esc or button 1: back");
    }

    // ---------- map ----------
    class Plan { public readonly List<Vector2> Line = new List<Vector2>(); public readonly List<(Vector2 At, Vector2 Way, string Name)> Gates = new List<(Vector2, Vector2, string)>(); public Vector2 Start, Nose; public Rect2 Box; public int Lead; } // metres, seen from above, y to the south. Lead: points of the line from the start to the first gate
    readonly Dictionary<string, Plan> plans = new Dictionary<string, Plan>();
    Plan PlanOf(CourseInfo info) {
      Plan m; if (plans.TryGetValue(info.Id, out m)) return m; m = new Plan(); plans[info.Id] = m; Course c; try { c = info.Make(); } catch (Exception) { return m; } if (c == null || c.Order.Count == 0) return m;
      Func<V3, Vector2> flat = v => new Vector2((float)v.X, -(float)v.Y); m.Start = flat(c.Start); m.Nose = new Vector2((float)Math.Cos(c.Yaw), -(float)Math.Sin(c.Yaw)); int n = c.Order.Count; var at = c.Order.Select(i => flat(c.Gates[i].At.P)).ToArray(); var way = new Vector2[n];
      for (int i = 0; i < n; i++) { way[i] = flat(c.Gates[c.Order[i]].At.X); if (way[i].Length() < 0.4f) way[i] = Vector2.Zero; else way[i] = way[i].Normalized(); } // a gate that is flown through downwards has no direction on the map
      for (int k = 0; k < n; k++) { if (Enumerable.Range(0, k).Any(i => at[i].DistanceTo(at[k]) < 3)) continue; m.Gates.Add((at[k], way[k], string.Join(", ", Enumerable.Range(k, n - k).Where(i => at[i].DistanceTo(at[k]) < 3).Select(i => (i + 1).ToString(CultureInfo.InvariantCulture))))); } // the same gate again, or one above the other: one mark with all its numbers
      Action<Vector2, Vector2, Vector2, Vector2> leg = (a, u, b, v) => { float l = a.DistanceTo(b)*0.9f; for (int i = 0; i < 16; i++) { float t = i/16f, t2 = t*t, t3 = t2*t; m.Line.Add(a*(2*t3 - 3*t2 + 1) + u*l*(t3 - 2*t2 + t) + b*(3*t2 - 2*t3) + v*l*(t3 - t2)); } };
      leg(m.Start, m.Nose, at[0], way[0]); m.Lead = m.Line.Count; for (int i = 0; i < n - 1; i++) leg(at[i], way[i], at[i+1], way[i+1]); if (info.Laps > 1) leg(at[n-1], way[n-1], at[0], way[0]); m.Line.Add(info.Laps > 1 ? at[0] : at[n-1]);
      m.Box = new Rect2(m.Start, Vector2.Zero); foreach (var v in m.Line) m.Box = m.Box.Expand(v); return m;
    }
    void Map(Pen p, CourseInfo info, float x, float y, float w, float h) {
      p.Fill(x, y, w, h, new Color(0, 0, 0, 0.25f)); p.Box(x, y, w, h, Ui.Line); if (p.C == null) return; var m = PlanOf(info); if (m.Gates.Count == 0) { p.Text("No map", x + 14, y + 20, 14, Ui.Dim); return; }
      const float edge = 30; float k = Math.Min((w - 2*edge)/Math.Max(1, m.Box.Size.X), (h - 2*edge)/Math.Max(1, m.Box.Size.Y)); Vector2 mid = m.Box.GetCenter(); Func<Vector2, Vector2> to = v => p.At(0, 0) + (new Vector2(x + w/2, y + h/2) + (v - mid)*k)*p.S; float wide = Mathf.Max(1.4f, 1.8f*p.S);
      var line = m.Line.Select(to).ToArray(); p.C.DrawPolyline(line[..(m.Lead + 1)], Ui.Off, wide, true); p.C.DrawPolyline(line[m.Lead..], Ui.Dim, wide, true);
      for (int i = m.Lead + 8; i < line.Length - 1; i += 16) { Vector2 d = (line[i+1] - line[i-1]).Normalized(), s = new Vector2(-d.Y, d.X), e = line[i] + d*5*p.S; if (line[i - 8].DistanceTo(line[Math.Min(i + 8, line.Length - 1)]) > 34*p.S) p.C.DrawColoredPolygon(new[] { e, e - d*10*p.S + s*4.5f*p.S, e - d*10*p.S - s*4.5f*p.S }, Ui.Text); } // which way round
      foreach (var g in m.Gates) { Vector2 c = to(g.At), s = new Vector2(-g.Way.Y, g.Way.X); if (g.Way == Vector2.Zero) p.C.DrawRect(new Rect2(c - new Vector2(5, 5)*p.S, new Vector2(10, 10)*p.S), Ui.Accent, false, wide); else p.C.DrawLine(c - s*8*p.S, c + s*8*p.S, Ui.Accent, Mathf.Max(2.5f, 4*p.S), true); }
      foreach (var g in m.Gates) { Vector2 c = (to(g.At) - p.At(0, 0))/p.S, o = (g.At - mid).Normalized()*17; if (o == Vector2.Zero) o = new Vector2(0, -17); Vector2 q = c + o; float tw = Ui.Width(g.Name, p.Px(14), true)/p.S; if (o.X > 6) q.X += tw/2 - 4; else if (o.X < -6) q.X -= tw/2 - 4; p.Text(g.Name, Math.Clamp(q.X, x + 6 + tw/2, x + w - 6 - tw/2), Math.Clamp(q.Y, y + 10, y + h - 10), 14, Ui.Text, 0, true); } // the numbers stand outside the round
      { Vector2 c = to(m.Start), d = m.Nose, s = new Vector2(-d.Y, d.X); p.C.DrawColoredPolygon(new[] { c + d*9*p.S, c - d*6*p.S + s*6*p.S, c - d*6*p.S - s*6*p.S }, Ui.Amber); p.Text("start", x + 12, y + h - 14, 14, Ui.Amber); }
      float bar = 100*k > w*0.4f ? 20 : 50; p.Fill(x + w - 14 - bar*k, y + h - 11, bar*k, 2, Ui.Dim); p.Text(Ui.F(bar, 0) + " m", x + w - 14, y + h - 22, 13, Ui.Dim, 1);
    }
  }
}
