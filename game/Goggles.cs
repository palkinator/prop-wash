// The game in a headset (Meta Quest over a cable or the air, or any other with OpenXR), as if it were a pair of FPV goggles: a flat screen in the dark that goes with the head.
// Everything that is otherwise drawn in the window is drawn on Stage, a picture of its own, and the window shows a copy of it. In the headset the same picture is a layer of its own (a "quad"),
// which the headset puts straight on its display: sharper than a screen inside a 3D scene, and it stays in its place even when the game misses a frame.
// Vulkan has to know about the headset from its first moment, so the game starts anew for it, with --xr-mode on (Main.Wear). Without that, nothing here is ever touched.
namespace Wash {
  using System; using Godot;

  public partial class Goggles : Node {
    public const int W = 1920, H = 1080; const float Far = 2.5f, Wide = 78; // the picture; metres to the screen; degrees of the large screen for menus
    public readonly SubViewport Stage = new SubViewport { Name = "Stage", Size = new Vector2I(W, H), RenderTargetUpdateMode = SubViewport.UpdateMode.Always }; // Name: for the tests
    public readonly SubViewport Sheet = new SubViewport { Size = new Vector2I(W, H), RenderTargetUpdateMode = SubViewport.UpdateMode.Always, Disable3D = true, GuiDisableInput = true }; readonly SubViewport world = new SubViewport { Size = new Vector2I(1024, 1024), RenderTargetUpdateMode = SubViewport.UpdateMode.Always, OwnWorld3D = true, GuiDisableInput = true };
    SubViewportContainer copy; XROrigin3D room; XRCamera3D head; OpenXRCompositionLayerQuad quad; OpenXRInterface xr; Transform3D stand = Transform3D.Identity; bool standing; double since;
    public double Angle = 54; public bool Fixed = true, Reading; // width of the screen in degrees; it goes with the head; a menu or a replay is open: a large screen that stands in the room
    public bool Worn { get; private set; } public bool Native { get { return quad.IsNativelySupported(); } } public event Action Off, Gone; // Off: the headset was taken off or shows something else; Gone: it has ended the game, or the connection is lost
    public Vector3 Gaze { get { return head.GlobalBasis.Z*-1; } } public Transform3D Screen { get { return quad.GlobalTransform; } } public Vector2 Spread { get { return quad.QuadSize; } } public Transform3D Head { get { return head.GlobalTransform; } } // for the tests

    public static OpenXRInterface Find() { var x = XRServer.FindInterface("OpenXR") as OpenXRInterface; return x != null && x.IsInitialized() ? x : null; } // the headset, if the game was started for one and it is there
    public static bool Runtime { get { try { return !string.IsNullOrEmpty(System.Environment.GetEnvironmentVariable("XR_RUNTIME_JSON")) || OperatingSystem.IsWindows() && Microsoft.Win32.Registry.GetValue(@"HKEY_LOCAL_MACHINE\SOFTWARE\Khronos\OpenXR\1", "ActiveRuntime", null) is string { Length: > 0 }; } catch (Exception) { return true; } } } // is there a program that drives headsets at all
    public Goggles() { } public Goggles(OpenXRInterface x) { xr = x; }

    public override void _Ready() {
      var back = new CanvasLayer { Layer = 0 }; AddChild(back); back.AddChild(new ColorRect { Color = Colors.Black, AnchorRight = 1, AnchorBottom = 1, MouseFilter = Control.MouseFilterEnum.Ignore }); back.AddChild(copy = new SubViewportContainer { Stretch = false, TextureFilter = CanvasItem.TextureFilterEnum.Linear }); copy.AddChild(Stage);
      AddChild(Sheet); var t = new TextureRect { Texture = Stage.GetTexture(), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, Size = new Vector2(W, H), Material = new ShaderMaterial { Shader = GD.Load<Shader>("res://game/shaders/screen.gdshader") } }; Sheet.AddChild(t); // the layer takes its picture away from a viewport for good, so it gets one of its own
      AddChild(world); world.AddChild(new WorldEnvironment { Environment = new Godot.Environment { BackgroundMode = Godot.Environment.BGMode.Color, BackgroundColor = Colors.Black, AmbientLightSource = Godot.Environment.AmbientSource.Disabled } }); world.AddChild(room = new XROrigin3D()); room.AddChild(head = new XRCamera3D()); room.AddChild(quad = new OpenXRCompositionLayerQuad { SortOrder = 1, AlphaBlend = false, LayerViewport = Sheet, QuadSize = Size(Angle) });
      if (xr == null) return; DisplayServer.WindowSetVsyncMode(DisplayServer.VSyncMode.Disabled); // the headset sets the pace
      xr.SessionFocussed += () => { Worn = quad.Visible = true; standing = false; }; xr.SessionVisible += () => { Away(); quad.Visible = true; }; xr.SessionSynchronized += () => { Away(); quad.Visible = false; }; xr.SessionStopping += () => { Away(); quad.Visible = false; }; // visible: a menu of the headset lies over the game; synchronized: nothing is shown, and a layer would only fill the log with complaints
      xr.UserPresenceChanged += here => { if (here) { Worn = true; standing = false; } else Away(); }; xr.PoseRecentered += () => standing = false; xr.SessionLossPending += Lost; xr.InstanceExiting += Lost; world.UseXR = true;
    }
    // How large the view has to be drawn, as a share of the picture: 1.4 points for every point that the screen covers in the headset. 54 degrees are some 830 points on a Quest 2; the rest of 1920 would be work for nothing, and the graphics card has Link to feed as well
    public double Fine { get; private set; } = 0.65; public bool Full; int looked; public Rid[] Ports { get { return new[] { Stage.GetViewportRid(), Sheet.GetViewportRid(), world.GetViewportRid() }; } } // Full, Ports: for the tests
    void Look() { if (Full) { Fine = 1; return; } double wide = 2.25; /* tangents from the left to the right edge of an eye, Quest 2 */ if (Worn) { double p = xr.GetProjectionForView(0, 1, 0.1, 100).X.X; if (p > 0.2 && p < 5) wide = 2/p; } Fine = Math.Clamp(1.4*xr.GetRenderTargetSize().X*quad.QuadSize.X/Far/wide/W, 0.5, 0.9); }
    void Away() { if (Worn) { Worn = false; Off?.Invoke(); } }
    void Lost() { Worn = quad.Visible = false; world.UseXR = false; world.RenderTargetUpdateMode = Sheet.RenderTargetUpdateMode = SubViewport.UpdateMode.Disabled; DisplayServer.WindowSetVsyncMode(DisplayServer.VSyncMode.Enabled); Gone?.Invoke(); }
    static Vector2 Size(double deg) { float w = 2*Far*(float)Math.Tan(deg*Math.PI/360); return new Vector2(w, w*H/W); }

    public override void _Process(double dt) {
      var z = copy.GetViewportRect().Size; float k = Math.Min(z.X/W, z.Y/H); copy.Scale = new Vector2(k, k); copy.Position = ((z - new Vector2(W, H)*k)/2).Round();
      bool free = Reading || !Fixed; double want = Reading ? Math.Max(Wide, Angle) : Angle; since += dt; if (!free) standing = false; else if (!standing && since > 0.1) { var f = head.GlobalBasis.Z*-1; stand = new Transform3D(new Basis(Vector3.Up, Mathf.Atan2(-f.X, -f.Z)), head.GlobalPosition); standing = true; } // in front of where the head looks at this moment, upright
      var size = Size(want); if (quad.QuadSize != size) { quad.QuadSize = size; looked = 0; } if (xr != null && looked-- <= 0) { looked = 60; Look(); } quad.GlobalTransform = (free ? stand : head.GlobalTransform)*new Transform3D(Basis.Identity, new Vector3(0, 0, -Far));
    }
  }
}
