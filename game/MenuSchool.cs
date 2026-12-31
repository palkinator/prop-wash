// The page of the flight school: the lessons of one place on the left, the chosen one on the right. The switch between the places stands in the title line, so that every lesson of a place fits on the page.
namespace Wash {
  using System; using System.Collections.Generic; using System.Linq; using Godot;

  public partial class Menu {
    int lesson; static readonly string[] wayShort = { "The cap sets how fast the drone turns. Nothing levels it.", "The cap sets how far the drone tilts, its forward slide how fast it flies. Let go and it levels.", "The camera goes where the cap goes." };
    public void OpenSchool(string at = null) { var all = School.All; int i = at == null ? all.FindIndex(l => Stars(l.Id) == 0) : all.FindIndex(l => l.Id == at); lesson = Math.Max(0, i); Sub(Page.School); if (door[0] >= 0) focus = door[0]; follow = true; Build(); }
    static string Next(string id) { int i = School.All.FindIndex(l => l.Id == id); return i >= 0 && i + 1 < School.All.Count ? School.All[i + 1].Id : null; }

    readonly List<(string Head, int I)> lines = new List<(string, int)>(); // of the list: a heading or a lesson
    void SchoolPage(Pen p) {
      var all = School.All; int n = all.Count; const float x = 40, y = 66, w = 556, h = 577; if (n == 0) { Title(p, "FLIGHT SCHOOL"); Button(p, x, 648, 140, "Back", 0, Return); return; } lesson = Math.Clamp(lesson, 0, n - 1); Where here = all[lesson].Where; bool both = all.Any(l => l.Where != here);
      Title(p, "FLIGHT SCHOOL", all.Count(l => Stars(l.Id) > 0) + " of " + n + " lessons passed, " + all.Sum(l => Stars(l.Id)) + " of " + 3*n + " stars");
      if (both) { // the other place opens at its first lesson that is not passed yet
        Action<int> go = v => { var w = (Where)Math.Clamp(v, 0, 1); if (w == here) return; int i = all.FindIndex(l => l.Where == w && Stars(l.Id) == 0); lesson = i >= 0 ? i : all.FindIndex(l => l.Where == w); follow = true; }; int id = Add(p, new Item { Row = 0, Adj = d => go((int)here + d), Ok = () => go(1 - (int)here) }, 272, 0, 0, 0); Seg(p, id, 272, 20, 162, 30, placeNames.Select((q, i) => q + ", " + all.Count(l => (int)l.Where == i && Stars(l.Id) > 0) + " of " + all.Count(l => (int)l.Where == i)).ToArray(), (int)here, go);
      }
      lines.Clear(); int at = 0; string group = null; for (int i = 0; i < n; i++) { if (all[i].Where != here) continue; if (group == null || all[i].Group != group) lines.Add((group = all[i].Group ?? "", -1)); if (i == lesson) at = lines.Count; lines.Add((null, i)); }
      int from, to; float step; Roll(p, x, y, w, h, lines.Count, at, out from, out to, out step);
      for (int k = 0; k < lines.Count; k++) {
        float ly = y + (k - from)*step, c = ly + step/2; bool shown = k >= from && k < to; int i = lines[k].I; if (i < 0) { if (shown) { p.Text(lines[k].Head.ToUpperInvariant(), x, c + 2, 13, Ui.Dim, -1, true); p.HLine(x, ly + step - 2, w, Ui.Line); } continue; }
        var l = all[i]; bool seen = Entry(p, x, ly, w, step - 1, i + 1, shown, i == lesson, () => lesson = i, () => Begin(l.Id, false)); if (i == lesson) door[0] = items.Count - 1; if (!seen) continue;
        p.Text(p.Fit(l.Name, 16, 340), x + 16, c, 16, Ui.Text); p.Text(Ui.Modes[(int)l.Mode], x + 372, c, 15, Ui.Dim); p.Stars(x + w - 62, c, 11, Stars(l.Id));
      }
      Button(p, x, 648, 140, "Back", n + 1, Return);

      var o = all[lesson]; float q = 92; int got = Stars(o.Id); q = p.Para(o.Name, X2, q, W, 26, 32, Ui.Text, 2, true) + 2; p.Text(Ui.Modes[(int)o.Mode], X2, q, 16, Ui.Accent, -1, true); q = p.Para(wayShort[(int)o.Mode], X2 + 62, q, W - 62, 15, 21, Ui.Dim, 2) + 20;
      q = p.Para(o.Text ?? "", X2, q, W, 18, 27, Ui.Text, 10) + 14; p.Stars(X2, q, 16, got); p.Text(got == 0 ? "Not passed yet" : got + " of 3 stars", X2 + 78, q, 16, got == 0 ? Ui.Dim : Ui.Text); q = Math.Min(q + 34, 590);
      door[1] = Button(p, X2, q, 280, "Fly this lesson", 0, () => Begin(o.Id, false), true, 1); Button(p, X2 + 292, q, 280, "Watch the teacher", 0, () => Begin(o.Id, true), false, 1);
      Foot(p, "Up, down: choose a lesson" + (both ? ", at the top the place" : "") + "     Enter or push the cap down: fly it     Right: watch the teacher     Esc or button 1: back");
    }
  }
}
