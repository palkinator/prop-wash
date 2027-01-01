// Lettering on things in the world: signs, posters, the numbers of gates and drones. The letters are flat triangles of the same mesh as the thing itself; tools/letters.py cuts them out of the fonts and writes game/letters.bin.
namespace Wash {
  using System; using System.Collections.Generic; using System.Globalization; using System.IO; using Godot;

  public enum Letters { Stencil, Road, Poster, Script, Serif } // numbers of gates and drones; road signs, buses and labels; three kinds for shops and posters

  static class Glyphs {
    public sealed class Word { public Vector2[] P; public int[] I; public double W; } // capital letters are 1 high, the middle of the word is at 0, 0
    sealed class Kind { public readonly Dictionary<char, (float Step, Vector2[] P, int[] I)> Cut = new Dictionary<char, (float, Vector2[], int[])>(); public readonly Dictionary<(char, char), float> Kern = new Dictionary<(char, char), float>(); }
    static Kind[] kinds; static readonly Dictionary<(string, Letters), Word> done = new Dictionary<(string, Letters), Word>();

    static Kind[] Read() {
      const float u = 1/8000f; using var r = new BinaryReader(new MemoryStream(Godot.FileAccess.GetFileAsBytes("res://game/letters.bin"))); var all = new Kind[r.ReadByte()];
      for (int k = 0; k < all.Length; k++) {
        var d = all[k] = new Kind(); for (int n = r.ReadByte(); n > 0; n--) { char c = (char)r.ReadByte(); float step = r.ReadUInt16()*u; var p = new Vector2[r.ReadUInt16()]; var ix = new int[r.ReadUInt16()]; for (int i = 0; i < p.Length; i++) { float x = r.ReadInt16()*u; p[i] = new Vector2(x, r.ReadInt16()*u); } for (int i = 0; i < ix.Length; i++) ix[i] = r.ReadUInt16(); d.Cut[c] = (step, p, ix); }
        for (int n = r.ReadUInt16(); n > 0; n--) { char a = (char)r.ReadByte(), b = (char)r.ReadByte(); d.Kern[(a, b)] = r.ReadInt16()*u; }
      }
      return all;
    }

    public static Word Of(string text, Letters kind) {
      lock (done) { // the world is built on many threads
        text = kind == Letters.Script ? CultureInfo.InvariantCulture.TextInfo.ToTitleCase(text.ToLowerInvariant()) : text.ToUpperInvariant(); if (done.TryGetValue((text, kind), out var w)) return w;
        var d = (kinds ??= Read())[(int)kind]; float at = 0, l = 1e9f, r = -1e9f; var p = new List<Vector2>(); var ix = new List<int>();
        for (int j = 0; j < text.Length; j++) { if (j > 0 && d.Kern.TryGetValue((text[j - 1], text[j]), out float near)) at += near; if (!d.Cut.TryGetValue(text[j], out var g)) { at += 0.36f; continue; } int n = p.Count; foreach (var q in g.P) { p.Add(q + new Vector2(at, 0)); l = Math.Min(l, q.X + at); r = Math.Max(r, q.X + at); } foreach (int q in g.I) ix.Add(n + q); at += g.Step; }
        for (int j = 0; j < p.Count; j++) p[j] -= new Vector2((l + r)/2, 0); return done[(text, kind)] = new Word { P = p.ToArray(), I = ix.ToArray(), W = Math.Max(0, r - l) };
      }
    }
  }
}
