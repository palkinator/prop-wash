// Renders the 3D view larger than the window and shows it through a wide lens and a radio link (shaders/video.gdshader).
namespace Wash {
  using System; using Godot;

  public partial class Video : Control {
    public readonly SubViewport Port = new SubViewport { RenderTargetUpdateMode = SubViewport.UpdateMode.Always, HandleInputLocally = false, GuiDisableInput = true, Msaa3D = Viewport.Msaa.Disabled };
    TextureRect sheet; ShaderMaterial mat; const double Bend = 0.6; double clock; public static double Fine = 1; public static double[] Scale = { 0.85, 1.0, 1.3 }; // of the picture in the goggles; the lens enlarges its middle, so more than 1 is still visible there. Fine: less for a headset, where the screen is smaller (Goggles.cs)
    public override void _Ready() {
      SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect); MouseFilter = MouseFilterEnum.Ignore; AddChild(Port); mat = new ShaderMaterial { Shader = GD.Load<Shader>("res://game/shaders/video.gdshader") };
      sheet = new TextureRect { Texture = Port.GetTexture(), Material = mat, ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.Scale, MouseFilter = MouseFilterEnum.Ignore }; sheet.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect); AddChild(sheet); mat.SetShaderParameter("view", Port.GetTexture());
    }
    static double R(double a) { return Math.Tan(Bend*a)/Bend; }
    double Aspect { get { return Math.Max(0.5, Size.X/Math.Max(1.0, Size.Y)); } }
    // horizontal angle that has to be rendered so that the corners of the bent picture are still covered, degrees
    public double Source(double fov) { double h = fov*Math.PI/360, k = Math.Sqrt(1 + 1/(Aspect*Aspect)), corner = Math.Min(1.47, Math.Atan(R(h)*k*Bend)/Bend); return Math.Atan(Math.Tan(corner)/k)*360/Math.PI; }
    // where a direction 'angle' above the middle lands on the screen, share of half the picture width; for the artificial horizon
    public static double Place(double angle, double fov) { return R(Math.Clamp(angle, -1.5, 1.5))/R(fov*Math.PI/360); }
    public void Sync(bool lens, double fov, int kind, double signal, double shake, int quality, double dt) {
      clock = (clock + dt)%1000; double scale = Scale[quality]*Fine*(lens ? 1 : 1/1.3); var want = new Vector2I(Math.Max(64, (int)Math.Round(Size.X*scale)), Math.Max(36, (int)Math.Round(Size.Y*scale))); if (Port.Size != want) Port.Size = want;
      mat.SetShaderParameter("kind", lens ? kind : 0); mat.SetShaderParameter("bend", lens ? Bend : 1.0); mat.SetShaderParameter("edge", R(fov*Math.PI/360)); mat.SetShaderParameter("source", Math.Tan(Source(fov)*Math.PI/360)); mat.SetShaderParameter("aspect", Aspect);
      mat.SetShaderParameter("signal", signal); mat.SetShaderParameter("jello", lens ? shake*0.003 : 0); mat.SetShaderParameter("lines", Size.Y); mat.SetShaderParameter("clock", clock);
    }
  }
}
