// What the player has reached: stars of the lessons, best times of the races. A text file, key=value, next to the settings; the best runs lie beside it as recorded flights.
namespace Wash {
  using System; using System.Collections.Generic; using System.Globalization; using System.IO; using System.Linq; using System.Text;

  public class Best { public double Time = double.NaN, Lap = double.NaN; public int Medal, Place; } // Medal 0 none, 1 bronze, 2 silver, 3 gold; Place: best finish against the rivals, 0 not yet
  public class Progress {
    readonly string dir; readonly SortedDictionary<string, double> all = new SortedDictionary<string, double>(StringComparer.Ordinal); string Where { get { return Path.Combine(dir, "progress.txt"); } }
    public Progress(string dir) { this.dir = dir; string[] lines; try { lines = File.ReadAllLines(Where); } catch (Exception) { return; } foreach (var l in lines) { int e = l.IndexOf('='); double v; if (e > 0 && double.TryParse(l.Substring(e + 1), NumberStyles.Float, CultureInfo.InvariantCulture, out v) && double.IsFinite(v) && v >= 0) all[l.Substring(0, e).Trim()] = v; } }
    double Get(string k, double none) { double v; return all.TryGetValue(k, out v) ? v : none; }
    bool Save() { var t = new StringBuilder(); foreach (var p in all) t.Append(p.Key).Append('=').Append(p.Value.ToString("0.####", CultureInfo.InvariantCulture)).Append("\r\n"); try { File.WriteAllText(Where + ".new", t.ToString()); File.Move(Where + ".new", Where, true); return true; } catch (Exception) { return false; } }

    public int Stars(string lesson) { return (int)Get("lesson." + lesson, 0); }            // 0 not passed, 1 to 3
    public bool Learned(string lesson, int stars) { if (stars <= Stars(lesson)) return false; all["lesson." + lesson] = stars; Save(); return true; } // true: better than before
    static string Key(string course, Mode m) { return "race." + course + "." + m.ToString().ToLowerInvariant(); }
    public Best Race(string course, Mode m) { string k = Key(course, m); return new Best { Time = Get(k + ".time", double.NaN), Lap = Get(k + ".lap", double.NaN), Medal = (int)Get(k + ".medal", 0), Place = (int)Get(k + ".place", 0) }; }
    public bool Raced(string course, Mode m, double time, double lap, int medal, int place, Flight run) { // true: a new best time, the run is kept as well
      string k = Key(course, m); var b = Race(course, m); bool better = !(b.Time <= time); if (better) { all[k + ".time"] = time; try { using (var f = File.Create(Run(course, m) + ".new")) Flight.Save(f, new List<Flight> { run }); File.Move(Run(course, m) + ".new", Run(course, m), true); } catch (Exception) { } }
      if (!(b.Lap <= lap) && !double.IsNaN(lap)) all[k + ".lap"] = lap; all[k + ".medal"] = Math.Max(b.Medal, medal); if (place > 0) all[k + ".place"] = b.Place == 0 ? place : Math.Min(b.Place, place); Save(); return better; }
    static string Game(string id, Mode m) { return "game." + id + "." + m.ToString().ToLowerInvariant(); }
    public Best Played(string id, Mode m) { string k = Game(id, m); return new Best { Time = Get(k + ".best", double.NaN), Medal = (int)Get(k + ".medal", 0) }; } // Time: the best points or the best time
    public bool Played(GameInfo g, Mode m, double score, int medal) { string k = Game(g.Id, m); double old = Get(k + ".best", double.NaN); bool better = double.IsNaN(old) || (g.Points ? score > old : score < old); if (better) all[k + ".best"] = score; all[k + ".medal"] = Math.Max(Get(k + ".medal", 0), medal); Save(); return better; }
    string Run(string course, Mode m) { return Path.Combine(dir, "best-" + course + "-" + m.ToString().ToLowerInvariant() + ".bin"); }
    public Flight BestRun(string course, Mode m) { try { using (var f = File.OpenRead(Run(course, m))) return Flight.Load(f).FirstOrDefault(); } catch (Exception) { return null; } }
  }
}
