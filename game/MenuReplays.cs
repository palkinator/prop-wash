// The page of the replays: the flights of this session, which are only in memory, and the saved ones; and the two buttons for the last flight on the pages after it.
namespace Wash {
  using System; using System.Collections.Generic; using System.Globalization; using System.Linq; using Godot;

  public partial class Menu {
    public Archive Films; public Film Current; public event Action<Film> Watch; int replay; Film doomed; string complaint = ""; Page veiled; int veiledAt; // Current: the flight that has just been flown, null if there is none worth it
    public void OpenReplays() { Films?.Scan(); complaint = ""; Sub(Page.Replays); replay = 0; focus = 0; Build(); }
    public void Veil() { veiled = page; veiledAt = focus; HideAll(); } public void Unveil() { if (veiled == Page.None) ShowMain(); else { Go(veiled, veiledAt); Hush(250); } } // away for a replay and back again
    public void Complain(string s) { complaint = s; QueueRedraw(); }
    static string Taken(Film f) { var t = f.Taken.ToLocalTime(); bool today = t.Date == DateTime.Now.Date; return today ? "today " + t.ToString("HH:mm", CultureInfo.InvariantCulture) : t.ToString("d MMM HH:mm", CultureInfo.InvariantCulture); }
    // how a flight went, in a few words
    public static string Sum(Challenge c) {
      if (c is Wash.Race r) return r.Passed ? Ui.Lap(r.Time) + ", " + Ui.Medals[Math.Clamp(r.Stars, 0, 3)].ToLowerInvariant() + (r.Rivals.Count > 0 ? ", " + Ui.Nth(r.Place) + " of " + (r.Rivals.Count + 1) : "") : "Not finished"; if (c is Game g) return g.Passed || g.Info.Points ? Worth(g.Info, g.Info.Points ? Math.Round(g.Score) : g.Score) + ", " + Ui.Medals[g.Passed ? Math.Clamp(g.Stars, 0, 3) : 0].ToLowerInvariant() : "Not finished"; return c == null ? "" : c.Passed ? c.Stars + " of 3 stars" : "Not passed"; }
    static string SaveWord(Film f) { return f.State == Film.Saving ? "Saving" : f.State == Film.Failed ? "Could not be saved" : f.File != "" && (f.Kept == 0 || f.N <= f.Kept) ? "Saved" : "Save this flight"; }
    void Replays2(Pen p, float x, float y, float w, ref int row) { // side by side: watch and save
      var f = Current; if (f == null) return; int r = row++; float half = (w - 8)/2; Button(p, x, y, half, "Watch the replay", r, () => Watch?.Invoke(f)); Button(p, x + half + 8, y, half, SaveWord(f), r, () => Films.Save(f)); }

    void ReplaysPage(Pen p) {
      var all = Films == null ? new List<Film>() : Films.All(); int n = all.Count; const float x = 40, y = 100, w = 556, h = 534; Title(p, "REPLAYS", "Every flight is filmed. What you don't save is gone when the game ends, or after " + Archive.Most + " more flights."); replay = Math.Clamp(replay, 0, Math.Max(0, n - 1));
      if (n == 0) { p.Text("Nothing here yet. Fly first, then come back.", x, 100, 18, Ui.Text); Button(p, x, 648, 140, "Back", 0, Return); return; }
      const float cp = 214, cw = 286, cl = 400, cd = 418; string[] heads = { "FLIGHT", "PLACE", "WAY", "LENGTH", "WHEN" }; float[] at = { 16, cp, cw, cl, cd }; for (int i = 0; i < 5; i++) p.Text(heads[i], x + at[i], 84, 13, Ui.Dim, i == 3 ? 1 : -1, true); p.HLine(x, 97, w, Ui.Line);
      int from, to; float step; Roll(p, x, y, w, h, n, replay, out from, out to, out step); if (n*32 < h) { step = 32; from = 0; to = n; }
      for (int i = 0; i < n; i++) { int k = i; var f = all[i]; float ly = y + (i - from)*step, m = ly + step/2; if (!Entry(p, x, ly, w, step - 1, i, i >= from && i < to, i == replay, () => { replay = k; complaint = ""; }, () => Watch?.Invoke(f))) continue;
        p.Text(p.Fit(f.Title, 16, cp - 24), x + 16, m, 16, Ui.Text); p.Text(In(f.Where), x + cp, m, 16, Ui.Text); p.Text(Ui.Modes[Math.Clamp((int)f.Mode, 0, 2)], x + cw, m, 16, Ui.Text); p.Text(Ui.Clock(f.Said_), x + cl, m, 16, Ui.Text, 1); p.Text(f.File == "" ? "not saved" : Taken(f), x + cd, m, 15, f.File == "" ? Ui.Amber : Ui.Dim); }
      door[0] = replay; Button(p, x, 648, 140, "Back", n, Return);

      var o = all[replay]; p.Text(p.Fit(o.Title, 24, W, true), X2, 84, 24, Ui.Text, -1, true); float q = 130; var drone = Models.All[Math.Clamp(o.Model, 0, Models.All.Count - 1)];
      Action<string, string> line = (a, b) => { if (b == "") return; p.Text(a, X2, q, 16, Ui.Dim); p.Text(p.Fit(b, 16, W - 130), X2 + 130, q, 16, Ui.Text); q += 28; }; line("Flown", Taken(o) + ", " + In(o.Where) + ", " + Ui.Modes[Math.Clamp((int)o.Mode, 0, 2)]); line("Length", Ui.Clock(o.Said_)); line("Result", o.Result); line("Drone", drone.Name + ", " + drone.Paints[Math.Clamp(o.Paint, 0, drone.Paints.Length - 1)]); line("File", o.File == "" ? "" : System.IO.Path.GetFileName(o.File));
      q += 14; Head(p, "CAMERAS IN A REPLAY", X2, q, W); q += 34; q = p.Para("Goggles: what you saw. Action camera: steady, on top of the drone. Behind. Around: turn it as you like. Beside: fixed places along your way. Mixed: all of them by turns. Free: fly the camera yourself.", X2, q, W, 16, 25, Ui.Text, 5) + 12; if (complaint != "") p.Text(complaint, X2, q, 16, Ui.Amber);
      float b = 472; door[1] = Button(p, X2, b, 276, "Watch", 0, () => Watch?.Invoke(o), true, 1); b += 46; if (o.File == "") Button(p, X2, b, 276, SaveWord(o), 1, () => Films.Save(o), false, 1); else { int id = items.Count; if (focus != id) doomed = null; Button(p, X2, b, 276, doomed == o ? "Really delete it? Press again" : "Delete", 1, () => { if (doomed != o) { doomed = o; return; } doomed = null; if (!Films.Delete(o, x => OS.MoveToTrash(x) == Error.Ok)) complaint = "The file could not be deleted."; else complaint = "It is in the recycle bin now."; }, false, 1); }
      b += 46; Button(p, X2, b, 276, "Open the folder", 2, () => { try { System.IO.Directory.CreateDirectory(Films.Dir); } catch (Exception) { } OS.ShellOpen(Films.Dir); }, false, 1); Foot(p, "Up, down: choose a flight     Enter or push the cap down: watch     Right: the buttons     Esc or button 1: back");
    }
  }
}
