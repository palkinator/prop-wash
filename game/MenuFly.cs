// Free flight: choice of the way to steer; and the pause, which looks different in free flight, in a lesson and in a race.
namespace Wash {
  using System; using System.Collections.Generic; using System.Globalization; using System.Linq; using Godot;

  public partial class Menu {
    static readonly string[] wayNames = { "Acro", "Angle", "Free camera" };
    string Way(int m) {
      return m == 0 ? "The cap sets how fast the drone turns, and nothing levels it. Let go and it stays tilted. For loops, rolls and gaps. Needs the most practice."
        : m == 1 ? "Slide the cap forward for speed, tilt it to lean, twist it to turn. Let go and the drone levels" + (Settings.Brake ? ", brakes and stops" : " and slides on") + ". It keeps its height by itself."
        : "No drone, only a camera that goes where the cap goes and stops when you let go. For looking around, or for carrying the drone to any place."; }
    static readonly string[] placeTexts = { "Grass, trees, a shed and six gates. Wide and quiet.", "" }; static readonly string[] fromNames = { "Meadow", "City" };
    void From(Pen p, float x, float y, float w, int row) { var s = Settings; int n = City.Starts.Length; Action<int> by = d => { s.Start = ((s.Start + d)%n + n)%n; Changed(); }; int id = Add(p, new Item { Row = row, Adj = d => by(d), Ok = () => by(1) }, x, y, 0, 0); Step(p, id, x, y, w, 34, City.Starts[s.Start].Name, by); } // where in the city the drone takes off
    void FlyPage(Pen p) {
      var s = Settings; const float x = 40, w = 552, ch = 94; p.Text("FREE FLIGHT", x, 48, 30, Ui.Text, -1, true); p.Say("No task, no clock.", x, 78, 16, Ui.Dim);
      Head(p, "PLACE", x, 108, w); int from = (int)s.Place, more = from; Action<int> place = v => { v = Math.Clamp(v, 0, 1); if (from == v) return; s.Place = (Where)v; Changed(); }; int pid = Add(p, new Item { Row = 0, Adj = d => place(from + d), Ok = () => place(1 - from) }, x, 0, 0, 0); Seg(p, pid, x, 126, w/2, 34, fromNames, from, place); if (from == 1) { From(p, x, 167, w/2 - 1, 1); p.Say(City.Starts[s.Start].Text, x + w/2 + 14, 184, 15, Ui.Text); } else p.Say(placeTexts[from], x, 184, 15, Ui.Text);
      Head(p, "WAY OF STEERING", x, 216, w); float y = 237;
      for (int i = 0; i < 3; i++, y += ch + 8) {
        int m = i; int id = Add(p, new Item { Row = i + 1 + more, Ok = () => { Pick((Mode)m); Fly?.Invoke((Mode)m); } }, x, y, w, ch); bool f = id == focus, sel = (int)s.Mode == i;
        p.Fill(x, y, w, ch, f ? focusFill : id == hover ? hoverFill : selFill); if (f) p.Fill(x, y, 4, ch, Ui.Accent); p.Text(wayNames[i], x + 18, y + 20, 20, Ui.Text, -1, true); p.Text(sel ? "flown last" : "", x + w - 14, y + 20, 14, Ui.Dim, 1); p.Para(Way(i), x + 18, y + 46, w - 34, 15, 20, Ui.Text, 3);
      }
      y = 556; p.Text("THROTTLE WHEN YOU LET GO, ACRO AND ANGLE", x, y, 14, Ui.Dim, -1, true); Throttle(p, x, y + 14, 180, 4 + more); p.Say(pad && (s.PadFull || Desk.InUse) ? "Not used: stick is throttle." : s.Hold ? "Lifting changes it." : "The centre is hover.", x + 376, y + 31, 15, Ui.Text);
      Button(p, x, 630, 140, "Back", 5 + more, Return); p.Say("Arrows or slide the cap: choose     Enter or push the cap down: fly", x, 698, 14, Ui.Dim);
    }
    void Throttle(Pen p, float x, float y, float w, int row) { var s = Settings; Action<bool> hold = v => { if (v != s.Hold) { s.Hold = v; Changed(); } }; int id = Add(p, new Item { Row = row, Adj = d => hold(d > 0), Ok = () => hold(!s.Hold) }, x, y, 0, 0); Seg(p, id, x, y, w, 34, holds, s.Hold ? 1 : 0, i => hold(i == 1)); }

    // ---------- pause ----------
    void PausePage(Pen p) {
      var t = state.Task; var lesson = t as Lesson; var race = t as Wash.Race; var play = t as Game; string bat = state.Mode == Mode.Free ? "" : Ui.F(state.Charge*100, 0) + " % battery"; const float x = 40, w = 372; float y = 80; int row = 0;
      Title(p, lesson != null ? "PAUSED: LESSON" : race != null ? "PAUSED: RACE" : play != null ? "PAUSED: GAME" : "PAUSED", t == null ? (state.Mode == Mode.Free ? "Free camera" : Ui.Clock(state.Time) + " in the air, " + bat) : bat); Action<string, Action> button = (name, ok) => { Button(p, x, y, w, name, row++, ok, row == 1); y += 46; };
      button("Resume", () => Resume?.Invoke());
      if (t == null) {
        var s = Settings; y += 18; p.Text("WAY OF STEERING", x, y, 14, Ui.Dim, -1, true); y += 16; int id = Add(p, new Item { Row = row++, Adj = d => Pick((Mode)Math.Clamp((int)s.Mode + d, 0, 2)), Ok = () => Pick((Mode)(((int)s.Mode + 1)%3)) }, x, y, 0, 0); Seg(p, id, x, y, w/3, 34, Ui.Modes, (int)s.Mode, i => Pick((Mode)i));
        p.Para(s.Mode == Mode.Angle && !s.Brake ? "The cap sets how far it tilts and how fast it flies. Let go: levels, slides on." : wayPause[(int)s.Mode], x, y + 53, w, 15, 20, Ui.Text, 2); y += 108;
        p.Text("THROTTLE WHEN YOU LET GO", x, y, 14, Ui.Dim, -1, true); y += 16; Throttle(p, x, y, w/2, row++); p.Say(s.Mode == Mode.Free ? "No effect on the free camera." : pad && (s.PadFull || Desk.InUse) ? "Not used: the left stick itself is the throttle." : s.Hold ? "Lifting the cap changes the throttle, it stays there." : "The centre of the cap always carries the drone.", x, y + 53, 15, s.Mode == Mode.Free ? Ui.Dim : Ui.Text); y += 86;
        if (s.Place == Where.City) { p.Text("PAD", x, y + 17, 14, Ui.Dim, -1, true); From(p, x + 56, y, w - 56, row++); y += 44; }
        button(s.Mode == Mode.Free ? "Back to the pad" : "Back to the pad, new battery", () => ToPad?.Invoke());
      } else if (lesson != null) {
        button(state.Watching ? "Show it again" : "Start again", () => Again?.Invoke()); if (state.Watching) button("Fly it yourself", () => Begin(t.Id, false)); else button("Watch the teacher", () => Begin(t.Id, true)); button("List of lessons", () => OpenSchool(t.Id));
      } else { button("Start again", () => Again?.Invoke()); if (play != null) button("List of games", () => OpenGames(t.Id)); else button("List of courses", () => OpenRaces(t.Id)); }
      if (Current != null) { Replays2(p, x, y, w, ref row); y += 46; }
      button("Settings", () => Sub(Page.Settings)); button("Controls", () => Sub(Page.Controls)); button("Main menu", () => Home?.Invoke()); Foot(p, keysHelp);
      if (lesson != null) LessonSide(p, lesson, 468, 772); else if (race != null) RaceSide(p, race, 468, 772); else if (play != null) GameSide(p, play, 468, 772); else Compare(p, 468, 90, 772);
    }
    static readonly string[] wayPause = { "The cap sets how fast it turns. Let go: stops turning, stays tilted.", "The cap sets how far it tilts and how fast it flies. Let go: levels, brakes, stops.", "The camera goes where the cap goes. Let go: stops." };

    void LessonSide(Pen p, Lesson l, float x, float w) {
      var info = School.Find(l.Id); float y = 98; y = p.Para(l.Title, x, y, w, 26, 32, Ui.Text, 2, true) + 2; p.Text(Ui.Modes[(int)l.Mode] + (l.Parts > 1 ? ", part " + l.Part + " of " + l.Parts : "") + (state.Watching ? ", the teacher is flying" : ""), x, y, 16, Ui.Accent, -1, true); p.Text(Ui.Clock(l.Time), x + w, y, 16, Ui.Dim, 1); y += 34;
      Head(p, "NOW", x, y, w); y += 36; y = p.Para(l.Goal ?? "", x, y, w, 20, 28, Ui.Text, 3, true); if (!string.IsNullOrEmpty(l.Hint)) y = p.Para(l.Hint, x, y, w, 16, 24, Ui.Text, 3); y += 26;
      if (info != null) { Head(p, "ABOUT THIS LESSON", x, y, w); y += 36; y = p.Para(info.Text ?? "", x, y, w, 17, 26, Ui.Text, 8) + 10; } int got = Stars(l.Id); p.Stars(x, y, 14, got); p.Text(got == 0 ? "Not passed yet" : "Best so far: " + got + " of 3 stars", x + 70, y, 15, Ui.Dim);
    }
    void RaceSide(Pen p, Wash.Race r, float x, float w) {
      float y = 98; p.Text(p.Fit(r.Title, 26, w, true), x, y, 26, Ui.Text, -1, true); y += 34; p.Text(Ui.Modes[(int)r.Mode] + ", lap " + Math.Min(r.Lap, r.Laps) + " of " + r.Laps + ", gate " + Gate(r) + " of " + Math.Max(1, r.Of/Math.Max(1, r.Laps)), x, y, 16, Ui.Accent, -1, true); y += 44;
      p.Text(Ui.Lap(r.Time), x, y, 34, Ui.Text, -1, true); if (r.Rivals != null && r.Rivals.Count > 0) p.Text(Ui.Nth(r.Place) + " of " + (r.Rivals.Count + 1), x + 210, y + 2, 22, Ui.Text); y += 46; Laps(p, r, x, y, 366); 
      float q = y; const float x2 = 406; Head(p, "MEDAL TIMES", x + x2, q, w - x2); for (int i = 3; i >= 1; i--) { q += i == 3 ? 32 : 26; p.Medal(x + x2 + 6, q, 12, i); p.Text(Ui.Medals[i], x + x2 + 24, q, 16, Ui.Text); p.Text(Ui.Lap(r.Info.Goal(i, r.Mode)), x + w, q, 16, Ui.Text, 1); }
      var b = Mine(r.Id, r.Mode); q += 40; Head(p, "YOUR BEST IN " + Ui.ModeCaps[(int)r.Mode], x + x2, q, w - x2); p.Text("Time", x + x2, q + 32, 16, Ui.Text); p.Text(double.IsFinite(b.Time) ? Ui.Lap(b.Time) : "\u2013", x + w, q + 32, 16, Ui.Text, 1); p.Text("Lap", x + x2, q + 58, 16, Ui.Text); p.Text(double.IsFinite(b.Lap) ? Ui.Lap(b.Lap) : "\u2013", x + w, q + 58, 16, Ui.Text, 1);
    }
    void GameSide(Pen p, Game g, float x, float w) {
      var o = g.Info; float y = 98; p.Text(p.Fit(o.Name, 26, w, true), x, y, 26, Ui.Text, -1, true); y += 34; p.Text(Ui.Modes[(int)g.Mode] + (g.Of > 0 ? ", " + Math.Min(g.Done, g.Of) + " of " + g.Of + " done" : ""), x, y, 16, Ui.Accent, -1, true); y += 44;
      p.Text(o.Points ? Worth(o, g.Score) : Ui.Lap(g.Time), x, y, 34, Ui.Text, -1, true); if (double.IsFinite(g.Left)) p.Text(Ui.Clock(Math.Ceiling(g.Left)) + " left", x + w, y + 2, 22, Ui.Text, 1); y += 46;
      if (!string.IsNullOrEmpty(g.Goal)) { Head(p, "NOW", x, y, w); y = p.Para(g.Goal, x, y + 34, w, 18, 26, Ui.Text, 2, true) + 18; } Head(p, "ABOUT THIS GAME", x, y, w); y = p.Para(o.Text ?? "", x, y + 34, w, 17, 26, Ui.Text, 5) + 2; p.Say(Rule(o), x, y, 16, Ui.Dim); y += 26; if (!string.IsNullOrEmpty(o.Press)) { p.Text(p.Fit(Button3(o), 17, w, true), x, y, 17, Ui.Accent, -1, true); y += 26; }
      y += 22; MedalTable(p, o, x, y, 366); GameBest(p, o, g.Mode, x + 406, y, w - 406);
    }
    void GameBest(Pen p, GameInfo o, Mode m, float x, float y, float w) { var b = Scored(o.Id, m); p.Text("YOUR BEST IN " + Ui.ModeCaps[(int)m], x, y, 14, Ui.Dim, -1, true); p.HLine(x, y + 13, w, Ui.Line); p.Text(o.Points ? "Points" : "Time", x, y + 30, 15, Ui.Text); p.Text(Worth(o, b.Time), x + w, y + 30, 15, Ui.Text, 1); p.Text("Medal", x, y + 53, 15, Ui.Text); p.Text(b.Medal > 0 ? Ui.Medals[Math.Min(3, b.Medal)] : "\u2013", x + w, y + 53, 15, Ui.Text, 1); }
    static int Gate(Wash.Race r) { int n = Math.Max(1, r.Of/Math.Max(1, r.Laps)); return r.Done >= r.Of ? n : r.Done%n + 1; } // gate to be flown next, counted within the lap
    // laps flown so far, the best one marked
    void Laps(Pen p, Wash.Race r, float x, float y, float w) {
      Head(p, "LAPS", x, y, w); y += 32; var l = r.Mine.Laps; double best = l.Count > 0 ? l.Min() : double.NaN; if (l.Count == 0) { p.Say("No lap finished yet", x, y, 16, Ui.Dim); return; }
      int from = Math.Max(0, l.Count - 10); for (int i = from; i < l.Count; i++, y += 26) { bool b = l[i] == best && l.Count > 1; p.Text((i + 1).ToString(CultureInfo.InvariantCulture), x, y, 16, Ui.Dim); p.Text(Ui.Lap(l[i]), x + 130, y, 16, b ? Ui.Accent : Ui.Text, 1); p.Text(l.Count == 1 ? "" : b ? "best lap" : Ui.Diff(l[i] - best), x + w, y, 16, b ? Ui.Accent : Ui.Dim, 1, Style.Table); }
    }

    static readonly string[] rows = { "Time in the air", "Gates flown through", "Crashes", "Top speed", "Restlessness of the cap" };
    void Compare(Pen p, float x, float y, float w) {
      const float cw = 190; Head(p, "ACRO AND ANGLE SINCE THE START OF THE PROGRAM", x, y, w); y += 42;
      for (int m = 0; m < 2; m++) p.Text(Ui.Modes[m], x + w - (1 - m)*cw - 12, y, 18, m == (int)Settings.Mode ? Ui.Accent : Ui.Text, 1, true); y += 20; p.HLine(x, y, w, Ui.Line);
      for (int i = 0; i < 5; i++, y += 50) {
        p.Text(rows[i], x, y + 25, 16, Ui.Text); p.HLine(x, y + 50, w, faint);
        for (int m = 0; m < 2; m++) {
          var a = m < stats.Length ? stats[m] : null; float cx = x + w - (1 - m)*cw - 12; if (a == null || !(a.Time >= 1)) { p.Text(i == 0 ? "not flown" : "\u2013", cx, y + 25, 16, Ui.Dim, 1, Style.Table); continue; }
          int n = i == 1 ? a.Gates : a.Crashes; bool count = i == 1 || i == 2; string v = i == 0 ? Ui.Clock(a.Time) : count ? n.ToString(CultureInfo.InvariantCulture) : i == 3 ? Ui.F(a.Top, 0) + " km/h" : Ui.F(a.Shake, 1) + " per s", sub = count && a.Time >= 20 ? Ui.F(n*60/a.Time, 1) + " per min" : ""; // the times differ, only the rate can be compared
          p.Text(v, cx, y + (sub != "" ? 17 : 25), 17, Ui.Text, 1, Style.Table); p.Text(sub, cx, y + 36, 14, Ui.Dim, 1);
        }
      }
      p.Para("Restlessness: how often your hand reverses the cap in one second. A low number means that you steer calmly and the drone does what you expect.", x, y + 24, w, 15, 21, Ui.Dim, 3);
    }
  }
}
