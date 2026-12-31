// The films of the player: the last flights of this session, which are only in memory, and the saved ones, each a file in one folder.
namespace Wash {
  using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Threading.Tasks;

  public class Archive {
    public readonly string Dir; public readonly List<Film> Recent = new List<Film>(); readonly List<Film> saved = new List<Film>(); volatile bool stale = true; public const int Most = 8; // Recent: newest first
    public Archive(string dir) { Dir = dir; }
    public void Keep(Film f) { if (f == null || Recent.Contains(f)) return; Recent.Insert(0, f); if (Recent.Count > Most) Recent.RemoveRange(Most, Recent.Count - Most); }
    // what is in the folder; of every film only the head is read
    public void Scan() { stale = false; saved.Clear(); try { if (Directory.Exists(Dir)) foreach (var x in Directory.GetFiles(Dir, "*.flight")) { var f = Film.Peek(x); if (f != null) saved.Add(f); } } catch (Exception) { /* a folder that can't be read is an empty one */ } saved.Sort((a, b) => b.Taken.CompareTo(a.Taken)); }
    public int Saved { get { if (stale) Scan(); return saved.Count; } }
    public List<Film> All() { if (stale) Scan(); var l = Recent.Where(f => f.File == "").ToList(); l.AddRange(saved); return l; } // first what is not saved yet
    public Film Whole(Film f) { if (f == null || f.N > 0) return f; return Recent.Find(r => r.File == f.File && r.N > 0) ?? Film.Load(f.File); } // null: damaged

    static string Named(Film f) { string t = f.Title == "" ? "Flight" : f.Title; foreach (char c in Path.GetInvalidFileNameChars()) t = t.Replace(c.ToString(), ""); return f.Taken.ToLocalTime().ToString("yyyy-MM-dd HH-mm-ss") + " " + (t.Length > 60 ? t.Substring(0, 60) : t).Trim(); }
    public string Free(string dir, string name, string end) { string x = Path.Combine(dir, name + end); for (int i = 2; File.Exists(x); i++) x = Path.Combine(dir, name + " " + i + end); return x; } public static string NameOf(Film f) { return Named(f); }
    // The numbers are taken now, packing and writing them goes on in the background. A flight that has gone on since it was saved goes into the same file again.
    public Task Save(Film f) {
      if (f == null || f.N < 2 || f.State == Film.Saving || f.File != "" && f.N <= f.Kept) return Task.CompletedTask; f.State = Film.Saving; int n = f.N; byte[] head = f.Start(), body = f.Bytes();
      return Task.Run(() => { try { Directory.CreateDirectory(Dir); string x = f.File != "" ? f.File : Free(Dir, Named(f), ".flight"); Film.Write(x, head, body); f.Kept = n; f.File = x; f.State = Film.Done; stale = true; } catch (Exception) { f.State = Film.Failed; } }); }
    // away: how a file is thrown away, true if it worked
    public bool Delete(Film f, Func<string, bool> away) { if (f == null) return false; if (f.File != "" && !away(f.File)) return false; Recent.RemoveAll(r => r == f || f.File != "" && r.File == f.File); stale = true; return true; }
  }
}
