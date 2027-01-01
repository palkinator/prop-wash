// Everything the pilot sees: sky, land, trees, gates, the drone, and the cameras. One View per place; Main keeps both and has one of them in the scene. Reads ViewState, never changes the simulation.
// Rig axes (x, y, z) become Godot axes (x, z, -y). Slow work is done on other threads, see Prepare; nothing is loaded from disk except the shaders and the finished sky.
namespace Wash {
  using System; using System.Collections.Generic; using System.IO; using System.IO.Compression; using System.Threading.Tasks; using Godot;

  public partial class View : Node3D {
    readonly Place M; Meadow F { get { return (Meadow)M; } } readonly bool town; readonly Task mine; public bool Ready { get { return mine.IsCompleted; } } // F: only asked for in the meadow
     static Task common, grain; int quality = 1; bool built; Camera3D cam; DirectionalLight3D sun; Godot.Environment env; ShaderMaterial skyMat; ShaderMaterial paint; SubViewport skyView; int skyFrames; bool drawn = true; static int Bands { get { return Repaint ? 512 : 96; } }
    public Camera3D Eye { get { return cam; } } public bool SkyDone { get { return skyFrames >= Bands + 3; } }
    public int Quality { get { return quality; } set { value = Math.Clamp(value, 0, 2); if (value == quality && built) return; quality = value; if (built && IsInsideTree()) ApplyQuality(); } }
    // for the first start: 2 on a separate graphics card, 1 on a newer integrated one, 0 on the rest
    public static int SuggestedQuality { get { var t = RenderingServer.GetVideoAdapterType(); if (t == RenderingDevice.DeviceType.DiscreteGpu) return 2; string n = RenderingServer.GetVideoAdapterName(); return n.Contains("Iris") || n.Contains("Arc") || n.Contains("Radeon") ? 1 : 0; } }

    static Vector3 G(V3 p) { return new Vector3((float)p.X, (float)p.Z, (float)-p.Y); }
    static Transform3D G(Pose p) { return new Transform3D(new Basis(new Quaternion((float)p.R.X, (float)p.R.Z, (float)-p.R.Y, (float)p.R.W).Normalized()), G(p.P)); }
    static ShaderMaterial Shaded(string name) { return new ShaderMaterial { Shader = GD.Load<Shader>("res://game/shaders/" + name + ".gdshader") }; }

    static readonly Dictionary<string, Shader> variants = new Dictionary<string, Shader>();
    static Shader Code(string name, string define) { Shader v; if (!variants.TryGetValue(name + define, out v)) { v = GD.Load<Shader>("res://game/shaders/" + name + ".gdshader"); if (define != "") v = new Shader { Code = "#define " + define + "\n" + v.Code }; variants[name + define] = v; } return v; }
    static ShaderMaterial Variant(string name, string define) { return new ShaderMaterial { Shader = Code(name, define) }; }

    // pictures and trees that do not depend on the meadow; call as early as possible
    public static void Prepare() {
      if (common != null) return; grain = Task.Run(Grain.Make); common = Task.WhenAll(Task.Run(() => { grain.Wait(); Parallel.Invoke(PaintTurf, PaintSward, BarkArt.Make); }), Task.Run(() => { leafArt = LeafArt.Make(); var a = new TreeArt[8]; Parallel.For(0, 8, k => { a[k] = new TreeArt(k, leafArt); }); arts = a; }));
    }
    public View(Place place) {
      M = place; town = place is City; Name = town ? "City" : "Meadow"; Prepare();
      mine = Task.Run(() => { grain.Wait(); if (town) MakeTown(); else Parallel.Invoke(MakeThings, ShapeLand, PaintYard, PaintDistance, () => { PlantAll(); PaintMaps(); shadeKeep = shadePic; first = MakeCourse(M.Course, 4); }); common.Wait(); });
    }
    public View() : this(new Meadow()) { }
    partial void BuildStreet(); partial void ShowStreet(ViewState s, double dt); partial void BuildPlay(); partial void ShowPlay(ViewState s, double dt); // lamps, vehicles, furniture; things of a game: ViewStreet.cs, ViewPlay.cs

    static bool globals; static void Global(string n, RenderingServer.GlobalShaderParameterType t, Variant v) { if (!globals) RenderingServer.GlobalShaderParameterAdd(n, t, v); else RenderingServer.GlobalShaderParameterSet(n, v); }
    void Drawn() { drawn = true; }
    void Globals() { // shared by both places: set again whenever this one comes onto the stage
      Global("wash_sun", RenderingServer.GlobalShaderParameterType.Vec3, G(SunDir)); Global("wash_wind", RenderingServer.GlobalShaderParameterType.Vec4, new Vector4(1, 0, 0, 0)); Global("wash_drift", RenderingServer.GlobalShaderParameterType.Vec4, Vector4.Zero); Global("wash_drone", RenderingServer.GlobalShaderParameterType.Vec4, Vector4.Zero);
      Global("wash_eye", RenderingServer.GlobalShaderParameterType.Vec4, new Vector4(0, 0, 0, 1)); Global("wash_far", RenderingServer.GlobalShaderParameterType.Vec4, new Vector4(100, 140, 150, 170)); Global("wash_px", RenderingServer.GlobalShaderParameterType.Float, 0.002f); globals = true;
    }
    public override void _EnterTree() { Globals(); if (!built) Build(); ApplyQuality(); RenderingServer.FramePostDraw += Drawn; }
    public override void _ExitTree() { RenderingServer.FramePostDraw -= Drawn; }
    void Build() {
      mine.Wait(); built = true; var s = G(SunDir);
      sun = new DirectionalLight3D { LightColor = new Color(1f, 0.90f, 0.77f), LightEnergy = 2.9f, ShadowEnabled = true, SkyMode = DirectionalLight3D.SkyModeEnum.LightOnly, DirectionalShadowFadeStart = 0.8f, ShadowBias = 0.03f, ShadowNormalBias = 1.2f, ShadowBlur = 2.0f, Basis = Basis.LookingAt(-s, Vector3.Up) }; AddChild(sun);
      // the sky was painted by skybake.gdshader and saved (Main --paint); without the file the graphics card paints it now, strip by strip
      var ready = Repaint ? null : skyPic ??= LoadSky(); var wide = new Vector2I(SkyW, SkyH); if (ready == null) { paint = Shaded("skybake"); paint.SetShaderParameter("sun", s); paint.SetShaderParameter("band", Vector2.Zero); skyView = new SubViewport { Size = wide, UseHdr2D = true, TransparentBg = true, Disable3D = true, RenderTargetUpdateMode = SubViewport.UpdateMode.Always, RenderTargetClearMode = SubViewport.ClearMode.Never, HandleInputLocally = false, GuiDisableInput = true }; skyView.AddChild(new ColorRect { Material = paint, Size = wide }); AddChild(skyView); } else skyFrames = Bands + 3;
      skyMat = Shaded("sky"); skyMat.SetShaderParameter("sun", s); skyMat.SetShaderParameter("pano", ready ?? (Texture2D)skyView.GetTexture()); if (ready != null) { skyMat.SetShaderParameter("ready", 1f); skyMat.SetShaderParameter("gain", SkyGain); }
      env = new Godot.Environment { BackgroundMode = Godot.Environment.BGMode.Sky, Sky = new Sky { SkyMaterial = skyMat, ProcessMode = Sky.ProcessModeEnum.Quality, RadianceSize = Sky.RadianceSizeEnum.Size128 }, AmbientLightSource = Godot.Environment.AmbientSource.Sky, AmbientLightEnergy = 1f, ReflectedLightSource = Godot.Environment.ReflectionSource.Sky,
        TonemapMode = Godot.Environment.ToneMapper.Agx, TonemapExposure = 1.0f, TonemapWhite = 6f, FogEnabled = true, FogMode = Godot.Environment.FogModeEnum.Exponential, FogDensity = 0.00026f, FogAerialPerspective = 0, FogLightColor = new Color(0.60f, 0.69f, 0.80f), FogLightEnergy = 0.62f, FogSunScatter = 0.10f, FogSkyAffect = 0 };
      if (town) skyMat.SetShaderParameter("below", new Color(0.36f, 0.35f, 0.34f)); AddChild(new WorldEnvironment { Environment = env }); cam = new Camera3D { Near = 0.012f, Far = 7000, KeepAspect = Camera3D.KeepAspectEnum.Width, Current = true }; AddChild(cam);
      if (town) { BuildTown(); BuildTrees(); } else { BuildLand(); BuildTrees(); BuildThings(); } BuildCourse(); BuildDrone(); BuildMates(); BuildGuide(); BuildStreet(); BuildPlay();
    }

    // half floats, red green blue and brightness of the sun; low and high bytes apart, which packs better
    const int SkyW = 4096, SkyH = 1024; const string SkyFile = "res://game/sky.bin"; public static bool Repaint;
    static Texture2D skyPic; static Texture2D LoadSky() {
      if (!Godot.FileAccess.FileExists(SkyFile)) return null; int n = SkyW*SkyH*4; var apart = new byte[n*2]; using (var z = new BrotliStream(new MemoryStream(Godot.FileAccess.GetFileAsBytes(SkyFile)), CompressionMode.Decompress)) z.ReadExactly(apart); var b = new byte[n*2];
      Parallel.For(0, 4, c => { for (int i = c*n/4; i < (c + 1)*n/4; i++) { int o = i/4 + (i%4)*(n/4); b[i*2] = apart[o]; b[i*2 + 1] = apart[n + o]; } }); return ImageTexture.CreateFromImage(Image.CreateFromData(SkyW, SkyH, false, Image.Format.Rgbah, b));
    }
    public void SaveSky(string file) {
      var im = skyView.GetTexture().GetImage(); if (im.GetFormat() != Image.Format.Rgbah) throw new Exception("sky format " + im.GetFormat()); var b = im.GetData(); int n = SkyW*SkyH*4; var apart = new byte[n*2];
      for (int i = 0; i < n; i++) { int v = b[i*2] | b[i*2 + 1] << 8, o = i/4 + (i%4)*(n/4); v = Math.Min(0x7bff, v + 2) & ~3; apart[o] = (byte)v; apart[n + o] = (byte)(v >> 8); } // the last two of ten bits are noise
      using var f = File.Create(file); using var z = new BrotliStream(f, CompressionLevel.SmallestSize); z.Write(apart);
    }

    public Pose Lookout { get { var t = cam.GlobalTransform; Func<Vector3, V3> v = q => new V3(q.X, -q.Z, q.Y); return new Pose(v(t.Origin), Quat.LookZ(v(t.Basis.Y), v(-t.Basis.Z))); } } // where the camera is and how it looks: X ahead, Z up
    public Vector2 Where(V3 p) { var g = G(p); return cam.IsPositionBehind(g) ? new Vector2(-1, -1) : cam.UnprojectPosition(g)/GetViewport().GetVisibleRect().Size; } // 0..1 across the picture

    void ApplyQuality() {
      var v = GetViewport(); int q = quality; v.Msaa3D = q == 0 ? Viewport.Msaa.Disabled : Viewport.Msaa.Msaa2X; v.ScreenSpaceAA = q == 0 ? Viewport.ScreenSpaceAAEnum.Fxaa : Viewport.ScreenSpaceAAEnum.Disabled; v.UseTaa = false;
      sun.DirectionalShadowMode = q > 0 ? DirectionalLight3D.ShadowMode.Parallel4Splits : DirectionalLight3D.ShadowMode.Parallel2Splits; sun.DirectionalShadowMaxDistance = q == 0 ? 30 : q == 1 ? 40 : 48; sun.DirectionalShadowSplit1 = sun.DirectionalShadowMode == DirectionalLight3D.ShadowMode.Parallel4Splits ? 0.07f : 0.10f; sun.DirectionalShadowSplit2 = 0.2f; sun.DirectionalShadowSplit3 = 0.5f; sun.DirectionalShadowBlendSplits = false; // further out the shade computed at start is enough
      RenderingServer.DirectionalShadowAtlasSetSize(q == 0 ? 2048 : q == 1 ? 2560 : 3584, true); RenderingServer.DirectionalSoftShadowFilterSetQuality(q == 0 ? RenderingServer.ShadowQuality.Hard : RenderingServer.ShadowQuality.SoftLow);
      shadeTo = sun.DirectionalShadowMaxDistance; string plain = q == 0 ? "PLAIN" : ""; foreach (var m in leafMat) m.Shader = Code("leaf", plain); flatMat.Shader = Code("faraway", plain); foreach (var l in layers) if (l.Inner > 0) l.Mat.Shader = Code("grass", l.Look + (q == 0 ? "\n#define PLAIN" : "")); // without multisampling soft edges are of no use
      TownQuality(); closeTo = q == 0 ? 14 : q == 1 ? 17 : 28; flatFrom = q == 0 ? 40 : q == 1 ? 48 : 64; flatTo = flatFrom*1.14; SowGrass();
    }

    // ---------- every frame ----------
    double clock; V3 drift; ViewState now; public V3 Detail = V3.Zero; // for pictures: the detailed ground is laid round a place so far from the camera, to see from above how it changes with the distance
    public void Sync(ViewState s, double dt) {
      if (!built) return; now = s; dt = Math.Clamp(dt, 0, 0.1); clock += dt; drift += new V3(s.Wind.X, s.Wind.Y, 0)*dt;
      if (skyFrames < Bands + 3 && drawn) { drawn = false; int k = skyFrames++; // one strip per picture really drawn, however often this is called
        if (k < Bands) paint.SetShaderParameter("band", new Vector2(k/(float)Bands, (k + 1f)/Bands)); else if (k == Bands) { paint.SetShaderParameter("band", Vector2.Zero); skyView.RenderTargetUpdateMode = SubViewport.UpdateMode.Disabled; } else { skyMat.SetShaderParameter("ready", 1f); skyMat.SetShaderParameter("gain", k == Bands + 1 ? SkyGain*0.999f : SkyGain); } } // the picture is complete now: the change makes Godot compute the ambient light again
      Aim(s, dt); double tan = Math.Tan(shot.Fov*Math.PI/360); var view = GetViewport().GetVisibleRect().Size; double zoom = Math.Max(1, Math.Tan(60*Math.PI/180)/tan*view.X/1600), aspect = view.X/Math.Max(1, view.Y); if (zoom < 2) zoom = 1 + (zoom - 1)*(zoom - 1); // the larger picture for the lens (Video.cs) needs hardly more detail
      cam.Transform = shot.At; cam.Fov = (float)shot.Fov;
      V3 eye = shot.Eye, body = s.Camera == Cam.Fpv || s.Free ? s.Eye.P : s.Drone.P, mid = V3.Lerp(eye, body, Math.Clamp((zoom - 1.6)/1.5, 0, 1)); // through the telephoto lens the detailed grass is wanted where the drone is
      double wind = new V3(s.Wind.X, s.Wind.Y, 0).Len; V3 w = wind > 0.05 ? s.Wind/wind : V3.UX; double push = 0; for (int i = 0; i < 4; i++) push += s.Push[i]; double down = Math.Clamp(s.Drone.Z.Z, 0, 1)*Math.Clamp(push/7, 0, 1.6)*Math.Exp(-Math.Max(0, s.Ground)/1.6); if (s.Free || s.Bare) down = 0;
      RenderingServer.GlobalShaderParameterSet("wash_wind", new Vector4((float)w.X, (float)-w.Y, (float)wind, 0)); RenderingServer.GlobalShaderParameterSet("wash_drift", new Vector4((float)drift.X, (float)-drift.Y, (float)(clock%3600), 0)); mid += Detail; var d = G(body); RenderingServer.GlobalShaderParameterSet("wash_drone", new Vector4(d.X, d.Y, d.Z, (float)Math.Min(1, down)));
      double near = Math.Min(zoom, 370/flatTo); /* real trees stand only as far as 455 m from the pad; further out there are none to take the place of the flat ones */ var e = G(mid); RenderingServer.GlobalShaderParameterSet("wash_eye", new Vector4(e.X, e.Y, e.Z, (float)near)); RenderingServer.GlobalShaderParameterSet("wash_far", new Vector4((float)(shadeTo*0.8), (float)shadeTo, (float)flatFrom, (float)flatTo)); RenderingServer.GlobalShaderParameterSet("wash_px", (float)(2*tan/view.X));
      MoveGrass(mid); PickTrees(shot.At, shot.Fov*Math.PI/180, aspect, near); ShowDrone(s, dt); if (town) ShowTown(s, dt); else ShowThings(s, dt); ShowCourse(); ShowGuide(s, dt, tan); ShowStreet(s, dt); ShowPlay(s, dt);
    }
    const float SkyGain = 0.5f;

    // ---------- cameras ----------
    struct Shot { public V3 Eye; public Transform3D At; public double Fov; } Shot shot; Cam last = (Cam)(-1);
    public static readonly V3 Lens = new V3(0.066, 0, 0.019); // of the FPV camera, in the frame of the drone
    static Shot From(V3 eye, V3 fwd, V3 up, double fov) { V3 b = -fwd.Unit, r = up.Cross(b).Unit, u = b.Cross(r); return new Shot { Eye = eye, Fov = fov, At = new Transform3D(new Basis(G(r), G(u), G(b)), G(eye)) }; }
    void Aim(ViewState s, double dt) {
      bool cut = s.Camera != last || s.Cut; last = s.Camera;
      if (s.Free || s.Camera == Cam.Set) shot = From(s.Eye.P, s.Eye.X, s.Eye.Z, Math.Clamp(s.Fov, 20, 165)); // the free camera is no drone: it looks from exactly where it is
      else if (s.Camera == Cam.Fpv) { double a = s.CamUp*Math.PI/180; V3 f = new V3(Math.Cos(a), 0, Math.Sin(a)), u = new V3(-Math.Sin(a), 0, Math.Cos(a)); shot = From(s.Eye*Lens, s.Eye.R*f, s.Eye.R*u, Math.Clamp(s.Fov, 20, 165)); }
      else if (s.Camera == Cam.Chase) Follow(s, dt, cut); else Watching(s, dt, cut);
    }
    // behind the drone, turned by where it flies and points, never by its roll
    V3 behind = V3.UX; double back = 0.6; static double Mix(double dt, double tau) { return 1 - Math.Exp(-dt/tau); }
    void Follow(ViewState s, double dt, bool cut) {
      V3 p = s.Drone.P, nose = s.Drone.X, v = s.V; nose = new V3(nose.X, nose.Y, 0); if (nose.Len < 0.35) nose = nose + new V3(behind.X, behind.Y, 0)*0.6; nose = nose.Unit; double fast = v.Len, k = Drone.Smooth(3, 12, new V3(v.X, v.Y, 0).Len); // when it hovers the nose counts, in fast flight the path
      V3 want = nose*(1 - k) + (fast > 0.1 ? new V3(v.X, v.Y, Math.Clamp(v.Z, -0.8*fast, 0.5*fast)*0.6)/fast : V3.Zero)*k; if (want.Len < 0.2) want = behind; want = want.Unit; if (want.Dot(behind) < -0.9) want = (want + behind.Cross(V3.UZ)*0.5).Unit;
      behind = cut ? nose : V3.Lerp(behind, want, Mix(dt, 0.28)).Unit; double far = 0.62 + 0.30*Drone.Smooth(4, 30, fast); V3 up = V3.UZ*(0.30*far), dir = (-behind*far + up).Unit; far = Math.Min(far, Free(p, dir, far)); back = cut || far < back ? far : back + (far - back)*Mix(dt, 0.5);
      V3 eye = p + dir*back; eye.Z = Math.Max(eye.Z, M.Ground(eye.X, eye.Y) + 0.10); V3 aim = p + V3.UZ*0.045 + behind*0.10; shot = From(eye, aim - eye, V3.UZ, Math.Clamp(s.Fov, 40, 110));
    }
    // how far one can go from p before something is in the way; twigs count only if the drone itself is not among them
    double Free(V3 p, V3 dir, double most) { bool green = Leafy(p); for (double t = 0.24; t <= most + 0.08; t += 0.04) { V3 q = p + dir*t; if (Solid(q) || !green && Leafy(q)) return Math.Max(0.22, t - 0.10); } return most; }
    bool Solid(V3 q) { V3 n; foreach (var o in M.SolidsAt(q)) if (o.Dist(q, out n) < 0.06) return true; return false; } bool Leafy(V3 q) { foreach (var l in M.GreenAt(q)) if ((l.P - q).Len2 < l.R*l.R*0.9) return true; return false; }
    // the pilot's eyes: turn after the drone with a little delay and look closer when it is far away
    V3 gaze = V3.UX, level = V3.UX; double wide = 60;
    void Watching(ViewState s, double dt, bool cut) {
      V3 to = s.Drone.P - M.Watch; double d = Math.Max(0.3, to.Len), fov = Math.Clamp(420/d, 14, 62); /* the drone stays about as large in the picture up to 30 m */ V3 want = (to + V3.UZ*(0.0009*fov*d)).Unit; if (cut) { gaze = want; wide = fov; } gaze = V3.Lerp(gaze, want, Mix(dt, 0.07)).Unit; if (gaze.Len < 0.5) gaze = want; wide += (fov - wide)*Mix(dt, 0.6);
V3 flat = new V3(want.X, want.Y, 0); if (cut) level = flat.Unit; level = (level + (flat - level*flat.Len)*Mix(dt, 0.30)).Unit; if (level.Len < 0.5) level = V3.UX; double z = Math.Abs(gaze.Z); // when it passes overhead, the head turns round gradually
      shot = From(M.Watch, gaze, V3.UZ*(1.001 - z) - level*(Math.Sign(gaze.Z)*Math.Pow(z, 8)*0.5), wide);
    }
  }
}
