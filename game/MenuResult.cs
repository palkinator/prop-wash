// What is shown after a lesson, a race or a game: how it went, and what comes next. The first button has the focus, so that pushing the cap down goes on.
namespace Wash {
  using System; using System.Collections.Generic; using System.Globalization; using System.Linq; using Godot;

  public partial class Menu {
    Challenge result; bool better, watched; double old = double.NaN; // old: stars or best time before this flight, NaN: unknown or none
    public void ShowResult(Challenge c, bool better, bool watched) {
      if (c == null) { ShowMain(); return; } result = c; this.better = better; this.watched = watched; bool race = c is Wash.Race, play = c is Game; string key = play ? "game." + c.Id + c.Mode : race ? c.Id + c.Mode : c.Id; double v; old = before.TryGetValue(key, out v) ? v : double.NaN; before[key] = play ? Scored(c.Id, c.Mode).Time : race ? Mine(c.Id, c.Mode).Time : Stars(c.Id); // the next try is compared with this one
      Go(Page.Result, 0); Hush(500);
    }
    void ResultPage(Pen p) {
      if (result is Game played) { GamePage(p, played); return; } var r = result as Wash.Race; var c = result; const float x = 40, w = 372; float y = 80; int row = 0; bool ok = c.Passed; Title(p, watched ? "THE TEACHER HAS FINISHED" : r != null ? (ok ? "RACE FINISHED" : "RACE NOT FINISHED") : ok ? "LESSON PASSED" : "LESSON NOT PASSED");
      Action<string, Action> button = (name, go) => { Button(p, x, y, w, name, row++, go, row == 1); y += 46; }; string next = r != null ? NextCourse(c.Id) : Next(c.Id); Action again = () => Again?.Invoke();
      if (watched) { button("Now you", () => Begin(c.Id, false)); button("Watch it again", again); button("List of lessons", () => OpenSchool(c.Id)); }
      else if (r != null) { string to = next == null ? null : Courses.Find(next).Name; if (ok && to != null) { button("Next course: " + to, () => Compete(next, c.Mode)); button("Again", again); } else { button("Again", again); if (to != null) button("Next course: " + to, () => Compete(next, c.Mode)); } button("List of courses", () => OpenRaces(c.Id)); }
      else {
        string to = next == null ? null : School.Find(next).Name; if (ok && to != null) button("Next lesson: " + to, () => Begin(next, false)); else if (ok) button("The last lesson. On to the races", () => OpenRaces()); button("Again", again); button("Watch the teacher", () => Begin(c.Id, true)); if (!ok && to != null) button("Next lesson: " + to, () => Begin(next, false)); button("List of lessons", () => OpenSchool(c.Id)); }
      if (Current != null && !watched) { Replays2(p, x, y, w, ref row); y += 46; } button("Main menu", () => Home?.Invoke()); Foot(p, "Enter or push the cap down: OK     Arrows or slide the cap: choose     Esc or button 1: list"); if (r != null) RaceResult(p, r, 468, 772); else LessonResult(p, c, next, 468, 772);
    }

    // a game is played again and again, so "Again" comes first
    void GamePage(Pen p, Game g) {
      const float x = 40, w = 372; float y = 80; int row = 0; Title(p, g.Passed ? "GAME FINISHED" : "GAME NOT FINISHED"); Action<string, Action> button = (name, go) => { Button(p, x, y, w, name, row++, go, row == 1); y += 46; }; string next = NextGame(g.Id);
      button("Again", () => Again?.Invoke()); if (next != null) button("Next game: " + Wash.Games.Find(next).Name, () => Enter(next, g.Mode)); button("List of games", () => OpenGames(g.Id)); if (Current != null) { Replays2(p, x, y, w, ref row); y += 46; } button("Main menu", () => Home?.Invoke()); Foot(p, "Enter or push the cap down: OK     Arrows or slide the cap: choose     Esc or button 1: list"); GameResult(p, g, 468, 772);
    }
    void GameResult(Pen p, Game g, float x, float w) {
      var o = g.Info; float y = 98; p.Text(p.Fit(o.Name, 26, w - 90, true), x, y, 26, Ui.Text, -1, true); p.Text(Ui.Modes[(int)g.Mode], x + w, y, 18, Ui.Accent, 1, true); y += 56; int medal = g.Passed ? Math.Clamp(g.Stars, 0, 3) : 0; double score = o.Points ? Math.Round(g.Score) : g.Score, best = Scored(g.Id, g.Mode).Time;
      if (!g.Passed) { p.Text("Not finished, so it does not count.", x, y, 22, Ui.Amber, -1, true); y += 40; } if (g.Passed || o.Points) { p.Text(Worth(o, score), x, y, g.Passed ? 46 : 28, Ui.Text, -1, true); if (g.Passed) { p.Medal(x + w - 170, y, 22, medal); p.Text(Ui.Medals[medal], x + w - 146, y, 24, medal > 0 ? Ui.Text : Ui.Dim, -1, true); } y += 48; }
      Func<double, string> gap = d => o.Points ? Worth(o, Math.Abs(d)) : Ui.F(Math.Abs(d), 2) + " s"; // how far apart two results are
      if (g.Passed) {
        string said = better ? (double.IsFinite(old) && Math.Abs(old - score) > 1e-9 ? "New best, " + gap(score - old) + (o.Points ? " more than before." : " quicker than before.") : "Your first result in this game in " + Ui.Modes[(int)g.Mode] + ".") : double.IsFinite(best) ? (Math.Abs(best - score) < 0.005 ? "The same as your best." : gap(best - score) + " behind your best, " + Worth(o, best) + ".") : ""; if (said != "") { p.Say(said, x, y, 18, better ? Ui.Accent : Ui.Text); y += 28; }
        if (medal < 3) { double goal = medal == 2 ? o.Gold : medal == 1 ? o.Silver : o.Bronze; if (o.Points ? goal > score : goal < score) { p.Say(gap(goal - score) + (o.Points ? " more for " : " too slow for ") + Ui.Medals[medal + 1].ToLowerInvariant() + ".", x, y, 18, Ui.Text); y += 28; } }
      }
      if (g.Of > 0) { p.Say(Math.Min(g.Done, g.Of) + " of " + g.Of + " done", x, y, 18, Ui.Text); y += 28; } if (!string.IsNullOrEmpty(g.Result)) y = p.Para(g.Result, x, y, w, 18, 27, Ui.Text, 4); if (!g.Passed && !string.IsNullOrEmpty(g.Hint)) y = p.Para(g.Hint, x, y, w, 17, 25, Ui.Text, 3); y += 32; MedalTable(p, o, x, y, 366); GameBest(p, o, g.Mode, x + 406, y, w - 406);
    }

    void LessonResult(Pen p, Challenge c, string next, float x, float w) {
      float y = 98; y = p.Para(c.Title, x, y, w, 26, 32, Ui.Text, 2, true) + 2; p.Text(Ui.Modes[(int)c.Mode], x, y, 16, Ui.Accent, -1, true); y += 48; int n = Math.Clamp(c.Stars, 0, 3);
      if (!watched) {
        if (c.Passed) { p.Stars(x, y, 34, n); p.Text(n + " of 3 stars", x + 168, y, 24, Ui.Text, -1, true); y += 44; string said = better ? (old == 0 ? "Passed for the first time." : double.IsNaN(old) || old >= n ? "Better than before." : "Better than before: " + n + " stars instead of " + Ui.F(old, 0) + ".") : Stars(c.Id) > n ? "Your best stays " + Stars(c.Id) + " of 3 stars." : "The same as your best."; p.Say(said, x, y, 18, better ? Ui.Accent : Ui.Dim); y += 38; }
        else { p.Text("Not passed this time.", x, y, 22, Ui.Amber, -1, true); y += 40; }
      }
      string line = !string.IsNullOrEmpty(c.Result) ? c.Result : c.Passed || watched ? "" : c.Goal ?? ""; if (line != "") y = p.Para(line, x, y, w, 20, 29, Ui.Text, 4) + 8;
      if (!c.Passed && !watched && !string.IsNullOrEmpty(c.Hint)) y = p.Para(c.Hint, x, y, w, 17, 25, Ui.Text, 3) + 8; y += 24;
      var info = School.Find(watched || !c.Passed ? c.Id : next ?? ""); if (info == null) return; Head(p, watched ? "YOUR TURN" : c.Passed ? "NEXT LESSON" : "ABOUT THIS LESSON", x, y, w); y += 38; if (c.Passed && !watched) { p.Text(info.Name, x, y, 20, Ui.Text, -1, true); p.Text(Ui.Modes[(int)info.Mode], x + w, y, 16, Ui.Accent, 1, true); y += 32; } p.Para(info.Text ?? "", x, y, w, 17, 26, Ui.Text, 8);
    }

    void RaceResult(Pen p, Wash.Race r, float x, float w) {
      float y = 98; p.Text(p.Fit(r.Title, 26, w - 90, true), x, y, 26, Ui.Text, -1, true); p.Text(Ui.Modes[(int)r.Mode], x + w, y, 18, Ui.Accent, 1, true); y += 56; bool rivals = r.Rivals != null && r.Rivals.Count > 0;
      if (!r.Passed) { p.Text("Gate " + Math.Min(r.Of, r.Done + 1) + " of " + r.Of + " was not reached.", x, y, 22, Ui.Amber, -1, true); y += 40; if (!string.IsNullOrEmpty(r.Result)) y = p.Para(r.Result, x, y, w, 19, 28, Ui.Text, 3); y += 16; Laps(p, r, x, y, 366); return; }
      p.Text(Ui.Lap(r.Time), x, y, 46, Ui.Text, -1, true); float mx = x + 268; int medal = Math.Clamp(r.Stars, 0, 3); p.Medal(mx + 11, y, 22, medal); p.Text(Ui.Medals[medal], mx + 34, y, 24, medal > 0 ? Ui.Text : Ui.Dim, -1, true); if (rivals) p.Text(Ui.Nth(r.Place) + " of " + (r.Rivals.Count + 1), x + w, y, 24, Ui.Text, 1, true); y += 48;
      double was = r.Best != null && r.Best.Time > 0 ? r.Best.Time : old, best = Mine(r.Id, r.Mode).Time, goal = medal == 3 ? double.NaN : r.Info.Goal(medal + 1, r.Mode); // how much is missing to the next medal
      string said = better ? (double.IsFinite(was) && was > r.Time ? "New best time, " + Ui.F(was - r.Time, 2) + " s quicker than before." : "Your first time on this course in " + Ui.Modes[(int)r.Mode] + ".") : double.IsFinite(best) && best < r.Time ? Ui.F(r.Time - best, 2) + " s behind your best time, " + Ui.Lap(best) + "." : ""; p.Say(said, x, y, 18, better ? Ui.Accent : Ui.Text); y += 28;
      if (goal > 0 && r.Time > goal) p.Say(Ui.F(r.Time - goal, 2) + " s too slow for " + Ui.Medals[medal + 1].ToLowerInvariant() + ".", x, y, 16, Ui.Dim); if (r.Misses > 0) p.Say(r.Misses == 1 ? "1 gate missed at first" : r.Misses + " gates missed at first", x + w, y, 16, Ui.Dim, 1); y += 46;
      Laps(p, r, x, y, 366); if (!rivals) return; float x2 = x + 406, w2 = w - 406; Head(p, "ORDER", x2, y, w2); y += 32; var all = r.Rivals.Select(f => (f.Name, f.Time, You: false)).Append((Name: "You", r.Time, You: true)).OrderBy(f => f.Item2).ToList(); int me = all.FindIndex(f => f.Item3), most = 10, from = Math.Clamp(me - most/2, 0, Math.Max(0, all.Count - most));
      for (int i = from; i < Math.Min(all.Count, from + most); i++, y += 26) { var (name, time, you) = all[i]; Color ink = you ? Ui.Accent : Ui.Text; p.Text((i + 1).ToString(CultureInfo.InvariantCulture), x2, y, 16, Ui.Dim); p.Text(p.Fit(name, 16, 150, Style.Table), x2 + 28, y, 16, ink, -1, Style.Table); p.Text(Ui.Lap(time), x2 + 272, y, 16, ink, 1); p.Text(you ? "" : Ui.Diff(time - r.Time), x2 + w2, y, 16, Ui.Dim, 1); }
    }
  }
}
