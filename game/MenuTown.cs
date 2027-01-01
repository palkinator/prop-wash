// The city from above for the small maps: outlines of the houses and where the things of the games are. It is measured once, in the background, on a city of its own that is thrown away afterwards.
namespace Wash {
  using System; using System.Collections.Generic; using System.Linq; using System.Threading.Tasks; using Godot;

  public partial class Menu {
    class Spots { public Vector2 Start, Nose; public readonly List<(Vector2 At, string Kind)> Things = new List<(Vector2, string)>(); } // where a game begins and what is waiting there
    class Survey { public readonly List<Rect2> Houses = new List<Rect2>(), Decks = new List<Rect2>(); public readonly Dictionary<string, Spots> Games = new Dictionary<string, Spots>(); } // metres, y to the south. Decks: roofs that can be flown under
    static volatile Survey survey; static Task measuring;
    static Rect2 Area(double x0, double x1, double y0, double y1) { return new Rect2((float)x0, -(float)y1, (float)(x1 - x0), (float)(y1 - y0)); }
    static void Measure() { if (measuring == null) measuring = Task.Run(() => { var s = new Survey(); try { Look(s); } catch (Exception) { /* then the map shows only the streets */ } survey = s; }); }
    static void Look(Survey s) {
      var city = new City(); foreach (var b in city.Blocks) if (b.Lo.Z < 4) s.Houses.Add(Area(b.Lo.X, b.Hi.X, b.Lo.Y, b.Hi.Y)); s.Decks.Add(Area(42, 98, -15, 15)); s.Decks.Add(Area(City.WX0, City.WX1, City.WY0, City.WY1)); s.Decks.Add(Area(160, 186, -146, -130)); s.Houses.Add(Area(131.5, 136.5, -143.5, -138.5)); /* the foundry, its boiler house and the chimney */ // without the storeys over the arches, so that the passages stay open; the market hall and the foundry are not in Blocks
      foreach (var b in city.Beams) if (!b.Round && b.At.P.Z > 2 && b.Half.X*b.Half.Y*4 > 60) { V3 c = b.At.P, x = b.At.X*b.Half.X, y = b.At.Y*b.Half.Y; double hx = Math.Abs(x.X) + Math.Abs(y.X), hy = Math.Abs(x.Y) + Math.Abs(y.Y); var r = Area(c.X - hx, c.X + hx, c.Y - hy, c.Y + hy); if (!s.Decks.Any(d => d.Encloses(r))) s.Decks.Add(r); } // car park, building site, railway
      for (int i = city.Spot0; i < city.Spot1; i++) { var q = city.Solids[i]; if (q.Hi.Z - q.Lo.Z > 0 && (q.Hi.X - q.Lo.X)*(q.Hi.Y - q.Lo.Y) > 3 && q.Lo.Z < 16) s.Decks.Add(Area(q.Lo.X, q.Hi.X, q.Lo.Y, q.Hi.Y)); } // containers, chapel, ruin and the rest of sim/Spots.cs
      Place field = null; foreach (var g in Wash.Games.All) try {
        if (g.Where == Where.Meadow && field == null) field = Place.Make(Where.Meadow); var t = g.Make(g.Where == Where.City ? city : field, g.Only ?? Mode.Acro); if (t == null) continue; Func<V3, Vector2> flat = v => new Vector2((float)v.X, -(float)v.Y); var q = new Spots { Start = flat(t.Start), Nose = new Vector2((float)Math.Cos(t.Yaw), -(float)Math.Sin(t.Yaw)) };
        foreach (var o in t.Things) if (o.Kind == "target" || o.Kind == "fuse" || o.Kind != "parcel" && o.Kind != "leader" && !o.Gone) q.Things.Add((flat(o.At.P), o.Kind)); foreach (var o in t.Course?.Gates ?? new List<Gate>()) q.Things.Add((flat(o.At.P), "gate")); if (t.Guide != null) for (double at = 0; at < t.Guide.Time; at += 1) q.Things.Add((flat(t.Guide.At(at).P), "way")); s.Games[g.Id] = q; } catch (Exception) { } // targets count even when they are not shown yet; parcels lie at the start. A game that can't be made has no map, the others still have one
    }

    static readonly Color ground = new Color(0.066f, 0.074f, 0.072f), street = new Color(0.125f, 0.135f, 0.132f), house = new Color(0.235f, 0.25f, 0.245f), deck = new Color(0.175f, 0.187f, 0.183f), water = new Color(0.10f, 0.19f, 0.24f);
    // the streets and houses below a map. frame: the map in design units; mid: which point in metres lies in its middle; k: units per metre
    static void Town(Pen p, Rect2 frame, Vector2 mid, float k) {
      Action<Rect2, Color> put = (r, c) => { var q = new Rect2(frame.GetCenter() + (r.Position - mid)*k, r.Size*k).Intersection(frame); if (q.Size.X > 0.3f && q.Size.Y > 0.3f) p.Fill(q.Position.X, q.Position.Y, q.Size.X, q.Size.Y, c); }; const double far = 900;
      p.Fill(frame.Position.X, frame.Position.Y, frame.Size.X, frame.Size.Y, ground); foreach (double y in City.SY) put(Area(-far, far, y - City.Street, y + City.Street), street); put(Area(-far, far, City.Canal - 8, City.Canal + 8), water); foreach (double x in City.SX) put(Area(x - City.Street, x + City.Street, -far, far), street); // the streets along y cross the canal on bridges
      var s = survey; if (s == null) { Measure(); return; } foreach (var r in s.Decks) put(r, deck); foreach (var r in s.Houses) put(r, house);
    }
  }
}
