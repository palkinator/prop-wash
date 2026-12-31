// The page of the games: all of them on the left; rules, map, medals and the start of the chosen one on the right.
namespace Wash {
  using System; using System.Collections.Generic; using System.Globalization; using System.Linq; using Godot;

  public partial class Menu {
    int game; public void OpenGames(string at = null) { int i = Wash.Games.All.FindIndex(g => g.Id == at); if (i >= 0) game = i; Sub(Page.Games); focus = Math.Clamp(game, 0, Math.Max(0, Wash.Games.All.Count - 1)); follow = true; Build(); }
    static string NextGame(string id) { var all = Wash.Games.All; int i = all.FindIndex(g => g.Id == id); return i >= 0 && i + 1 < all.Count ? all[i + 1].Id : null; }
    public static string Unit(GameInfo g, double v) { return !string.IsNullOrEmpty(g.Unit) && g.Unit != "points" ? g.Unit.Length > 3 && g.Unit[^1] == 's' && Math.Round(v) == 1 ? g.Unit[..^1] : g.Unit : Math.Round(v) == 1 ? "point" : "points"; }
    static string Worth(GameInfo g, double v) { return !double.IsFinite(v) ? "\u2013" : g.Points ? Ui.F(Math.Round(v), 0) + " " + Unit(g, v) : Ui.Lap(v); } // points or a time, for medals and results
    public static string Rule(GameInfo g) { return g.Points ? (g.Seconds > 0 ? "Lasts " + Ui.Clock(g.Seconds) + " minutes. " : "") + "The more " + Unit(g, 2) + " the better." : "Against the clock: the shortest time wins."; }
    static string Button3(GameInfo g) { return "Space or button 3 in the air: " + g.Press + "."; }

    void GamesPage(Pen p) {
      var all = Wash.Games.All; int n = all.Count; const float x = 40, y = 100, w = 556, h = 534; Title(p, "GAMES", "Tasks with points or a clock, flown alone and without wind."); if (n == 0) { p.Text("No games yet.", x, 100, 18, Ui.Dim); Button(p, x, 648, 140, "Back", 0, Return); return; } game = Math.Clamp(game, 0, n - 1);
      const float cl = 236, cc = 306, cw = 374, ca = 466, cb = 516; string[] heads = { "GAME", "LEVEL", "COUNTS", "PLACE", "ACRO", "ANGLE" }; float[] at = { 16, cl, cc, cw, ca - 14, cb - 8 }; for (int i = 0; i < 6; i++) p.Text(heads[i], x + at[i], 84, 13, Ui.Dim, -1, true); p.HLine(x, 97, w, Ui.Line);
      int from, to; float step; Roll(p, x, y, w, h, n, game, out from, out to, out step); if (n*40 < h) { step = 40; from = 0; to = n; }
      for (int i = 0; i < n; i++) {
        int k = i; var g = all[i]; float ly = y + (i - from)*step, m = ly + step/2; if (!Entry(p, x, ly, w, step - 1, i, i >= from && i < to, i == game, () => game = k, () => Enter(g.Id, Settings.RaceMode))) continue;
        p.Text(p.Fit(g.Name, 16, cl - 26), x + 16, m, 16, Ui.Text); for (int j = 0; j < 5; j++) p.Fill(x + cl + j*9, m - 6, 5, 12, j < g.Level ? Ui.Text : Ui.Track); p.Text(g.Points ? "points" : "time", x + cc, m, 16, Ui.Text); p.Text(In(g.Where), x + cw, m, 16, Ui.Text);
        for (int j = 0; j < 2; j++) if (g.Only == null || (int)g.Only.Value == j) p.Medal(x + (j == 0 ? ca - 2 : cb + 6), m, 12, Scored(g.Id, (Mode)j).Medal); // no mark where the game can't be flown that way
      }
      door[0] = game; Button(p, x, 648, 140, "Back", n, Return);

      var o = all[game]; p.Text(p.Fit(o.Name, 24, W, true), X2, 84, 24, Ui.Text, -1, true); float my = p.Para(o.Text ?? "", X2, 112, W, 16, 22, Ui.Text, 4) + 1; p.Text(Rule(o), X2, my, 15, Ui.Dim); my += 22; if (!string.IsNullOrEmpty(o.Press)) { p.Text(p.Fit(Button3(o), 16, W, true), X2, my + 1, 16, Ui.Accent, -1, true); my += 24; } GameMap(p, o, X2, my - 6, W, 428 - my);
      float q = 442; const float c1 = 276; MedalTable(p, o, X2, q, 232); p.Text("YOUR BEST", X2 + c1, q, 14, Ui.Dim, -1, true); p.HLine(X2 + c1, q + 13, W - c1, Ui.Line); p.Text(o.Points ? "Points" : "Time", X2 + c1, q + 30, 15, Ui.Dim); p.Text("Medal", X2 + c1, q + 53, 15, Ui.Dim);
      for (int m = 0; m < 2; m++) { if (o.Only != null && (int)o.Only.Value != m) continue; var b = Scored(o.Id, (Mode)m); float cx = X2 + W - (o.Only != null ? 0 : 1 - m)*102; bool any = double.IsFinite(b.Time); p.Text(raceWays[m], cx, q, 14, o.Only != null || m == (int)Settings.RaceMode ? Ui.Accent : Ui.Dim, 1, true); p.Text(!any ? "\u2013" : o.Points ? Ui.F(Math.Round(b.Time), 0) : Ui.Lap(b.Time), cx, q + 30, 15, any ? Ui.Text : Ui.Dim, 1); p.Text(b.Medal > 0 ? Ui.Medals[Math.Min(3, b.Medal)] : "\u2013", cx, q + 53, 15, any ? Ui.Text : Ui.Dim, 1); }
      if (o.Only == null) WaySeg(p); else p.Text("This game is flown in " + Ui.Modes[Math.Clamp((int)o.Only.Value, 0, 2)] + " only.", X2, 586, 15, Ui.Dim);
      door[1] = Button(p, X2, 616, 276, "Play", 1, () => Enter(o.Id, Settings.RaceMode), true, 1);
      Foot(p, "Up, down: choose a game     Enter or push the cap down: play     Right: " + "the button" + (o.Only == null ? ", above it Acro or Angle" : "") + "     Esc or button 1: back");
    }
    // Acro or Angle for races and games, first control of the right half
    void WaySeg(Pen p) {
      Action<Mode> way = m => { if (m == Settings.RaceMode) return; Settings.RaceMode = m; Changed(); }; int id = Add(p, new Item { Row = 0, Zone = 1, Adj = d => { if (d < 0 && Settings.RaceMode == Mode.Acro) SetFocus(door[0]); else way(d > 0 ? Mode.Angle : Mode.Acro); }, Ok = () => way(Settings.RaceMode == Mode.Acro ? Mode.Angle : Mode.Acro) }, X2, 0, 0, 0); p.Text("Fly it in", X2, 586, 15, Ui.Dim); Seg(p, id, X2 + 76, 569, 100, 34, raceWays, (int)Settings.RaceMode, i => way((Mode)i));
    }
    static void MedalTable(Pen p, GameInfo g, float x, float y, float w) { p.Text("MEDALS", x, y, 14, Ui.Dim, -1, true); p.HLine(x, y + 13, w, Ui.Line); for (int i = 3; i >= 1; i--) { float ly = y + 30 + (3 - i)*23; p.Medal(x + 6, ly, 12, i); p.Text(Ui.Medals[i], x + 24, ly, 15, Ui.Text); p.Text(Worth(g, i == 3 ? g.Gold : i == 2 ? g.Silver : g.Bronze), x + w, ly, 15, Ui.Text, 1); } }

    void GameMap(Pen p, GameInfo g, float x, float y, float w, float h) {
      p.Fill(x, y, w, h, new Color(0, 0, 0, 0.25f)); if (p.C != null) {
        Spots s = null; if (survey == null) Measure(); else survey.Games.TryGetValue(g.Id, out s); var box = new Rect2(s?.Start ?? Vector2.Zero, Vector2.Zero); if (s != null) foreach (var t in s.Things) box = box.Expand(t.At); float bw = Math.Max(0, 200 - box.Size.X)/2, bh = Math.Max(0, 100 - box.Size.Y)/2; box = box.GrowIndividual(bw, bh, bw, bh); // enough of the place to know where one is
        const float edge = 24; float k = Math.Min((w - 2*edge)/box.Size.X, (h - 2*edge)/box.Size.Y); Vector2 mid = box.GetCenter(); Func<Vector2, Vector2> to = v => new Vector2(x + w/2, y + h/2) + (v - mid)*k; if (g.Where == Where.City) Town(p, new Rect2(x, y, w, h), mid, k);
        if (s == null) p.Text(survey == null ? "The map is being drawn." : "No map", x + 14, y + 18, 14, Ui.Dim);
        else { foreach (var t in s.Things) { Vector2 c = to(t.At); float e = t.Kind == "target" ? 5 : 3; if (t.Kind == "target") p.Box(c.X - e, c.Y - e, 2*e, 2*e, Ui.Accent); else p.Fill(c.X - e, c.Y - e, 2*e, 2*e, Ui.Accent); } Nose(p, to(s.Start), s.Nose, x + 12, y + h - 14); }
        Bar(p, k, x, y, w, h); }
      p.Box(x, y, w, h, Ui.Line);
    }
    // where the drone starts and which way it looks; the word for it stands in the corner. A bar for the size of the map
    static void Nose(Pen p, Vector2 at, Vector2 way, float x, float y) { if (p.C == null) return; Vector2 c = p.At(0, 0) + at*p.S, d = way*p.S, s = new Vector2(-d.Y, d.X); p.C.DrawColoredPolygon(new[] { c + d*9, c - d*6 + s*6, c - d*6 - s*6 }, Ui.Amber); p.Text("start", x, y, 14, Ui.Amber); }
    static void Bar(Pen p, float k, float x, float y, float w, float h) { float bar = 100*k > w*0.4f ? 20 : 50; p.Fill(x + w - 14 - bar*k, y + h - 11, bar*k, 2, Ui.Dim); p.Text(Ui.F(bar, 0) + " m", x + w - 14, y + h - 22, 13, Ui.Dim, 1); }
  }
}
