// The city. ViewCityWalls.cs makes the houses, ViewCityGround.cs the streets and the land around, ViewCityParts.cs everything else that is solid, ViewCityLight.cs the light on all of it; street furniture and traffic are in ViewStreet*.cs.
namespace Wash {
  using System; using System.Collections.Generic; using System.Threading.Tasks; using Godot;

  public partial class View {
    City Town { get { return (City)M; } } readonly List<List<Geo.Part>> bricks = new List<List<Geo.Part>>();
    readonly Dictionary<string, ShaderMaterial> townLooks = new Dictionary<string, ShaderMaterial>(); Texture2D lampTex, planTex, groundTex; // by the names used in Faces: file of the shader, then what it draws
    void MakeTown() {
      faces = new Faces(); trims = new Shapes3[16]; rays = new Rays(M); Group(); Carpet(); Walls(); Parts();
      Parallel.Invoke(MakeDrone, () => faces.Light(rays), PlanTown, ShapeFar, PaintDistance, () => { PlantAll(); LightGround(); PaintLawns(); first = MakeCourse(M.Course, 4); }, () => { foreach (var s in trims) if (s != null) { Shade(s.G); bricks.Add(s.G.Parts()); } });
      trims = null; }
    static (string, string) Split(string look) { int i = look.IndexOf(' '); return i < 0 ? (look, "") : (look[..i], look.StartsWith("town ") ? "LOOK " + look[5..] : look[(i + 1)..]); }
    ShaderMaterial TownLook(string look) {
      if (townLooks.TryGetValue(look, out var m)) return m; var (file, define) = Split(look); m = townLooks[look] = Variant(file, define); m.SetShaderParameter("noise", noiseTex); m.SetShaderParameter("turf", turfTex); m.SetShaderParameter("lamp", lampTex); m.SetShaderParameter("plan", planTex); m.SetShaderParameter("shade", groundTex); m.SetShaderParameter("pano", skyPic); m.SetShaderParameter("sx", Array.ConvertAll(City.SX, v => (float)v)); m.SetShaderParameter("sy", Array.ConvertAll(City.SY, v => (float)v)); if (look == "spray") { m.SetShaderParameter("spray", sprayTex ??= GD.Load<Texture2D>("res://game/graffiti.png")); m.RenderPriority = -1; } return m; }
    void BuildTown() {
      Pictures(); lampTex = ImageTexture.CreateFromImage(Image.CreateFromData(Faces.Wide, faces.High, false, Image.Format.Rg8, faces.Pic)); planTex = Pic(PlanN, Image.Format.Rgba8, planPic, false); groundTex = Pic(LightN, Image.Format.Rg8, groundLight, false);
      foreach (var f in faces.Sets) { bool flat = f.Key.Item1 is "town_ground" or "town_lawn" or "town_water" or "spray"; AddChild(new MeshInstance3D { Mesh = Faces.Upload(f.Value, TownLook(f.Key.Item1)), CastShadow = flat ? GeometryInstance3D.ShadowCastingSetting.Off : GeometryInstance3D.ShadowCastingSetting.On }); }
      BuildShafts(); BuildNets(); foreach (var b in bricks) AddChild(new MeshInstance3D { Mesh = Geo.Upload(b, Skin) }); BuildGround(); bricks.Clear(); faces = null; groundLight = planPic = null; cloth = null; }
    void TownQuality() { foreach (var l in townLooks) { var (file, define) = Split(l.Key); l.Value.Shader = Code(file, quality > 0 ? define : define == "" ? "PLAIN" : define + "\n#define PLAIN"); } }
    // like every camera this one opens up indoors: how much of the sky can be seen from here decides how bright the picture is
    double gain = 1; V3 gainAt = new V3(1e6, 0, 0); void ShowTown(ViewState s, double dt) { V3 e = shot.Eye; double want = 1 + 0.80*(1 - Grain.St(0.05, 0.34, rays.Open(e))); if ((e - gainAt).Len2 > 64) gain = want; gainAt = e; gain += (want - gain)*(1 - Math.Exp(-dt/(want > gain ? 0.7 : 0.35))); env.TonemapExposure = (float)gain; }
  }
}
