// The drones to choose from. They differ only in how they look: all have the same size, weight and motors, so times and medals count for all of them. Drawn in game/ViewDrone.cs.
namespace Wash {
  using System.Collections.Generic;
  // Colours as they are seen (sRGB). Main: the part one notices first; Side: the second colour; Strap: battery strap; Prop: propellers; Front, Rear: lights; Tip: end of the tail, if it has another colour
  public class Coat { public string Name; public V3 Main, Side, Strap, Prop, Front, Rear, Tip; }
  public class Model { public string Id, Name, Text; public Coat[] Coats; public string[] Paints { get { return paints ??= System.Array.ConvertAll(Coats, c => c.Name); } } string[] paints; }
  public static class Models {
    public const int Bare = 0, Splinter = 1, Fretwork = 2, Matinee = 3, Milepost = 4, Humbug = 5;
    static V3 C(double r, double g, double b) { return new V3(r, g, b); }
    static readonly V3 dark = C(0.13, 0.13, 0.14), clear = C(0.62, 0.65, 0.67), smoke = C(0.20, 0.21, 0.23), ice = C(0.55, 0.80, 1.0), warm = C(1.0, 0.72, 0.40), red = C(1.0, 0.13, 0.04);
    static Coat Of(string name, V3 main, V3 side, V3 strap, V3 prop, V3 front, V3 rear, V3 tip = default) { return new Coat { Name = name, Main = main, Side = side, Strap = strap, Prop = prop, Front = front, Rear = rear, Tip = tip }; }
    public static readonly List<Model> All = new List<Model> {
      new Model { Id = "bare", Name = "Bare carbon", Text = "A freestyle frame with nothing on it that isn't needed. Easy to repair, and it shows.", Coats = new[] {
        Of("Orange", C(0.88, 0.36, 0.07), dark, dark, clear, ice, red), Of("Lime", C(0.52, 0.78, 0.10), dark, dark, smoke, ice, red), Of("Blue", C(0.10, 0.40, 0.86), dark, dark, C(0.30, 0.52, 0.80), ice, red), Of("Raw", C(0.62, 0.63, 0.65), dark, C(0.45, 0.46, 0.48), smoke, warm, red) } },
      new Model { Id = "splinter", Name = "Splinter", Text = "A racer under a printed shell, which is there to be scratched instead of the parts below.", Coats = new[] {
        Of("White and red", C(0.90, 0.90, 0.88), C(0.74, 0.06, 0.05), dark, C(0.60, 0.07, 0.06), ice, red), Of("Black and lime", C(0.12, 0.125, 0.13), C(0.60, 0.84, 0.10), dark, C(0.52, 0.72, 0.16), ice, C(0.45, 1.0, 0.10)), Of("Sea blue", C(0.06, 0.34, 0.52), C(0.95, 0.80, 0.20), dark, clear, warm, red), Of("Violet", C(0.38, 0.20, 0.62), C(0.90, 0.88, 0.84), dark, smoke, ice, C(1.0, 0.10, 0.45)) } },
      new Model { Id = "fretwork", Name = "Fretwork", Text = "Plywood cut with a fretsaw, brass posts and a leather strap. Built over one long winter.", Coats = new[] {
        Of("Birch", C(0.74, 0.58, 0.37), C(0.76, 0.56, 0.22), C(0.42, 0.24, 0.12), C(0.46, 0.32, 0.19), warm, red), Of("Walnut", C(0.42, 0.27, 0.16), C(0.80, 0.60, 0.24), C(0.20, 0.13, 0.09), C(0.80, 0.70, 0.52), warm, red), Of("Cherry", C(0.60, 0.29, 0.16), C(0.74, 0.75, 0.77), C(0.16, 0.15, 0.15), clear, warm, red), Of("Blue stain", C(0.22, 0.38, 0.50), C(0.80, 0.60, 0.24), C(0.42, 0.24, 0.12), C(0.72, 0.62, 0.44), warm, red) } },
      new Model { Id = "matinee", Name = "Matinee", Text = "A film drone: foam around the propellers and a big camera on a plate held by rubber balls.", Coats = new[] {
        Of("Graphite", C(0.78, 0.12, 0.10), C(0.17, 0.175, 0.185), dark, smoke, warm, red), Of("Studio white", C(0.12, 0.45, 0.62), C(0.84, 0.84, 0.82), dark, clear, warm, red), Of("Sand", C(0.80, 0.42, 0.12), C(0.66, 0.57, 0.43), C(0.30, 0.25, 0.19), smoke, warm, red), Of("Bottle green", C(0.86, 0.68, 0.24), C(0.10, 0.27, 0.21), dark, clear, warm, red) } },
      new Model { Id = "milepost", Name = "Milepost", Text = "An explorer with bent arms, a satellite receiver on a mast and a second battery on top.", Coats = new[] {
        Of("Olive", C(0.36, 0.40, 0.20), C(0.86, 0.46, 0.10), dark, smoke, warm, red), Of("Rescue", C(0.92, 0.36, 0.08), C(0.90, 0.90, 0.88), dark, C(0.80, 0.40, 0.14), ice, red), Of("Slate", C(0.32, 0.39, 0.46), C(0.86, 0.76, 0.22), C(0.22, 0.24, 0.28), clear, ice, red), Of("Desert", C(0.72, 0.60, 0.42), C(0.30, 0.22, 0.16), C(0.34, 0.27, 0.19), smoke, warm, red) } },
      new Model { Id = "humbug", Name = "Humbug", Text = "Striped, noisy and in a hurry. The feelers are aerials and the sting is one too.", Coats = new[] {
        Of("Honey", C(0.92, 0.62, 0.03), C(0.10, 0.095, 0.09), dark, C(0.72, 0.70, 0.62), warm, C(1.0, 0.45, 0.05)), Of("White tail", C(0.90, 0.72, 0.16), C(0.10, 0.095, 0.09), dark, clear, ice, red, C(0.88, 0.88, 0.85)), Of("Peppermint", C(0.88, 0.88, 0.85), C(0.62, 0.07, 0.09), dark, clear, ice, red), Of("Blue bottle", C(0.10, 0.50, 0.58), C(0.07, 0.08, 0.12), dark, smoke, ice, C(0.25, 1.0, 0.45)) } },
    };
    // which one an opponent flies, by his colour (0 is the player's own best run): four opponents, four drones
    static readonly int[] by = { Bare, Splinter, Humbug, Fretwork, Milepost };
    public static int For(int colour) { return by[(colour%by.Length + by.Length)%by.Length]; }
    public static Coat CoatOf(int model, int paint) { var c = All[System.Math.Clamp(model, 0, All.Count - 1)].Coats; return c[System.Math.Clamp(paint, 0, c.Length - 1)]; }
  }
}
