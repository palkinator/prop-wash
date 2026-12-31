// The chosen drone turning on a stand, for the menu. It has a small world of its own with three lamps, so it sees nothing of the landscape, and rests completely while it is not on the screen.
// Set Model and Paint at any time (see Models), give it any size; the background is transparent.
namespace Wash {
  using System; using Godot;

  public partial class ModelView : SubViewportContainer {
    public int Model, Paint; public double Turns = 0.35, Tilt = 24; // rad/s; how far the eye looks down on it, degrees
    SubViewport port; Camera3D cam; Node3D table; View.Craft craft; double turn = -0.6; static readonly double[] still = new double[4], whole = { 1, 1, 1, 1 };

    public ModelView() { Stretch = true; MouseFilter = MouseFilterEnum.Ignore; }
    public override void _Ready() { port = new SubViewport { OwnWorld3D = true, TransparentBg = true, HandleInputLocally = false, GuiDisableInput = true, Msaa3D = Viewport.Msaa.Msaa4X, PositionalShadowAtlasSize = 2048, PositionalShadowAtlas16Bits = false, RenderTargetUpdateMode = SubViewport.UpdateMode.Disabled }; AddChild(port); VisibilityChanged += Wake; Wake(); }
    void Wake() { bool on = IsVisibleInTree(); SetProcess(on); if (port != null) port.RenderTargetUpdateMode = on && craft != null ? SubViewport.UpdateMode.Always : SubViewport.UpdateMode.Disabled; }

    void Build() { // when it is seen for the first time
      var env = new Godot.Environment { BackgroundMode = Godot.Environment.BGMode.Color, BackgroundColor = new Color(0.05f, 0.055f, 0.06f), AmbientLightSource = Godot.Environment.AmbientSource.Sky, AmbientLightColor = new Color(0.8f, 0.85f, 0.9f), AmbientLightEnergy = 0.6f, ReflectedLightSource = Godot.Environment.ReflectionSource.Sky, TonemapMode = Godot.Environment.ToneMapper.Agx, TonemapExposure = 1.1f, TonemapWhite = 6 };
      env.Sky = new Sky { RadianceSize = Sky.RadianceSizeEnum.Size64, ProcessMode = Sky.ProcessModeEnum.Quality, SkyMaterial = new ProceduralSkyMaterial { SkyTopColor = new Color(0.62f, 0.66f, 0.70f), SkyHorizonColor = new Color(0.30f, 0.32f, 0.34f), GroundHorizonColor = new Color(0.16f, 0.17f, 0.18f), GroundBottomColor = new Color(0.05f, 0.05f, 0.05f), SunAngleMax = 0, EnergyMultiplier = 1 } }; // a bright ceiling and a dark floor, only seen in what shines
      port.AddChild(new WorldEnvironment { Environment = env }); port.AddChild(cam = new Camera3D { Near = 0.05f, Far = 5, Fov = 26, Current = true, Environment = env });
      Lamp(new Vector3(-0.55f, 0.75f, 0.50f), new Color(1f, 0.95f, 0.87f), 3.0f, true); Lamp(new Vector3(0.80f, 0.30f, 0.45f), new Color(0.80f, 0.90f, 1f), 0.8f, false); Lamp(new Vector3(0.25f, 0.55f, -0.80f), new Color(1f, 1f, 1f), 2.4f, false); // key with a shadow, fill, rim from behind
      port.AddChild(table = new Node3D()); var s = new Shapes3(); s.Ink(0.13, 0.135, 0.14, Mat.Rubber); s.Lathe(96, false, 0, -0.0320, 0.1500, -0.0320, 0.1530, -0.0310, 0.1530, -0.0215, 0.1515, -0.0202, 0, -0.0202); s.Ink(0.42, 0.44, 0.46, Mat.Metal); s.Lathe(96, false, 0.1532, -0.0275, 0.1532, -0.0255); table.AddChild(new MeshInstance3D { Mesh = Geo.Upload(s.G.Parts(), View.DroneSkin) }); craft = new View.Craft(); table.AddChild(craft.Node);
    }
    void Lamp(Vector3 at, Color c, float power, bool shade) { var l = new SpotLight3D { LightColor = c, LightEnergy = power, SpotRange = 3, SpotAngle = 20, SpotAttenuation = 0.6f, LightSize = 0, ShadowEnabled = shade, ShadowBias = 0.006f, ShadowNormalBias = 0.6f, ShadowBlur = 1.2f, Position = at }; port.AddChild(l); l.LookAtFromPosition(at, new Vector3(0, 0.01f, 0), Vector3.Up); }

    public override void _Process(double dt) {
      if (!View.Painted) return; if (craft == null) { Build(); Wake(); } craft.Wear(Model, Paint, false); craft.Show(false, 25, still, whole, 0); craft.Node.Visible = craft.Dressed; turn = Math.IEEERemainder(turn + Turns*Math.Min(dt, 0.1), 2*Math.PI); table.Rotation = new Vector3(0, (float)turn, 0);
      // as near as the drone fits in, whatever the shape of the window: 0.185 m to each side, 0.12 m up and down
      double a = Tilt*Math.PI/180, up = Math.Tan(cam.Fov*Math.PI/360), side = up*Math.Max(1, Size.X)/Math.Max(1, Size.Y), far = Math.Max((Model == Models.Matinee ? 0.186 : 0.172)/side, 0.105/up) + 0.06; cam.Position = new Vector3(0, (float)(0.014 + far*Math.Sin(a)), (float)(far*Math.Cos(a))); cam.LookAt(new Vector3(0, 0.014f, 0), Vector3.Up);
    }
  }
}
