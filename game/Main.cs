// Entry point: 3D mouse and keyboard, the clock of the simulation, picture, display, menus, sound.
namespace Wash {
  using System; using System.Collections.Generic; using System.Globalization; using System.IO; using System.Linq; using System.Threading.Tasks; using Godot;

  public partial class Main : Node3D {
    Place field; Drone drone; Fc fc; Pilot pilot; View view; Video video; Hud hud; Menu menu; Audio sound; readonly SpaceMouse mouse = new SpaceMouse(); string dir; bool demo = true, testing;
    readonly ViewState vs = new ViewState(); readonly HudState hs = new HudState(); readonly SoundState ss = new SoundState(); readonly ModeStats[] stats = { new ModeStats(), new ModeStats(), new ModeStats() };
    readonly double[] raw = new double[6], cap = new double[6], keys = new double[6]; double[] testStick; uint testButtons; Cam camera = Cam.Fpv; bool recentre, wasCrashed, wasLanded = true; double navWait, rest, air, noteLeft, lost, lowFor, warnWait, camFar; string note = "";
    static readonly CultureInfo Inv = CultureInfo.InvariantCulture; Settings S { get { return menu.Settings; } } static readonly string[] ways = { "ACRO", "ANGLE", "FREE CAMERA" };
    readonly FreeCam free = new FreeCam(); Progress progress; Challenge task; Coach coach, hand; Action retry; readonly Dictionary<Where, (Place Place, View View)> places = new Dictionary<Where, (Place, View)>(); (Place Place, View View) coming; Task<Place> making; Action then; byte[] rivals = new byte[0]; double resultIn, after; readonly List<Flight> nobody = new List<Flight>(); // task: the lesson or race being flown; coach: the teacher who flies it as an example; hand: flies instead of the player in the program's own tests

    public override void _Ready() {
      View.Prepare(); var args = OS.GetCmdlineUserArgs(); string job = args.Length > 0 ? args[0] : ""; testing = job == "--shots" || job == "--bench" || job == "--uitest" || job == "--paint" || job == "--tune" || job == "--pad" || job == "--holes"; if (Godot.FileAccess.FileExists("res://game/rivals.bin")) rivals = Godot.FileAccess.GetFileAsBytes("res://game/rivals.bin"); Games.Flights = rivals; View.Repaint = job == "--paint";
      dir = ProjectSettings.GlobalizePath("user://"); if (testing) dir = Path.Combine(dir, "test-" + job.Trim('-') + (args.Length > 2 ? "-" + args[2] : "")); Directory.CreateDirectory(dir); if (testing) GD.Print("       window: ", Desktop.ToFirst());
      field = new Meadow(); drone = new Drone(field); fc = new Fc(); Node wall = Wall(args, out string headset); var back = new CanvasLayer { Layer = 0 }; wall.AddChild(back); back.AddChild(video = new Video()); video.Port.AddChild(view = new View(field)); places[Where.Meadow] = (field, view); var front = new CanvasLayer { Layer = 1 }; wall.AddChild(front); front.AddChild(hud = new Hud()); front.AddChild(reel = new Reel()); front.AddChild(menu = new Menu()); AddChild(sound = new Audio()); hud.MouseFilter = Control.MouseFilterEnum.Ignore;
      string file = Path.Combine(dir, "settings.txt"); bool first = !File.Exists(file); menu.Settings = Settings.Load(file); if (first) { S.Quality = View.SuggestedQuality; S.Mode = Mode.Angle; /* the easiest way to begin */ }
      StartFilms(); menu.Progress = progress = new Progress(dir); menu.Learn += Learn; menu.Race += Compete; menu.Play += Play; menu.Again += () => retry?.Invoke();
      menu.Sound += s => sound.Play(s); menu.SettingsChanged += () => { Apply(); if (!testing) S.Save(file); };
      menu.Fly += m => { S.Mode = m; if (!testing) S.Save(file); Go(S.Place, () => { Drop(); Begin(); }); }; menu.Resume += () => { if (task == null) Steer(S.Mode); menu.HideAll(); recentre = true; }; menu.ToPad += () => { menu.HideAll(); ToPad(); }; menu.Home += Home; menu.Quit += Leave;
      video.Modulate = Colors.Black; mouse.Start(); StartPad(); GetTree().AutoAcceptQuit = false; Apply(); Home(); StartGoggles(headset); if (first && !testing || job == "--tune") Tune();
      if (job == "--pad") PadReport(args.Length > 1 ? double.Parse(args[1], Inv) : 5); if (job == "--shots") Shots(args.Length > 1 ? args[1] : dir); else if (job == "--bench") Bench(args); else if (job == "--paint") Paint(args[1]); else if (job == "--holes") Holes(args); else if (job == "--uitest") UiTest(args.Length > 1 ? args[1] : dir, args.Length > 2 ? args[2] : "");
    }
    void Leave() { if (exporting) { stopExport = leaveAfter = true; return; } if (!testing) S.Save(Path.Combine(dir, "settings.txt")); mouse.Stop(); StopPad(); foreach (var p in places.Values) if (!p.View.IsInsideTree() && p.View.Ready) p.View.Free(); GetTree().Quit(); } // the place that is not shown is not in the scene and has to be taken down by hand
    public override void _Notification(int what) { if (what == NotificationWMCloseRequest) Leave(); else if (what == NotificationApplicationFocusOut && Worn) { /* the picture is before the eyes, whatever window is in front */ } else if (what == NotificationApplicationFocusOut && shown != null) { if (!exporting && !testing) playing = false; } else if (what == NotificationApplicationFocusOut && menu != null && !demo && !menu.Open && !testing) Pause(); }
    void Apply() {
      sound.Volume = S.Volume; sound.Mute = S.Mute; view.Quality = S.Quality; field.Traffic = !demo && (task == null || task.Traffic); drone.Damage = S.Damage; drone.Endless = S.Endless; field.WindSpeed = S.Wind == 0 || task is Race || task is Game || coach != null ? 0 : S.Wind == 1 ? 3.5 : 7.5; bool own = !demo && coach == null; /* the automatic pilots know only the usual numbers */ fc.MaxRate = own ? S.MaxRate : 600; fc.MaxYaw = own ? S.YawRate : 360; fc.MaxTilt = own ? S.Tilt : 55; drone.Fit(!own ? Build.Standard : task == null ? Build.Of(S.Power, S.Weight/1000) : Build.Of(Math.Min(1, S.Power), Spec.Mass)); /* lessons, races and games: at most the standard drone, so times and medals stay comparable */ fc.MaxSpeed = own ? S.Cruise/3.6 : 20; fc.Brake = S.Brake || !own; fc.Hold = Stays; if (task is Game g) g.CamUp = S.CamUp; if (!demo && task == null) Steer(S.Mode);
      SyncGoggles(); bool full = DisplayServer.WindowGetMode() == DisplayServer.WindowMode.Fullscreen; if (S.Fullscreen != full && !testing) DisplayServer.WindowSetMode(S.Fullscreen ? DisplayServer.WindowMode.Fullscreen : DisplayServer.WindowMode.Windowed);
    }

    // First start: how long does this graphics card need for the picture in the goggles? Goes down from the best quality until it is quick enough for the screen. The window is dark meanwhile.
    bool tuning; async void Tune() {
      tuning = true; Rid port = video.Port.GetViewportRid(); RenderingServer.ViewportSetMeasureRenderTime(port, true); float hz = DisplayServer.ScreenGetRefreshRate(); double frame = 1000/(hz > 1 ? hz : 60); while (!view.SkyDone) await ToSignal(GetTree(), "process_frame");
      while (true) { camera = Cam.Fpv; double ms = 0, most = S.Quality == 2 ? Math.Max(5, frame*0.5) : Math.Max(8.5, frame*0.8); /* a cool laptop is up to twice as quick as a warm one, so High needs a reserve */ for (int i = 0; i < 45; i++) { await ToSignal(GetTree(), "process_frame"); if (i >= 20) ms += RenderingServer.ViewportGetMeasuredRenderTimeGpu(port)/25; } if (testing) GD.Print(RenderingServer.GetVideoAdapterName(), ", ", hz, " Hz, quality ", S.Quality, ": ", ms.ToString("F1", Inv), " ms of ", most.ToString("F1", Inv)); if (!demo || ms <= most || S.Quality == 0) break; S.Quality--; Apply(); }
      RenderingServer.ViewportSetMeasureRenderTime(port, false); if (demo) camera = Cam.Chase; tuning = false; if (testing) Leave(); else S.Save(Path.Combine(dir, "settings.txt"));
    }

    // ---------- the two places ----------
    // Takes the drone to the meadow or the city and goes on there. The city is built when it is needed for the first time, which takes some seconds; both stay ready afterwards.
    void Go(Where w, Action next) {
      if (field.Where == w) { next(); return; } then = next; if (places.TryGetValue(w, out var there)) { Move(there); return; }
      if (making != null || coming.Place != null) return; menu.ShowWait("Building the city"); making = Task.Run(() => Place.Make(w));
    }
    void Move((Place Place, View View) to) {
      if (task is Game g) foreach (var m in g.Movers) field.Movers.Remove(m); field.Traffic = false; task = null; coach = null; pilot = null; video.Port.RemoveChild(view); field = to.Place; view = to.View; drone.W = field; view.Quality = S.Quality; ulong t0 = Time.GetTicksMsec(); video.Port.AddChild(view); if (testing) GD.Print("       into the scene ", Time.GetTicksMsec() - t0, " ms"); var go = then; then = null; go?.Invoke();
    }
    void Arrive() {
      if (making != null && making.IsCompleted) { var p = making.Result; making = null; ulong t0 = Time.GetTicksMsec(); coming = (p, new View(p)); if (testing) GD.Print("       new View on the main thread ", Time.GetTicksMsec() - t0, " ms"); places[p.Where] = coming; return; } if (coming.Place == null || !coming.View.Ready) return; var c = coming; coming = default; if (then == null) return; Move(c); } // then == null: the player has gone somewhere else meanwhile

    // ---------- starting, getting up again ----------
    void Home() { KeepFilm(); then = null; if (field.Where != Where.Meadow) { Go(Where.Meadow, Home); return; } Drop(); demo = true; Apply(); drone.NewBattery(); drone.Repair(); drone.Place(new V3(-4, -3, 3), 0); fc.Mode = Mode.Angle; fc.Hold = false; fc.Airborne(); Warm(); pilot = new Pilot(field, drone, fc, 5) { Speed = 8 }; camera = Cam.Chase; Remember(true); menu.ShowMain(); }
    void Begin() { demo = false; pilot = null; menu.HideAll(); camera = Cam.Fpv; Apply(); ToPad(); }
    void ToPad() { if (task != null) { retry(); return; } (field as City)?.Base(S.Start); drone.NewBattery(); drone.Repair(); drone.Place(field.Home + V3.UZ*Drone.Stand, field.HomeYaw); fc.Mode = S.Mode; fc.Hold = S.Hold; fc.Reset(); air = 0; if (fc.Mode == Mode.Free) { free.Reset(); drone.At.P = field.Home + new V3(-1.2*Math.Cos(field.HomeYaw), -1.2*Math.Sin(field.HomeYaw), 1.6); } else sound.Play("arm"); Fresh(); noteLeft = 0; NewFilm(); }
    void Again() { // back into the air above the place where it lies, level and whole; in a lesson or race where that says
      if (fc.Mode == Mode.Free) { free.Level(); return; } if (task != null) { if (task.Stage != Stage.Fly || coach != null) return; if (task is Game g && g.Info.Press != null && !fc.Crashed && !fc.Off && !fc.Landed) { g.Press(drone, fc); return; } V3 at; double turn; task.Back(drone, out at, out turn); at.Z += field.Ground(at.X, at.Y); Lift(at, turn); return; }
      V3 p = drone.At.P; p.Z = Math.Max(p.Z, field.Ground(p.X, p.Y)) + 1.5; if (new V3(p.X, p.Y, 0).Len > field.Far) { ToPad(); return; } Lift(p, Fc.Yaw(drone.At.R)); Say("In the air again", 1.5); }
    void Lift(V3 p, double yaw) { // hovering at p, or a little higher if something is in the way
      for (int i = 0; i < 60 && (field.Clear(p) < 0.45 || field.GreenAt(p).Any(g => (g.P - p).Len < g.R + 0.3) || field.Clear(p - V3.UZ*0.4) < 0.45); i++) p.Z += 0.5; drone.Repair(); if (drone.Charge < 0.1) drone.NewBattery(); drone.Place(p, yaw); fc.Airborne(); Warm(); Fresh(); }

    // ---------- lessons, races and games ----------
    void Learn(string id, bool watch) { var l = School.Find(id); if (l == null) return; Go(l.Where, () => { Leave(task); retry = () => Learn(id, watch); var c = l.Make(field); coach = watch ? c.Teacher(drone, fc) : null; Enter(c); }); }
    void Play(string id, Mode m) { var g = Games.Find(id); if (g == null || m == Mode.Free) return; if (g.Only != null) m = g.Only.Value; Go(g.Where, () => { Leave(task); retry = () => Play(id, m); coach = null; var c = g.Make(field, m); c.CamUp = S.CamUp; Enter(c); foreach (var x in c.Movers) field.Movers.Add(x); }); }
    void Leave(Challenge c) { (field as City)?.Base(false); if (c is Game g) foreach (var x in g.Movers) field.Movers.Remove(x); }
    void Compete(string id, Mode m) { var c = Courses.Find(id); if (c == null || m == Mode.Free) return; Go(c.Where, () => { Leave(task); retry = () => Compete(id, m); coach = null; Enter(new Race(c, m, S.Rivals ? Courses.Rivals(rivals, id) : nobody, S.Ghost ? progress.BestRun(id, m) : null)); }); }
    void Enter(Challenge c) {
      (field as City)?.Base(City.PadAt(c.Start)); task = c; demo = false; pilot = null; resultIn = 1.2; after = 0; Array.Clear(fc.Cap, 0, 6); menu.HideAll(); camera = Cam.Fpv; field.Load(c.Course); Apply(); drone.NewBattery(); drone.Repair(); double g = field.Ground(c.Start.X, c.Start.Y); fc.Mode = c.Mode; fc.Hold = Stays;
      if (c.Air) { drone.Place(new V3(c.Start.X, c.Start.Y, g + c.Start.Z), c.Yaw); fc.Airborne(); drone.V = drone.At.X*c.Speed; Warm(); } else { drone.Place(new V3(c.Start.X, c.Start.Y, g + Drone.Stand), c.Yaw); fc.Reset(); sound.Play("arm"); } air = 0; signal = 1; Fresh(); noteLeft = 0; NewFilm();
    }
    bool Stays { get { return S.Hold && !demo && coach == null && !(task is Lesson && task.Mode == Mode.Angle); } } // the texts of the Angle lessons say that the drone keeps its height when the cap is let go
    void Drop() { KeepFilm(); Leave(task); task = null; coach = null; retry = null; field.Load(field.Open); }
    void Follow(double dt) { // sounds and the end of a lesson or race
      while (task.News.Count > 0) sound.Play(task.News.Dequeue()); if (task.Stage != Stage.Done) return; after += dt; resultIn -= dt; if (resultIn > 0) return; bool better = false; var r = task as Race; var g = task as Game;
      if (task.Passed && coach == null) better = r != null ? progress.Raced(r.Id, r.Mode, r.Time, r.BestLap, r.Stars, r.Rivals.Count > 0 ? r.Place : 0, r.Mine) : g != null ? progress.Played(g.Info, g.Mode, g.Score, g.Stars) : progress.Learned(task.Id, task.Stars); Fill(); if (film != null) film.Result = Menu.Sum(task); Offer(); menu.ShowResult(task, better, coach != null); resultIn = 1e9;
    }
    bool Bound() { if (task == null) return false; Say(task is Race ? "Not in a race" : task is Game ? "Not in a game" : "Not in a lesson", 1.5); return true; }
    void Warm() { double w = Spec.SpeedFor(drone.B.Mass*Spec.G/4); for (int i = 0; i < 4; i++) drone.Rpm[i] = w; }
    void Fresh() { recentre = true; wasCrashed = false; wasLanded = fc.Landed; lost = lowFor = 0; Remember(true); film?.Cut(); }
    void Steer(Mode m) {
      if (fc.Mode == m) return; bool was = fc.Mode == Mode.Free; if (m == Mode.Free) { // the camera takes over where the drone looks from
        V3 eye = drone.At*View.Lens; Quat look = drone.At.R*Quat.Axis(V3.UY, -S.CamUp*Math.PI/180); drone.Repair(); fc.Airborne(); drone.At = new Pose(eye, look); drone.V = V3.Zero; free.Reset(); camera = Cam.Fpv; fc.Switch(m); Fresh(); }
      else if (was) { V3 x = drone.At.X, z = drone.At.Z; double yaw = Math.Abs(x.Z) < 0.95 ? Math.Atan2(x.Y, x.X) : Math.Atan2(-z.Y*x.Z, -z.X*x.Z); fc.Switch(m); Lift(drone.At.P, yaw); }
      else fc.Switch(m); recentre = true; Say(ways[(int)m], 2); }
    void NextWay() { if (Bound()) return; S.Mode = (Mode)(((int)fc.Mode + 1)%3); Steer(S.Mode); sound.Play("click"); }
    void NextCam() { if (fc.Mode == Mode.Free) { free.Gear = (free.Gear + 1)%FreeCam.Speeds.Length; Say("Camera speed " + FreeCam.Speeds[free.Gear].ToString("0", Inv) + " m/s", 1.5); return; } camera = (Cam)(((int)camera + 1)%3); Say(camera == Cam.Fpv ? "Camera on the drone" : camera == Cam.Chase ? "Camera behind the drone" : "From the ground", 1.5); }
    void ToggleHold() { if (fc.Mode == Mode.Free || coach != null) return; if (!double.IsNaN(fc.Lever)) { Say("The left stick is the throttle, see Settings", 2.5); return; } if (task is Lesson && task.Mode == Mode.Angle) { Say("Not in this lesson", 1.5); return; } S.Hold = !S.Hold; fc.Hold = S.Hold; fc.Level = fc.Landed ? 0 : fc.Hover; recentre = true; Say(S.Hold ? "Throttle stays where you leave it" : "Centre of the cap is hover", 2.5); sound.Play("click"); }
    void Say(string s, double sec) { note = s; noteLeft = sec; }
    void Pause() { Fill(); Offer(); menu.ShowPause(hs, stats); }

    // ---------- every frame ----------
    public override void _Process(double dt) {
      Unseen(dt); SyncGoggles(); if (filming) return; dt = Math.Min(dt, 0.1); if (shown != null) { ReadStick(dt); Buttons(); if (shown != null && !exporting) Replay(dt); return; } Arrive(); navWait -= dt; ReadStick(dt); Buttons(); if (menu.Open && Heard) MenuStick(); else capReady = false; bool run = demo || !menu.Open; if (run) Simulate(dt); Show(dt, run);
    }
    // the last 80 poses, one per millisecond: gives the video delay, and smooth motion at any frame rate
    readonly Pose[] past = new Pose[80]; int at; void Remember(bool all) { if (all) for (int i = 0; i < past.Length; i++) past[i] = drone.At; else past[at = (at + 1)%past.Length] = drone.At; }
    Pose Seen(double ms) { ms = Math.Clamp(ms, 0, past.Length - 2.0); int k = (int)ms; return Pose.Lerp(past[(at - k + 2*past.Length)%past.Length], past[(at - k - 1 + 2*past.Length)%past.Length], ms - k); }
    int nextGate = -1;
    void Simulate(double dt) {
      rest += dt; int n = 0; while (rest >= Drone.Dt && n++ < 110) {
        rest -= Drone.Dt; if (demo) { pilot.Act(Drone.Dt); if (fc.Crashed || drone.Charge < 0.2 || drone.Prop.Min() < 1) { drone.NewBattery(); drone.Repair(); drone.Place(new V3(-4, -3, 3), 0); fc.Airborne(); Warm(); Remember(true); } } else if (coach != null) { if (task.Stage != Stage.Count) coach.Act(Drone.Dt); Array.Copy(fc.Cap, cap, 6); } else if (hand != null && task != null) { if (task.Stage != Stage.Count) hand.Act(Drone.Dt); Array.Copy(fc.Cap, cap, 6); } else Array.Copy(cap, fc.Cap, 6);
        V3 a = drone.At.P; if (fc.Mode == Mode.Free) { field.Move(Drone.Dt); free.Step(drone, cap, Drone.Dt); Remember(false); continue; } if (lost > 1) fc.Off = true; field.Move(Drone.Dt); fc.CanFlip = !demo && coach == null && hand == null && lost <= 1 && !(fc.Crashed && field.Wet(drone.At.P)) && (task == null || task.Stage == Stage.Fly); fc.Step(drone); drone.Step(fc.Out); if (field.Wet(drone.At.P)) { if (!fc.Crashed) sound.Play("splash"); fc.Off = fc.Crashed = true; drone.V = drone.V*0.99; } Remember(false); if (task != null) { task.Step(drone, fc, a, Drone.Dt); Filming(); continue; } Filming(); int g = field.Through(a, drone.At.P); if (g >= 0 && !demo) { stats[(int)fc.Mode].Gates++; sound.Play("gate"); nextGate = g; Say("Gate " + field.Gates[g].Name, 1); }
      }
      if (drone.HitSpeed > 0.5) { if (!demo) sound.Play(drone.HitSpeed > 5 ? "crash" : "hit", Math.Clamp(drone.HitSpeed/6, 0.12, 1)); drone.HitSpeed = 0; } if (drone.StrikeSpeed > 0.1) { if (!demo) sound.Play("strike", Math.Clamp(drone.StrikeSpeed/3, 0.15, 1)); drone.StrikeSpeed = 0; } if (fc.Mode == Mode.Free) { signal = 1; lost = lowFor = 0; return; } if (drone.InLeaves && !demo) sound.Play("leaves", Math.Clamp(drone.Speed/8, 0, 1)); if (demo) return;
      var st = stats[(int)fc.Mode]; if (!fc.Landed && !fc.Off) { air += dt; st.Time += dt; st.Top = Math.Max(st.Top, drone.Speed*3.6); Restless(st); }
      if (fc.Crashed && !wasCrashed) { st.Crashes++; task?.Fallen(drone, fc); } if (task != null) Follow(dt); if (fc.Landed && !wasLanded) sound.Play(wasCrashed && !fc.Crashed ? "arm" : "land"); wasCrashed = fc.Crashed; wasLanded = fc.Landed;
      double far = drone.At.P.Len, wood = field.Muffle > 0 ? field.Blocked(field.Watch, drone.At.P)*field.Muffle : 0; signal += (Math.Clamp(1 - Drone.Smooth(field.Near, field.Far, far) - wood, 0, 1) - signal)*Math.Min(1, dt*6); lost = signal < 0.04 ? lost + dt : Math.Max(0, lost - dt); if (lost > 1 && fc.Off && drone.Touching && drone.Speed < 0.5) fc.Crashed = true;
      lowFor = drone.CellVolt < 3.5 && !fc.Off ? lowFor + dt : Math.Max(0, lowFor - dt*0.5); warnWait -= dt; if (lowFor > 1.5 && warnWait < 0 && !fc.Landed) { sound.Play("warn"); warnWait = drone.Charge < 0.06 ? 1.5 : 5; }
    }
    double signal = 1, dawn;
    // how often the cap changes its mind: turning points of more than 6 % in any axis, per second in the air
    readonly double[] turn = new double[6]; readonly int[] way = new int[6]; readonly double[] count = new double[3];
    void Restless(ModeStats st) { int m = (int)fc.Mode; for (int i = 0; i < 6; i++) { double d = cap[i] - turn[i]; if (Math.Abs(d) > 0.06) { int s = Math.Sign(d); if (way[i] != 0 && s != way[i]) count[m]++; way[i] = s; turn[i] = cap[i]; } else if (way[i]*d > 0) turn[i] = cap[i]; } st.Shake = st.Time > 1 ? count[m]/st.Time : 0; }

    void Show(double dt, bool run) {
      double ms = (1 - Math.Clamp(rest/Drone.Dt, 0, 1)), delay = demo || fc.Mode == Mode.Free ? 0 : S.Delay; bool loose = fc.Mode == Mode.Free && !demo; vs.Free = loose; vs.Cut = vs.Bare = false; vs.Task = task; vs.Model = S.Model; vs.Paint = S.Paint; Company(); vs.Drone = Seen(ms); vs.Eye = Seen(ms + delay); vs.CamUp = loose ? 0 : task is Lesson && task.Mode == Mode.Angle ? Math.Min(S.CamUp, 10) : S.CamUp; /* the slow lessons are about boxes and spots near the ground */ vs.Camera = camera; vs.V = drone.V; vs.Wind = field.Wind(drone.At.P + V3.UZ*(3 - drone.Ground)); Array.Copy(drone.Rpm, vs.Rpm, 4); Array.Copy(drone.Push, vs.Push, 4); Array.Copy(drone.Prop, vs.Prop, 4); vs.Ground = drone.Ground; vs.Off = fc.Off; if (run) vs.Time += dt;
      bool lens = camera == Cam.Fpv; vs.Fov = lens ? video.Source(S.Fov) : 75; double broken = drone.Prop.Sum(p => 1 - p)*Math.Min(1, drone.Rpm.Max()/2000); video.Sync(lens, S.Fov, loose ? 0 : S.Video, demo ? 1 : signal, broken, S.Quality, run ? dt : 0); view.Sync(vs, run ? dt : 0); if (video.Modulate.V < 1) { if (dawn == 0 && view.SkyDone) GC.Collect(2, GCCollectionMode.Aggressive, true, true); /* what was only needed for building: more than a gigabyte */ if (view.SkyDone && !tuning || filming) { dawn = Math.Min(1, dawn + dt/0.5); } video.Modulate = new Color((float)dawn, (float)dawn, (float)dawn); } // dark until the sky has been painted
      noteLeft -= dt; Fill(); hud.Visible = !demo && !menu.Open; if (hud.Visible) { if (camera == Cam.Ground) { hud.Marked = (drone.At.P - field.Watch).Len > 11; hud.Mark = view.Where(vs.Drone.P); } hud.Fov = S.Fov; Point(); hud.Sync(hs, dt); } menu.Device = pad >= 0 && mouse.Connected ? mouse.Name + " and " + (radio != null ? radio.Name : "Xbox controller") : radio != null ? radio.Name + " connected" : menu.Desk.Here && menu.Desk.Radio == null && Radio.Likely(menu.Desk.Name) ? menu.Desk.Name + ": calibrate it on the page Controls" : pad >= 0 ? "Xbox controller connected" : mouse.Connected ? mouse.Name + " connected" : "Keyboard, no 3D mouse or controller";
      Array.Copy(drone.Rpm, ss.Rpm, 4); Array.Copy(drone.Prop, ss.Prop, 4); Array.Copy(drone.Push, ss.Push, 4); V3 ear = camera == Cam.Ground ? field.Watch : drone.At.P; ss.Outside = camera != Cam.Fpv; ss.Distance = camera == Cam.Ground ? (drone.At.P - ear).Len : camera == Cam.Chase ? 1.5 : 0; ss.Air = drone.Air.Len; ss.Dirty = drone.Dirty; ss.Ground = drone.Ground; ss.Leaves = drone.InLeaves; ss.Off = false; ss.Road = 0; foreach (var m in field.Movers) ss.Road = Math.Max(ss.Road, Math.Pow(4/(4 + (m.At.P - ear).Len), 1.3)*Math.Min(1, m.V.Len/9)); sound.Sync(ss, demo || !run ? 0 : dt); // motors that are off fall silent by their speed; the wind of a falling drone is still heard
    }
    // an arrow on the display towards the next gate or mark as long as it is outside the picture
    void Point() {
      hud.Aim = Vector2.Zero; if (task == null || task.Stage == Stage.Done || camera == Cam.Ground) return; V3 to; if (task.Target >= 0) to = field.Gates[task.Target].At.P; else if (task is Game g && g.Things.Find(t => t.Next && !t.Gone) is Thing thing) { to = thing.At.P; if ((to - drone.At.P).Len < 3) return; } else { int i = task.Marks.FindIndex(m => m.Next); if (i < 0) return; var m = task.Marks[i]; to = m.At.P; if (m.Kind == MarkKind.Arrow || (to - drone.At.P).Len < Math.Max(3, m.Size*1.5)) return; /* already there */ }
      var v = view.Eye.GlobalTransform.AffineInverse()*new Vector3((float)to.X, (float)to.Z, (float)-to.Y); double wide = Math.Tan((camera == Cam.Fpv ? S.Fov : vs.Fov)*Math.PI/360)*0.92, tall = wide*hud.GetViewportRect().Size.Y/hud.GetViewportRect().Size.X, ahead = -v.Z; if (ahead > 0 && Math.Abs(v.X) < wide*ahead && Math.Abs(v.Y) < tall*ahead) return;
      var flat = new Vector2(v.X, v.Y); hud.Aim = flat.Length() < 1e-3f ? Vector2.Down*-1 : flat.Normalized(); hud.AimText = (to - drone.At.P).Len.ToString("0", Inv) + " m"; }
    // the other drones of a race: where they were at this moment of their own recorded flight
    void Company() { var r = task as Race; int n = 0; if (r != null) { double t = r.Time + after; /* they fly on when the player has finished */ foreach (var f in r.Rivals) Guest(n++, f, false, t); if (r.Best != null && r.Best.Path.Count > 1) Guest(n++, r.Best, true, t); } else if (task is Game { Guide: not null } g) Guest(n++, g.Guide, false, g.GuideAt); while (vs.Others.Count > n) vs.Others.RemoveAt(vs.Others.Count - 1); }
    void Guest(int i, Flight f, bool ghost, double t) { while (vs.Others.Count <= i) vs.Others.Add(new Other()); var o = vs.Others[i]; o.At = f.At(t); o.Colour = f.Colour; o.Ghost = ghost; o.Name = f.Name; o.Model = ghost ? S.Model : Models.For(f.Colour); }
    void Fill() {
      var h = hs; h.Task = task; h.Watching = coach != null; h.Gear = free.Gear; h.Reach = FreeCam.Speeds[free.Gear]; h.Mode = fc.Mode; h.Direct = !double.IsNaN(fc.Lever); h.Take = fc.Waiting; h.Hold = fc.Hold && !h.Direct; h.Throttle = fc.Level; h.Hover = fc.Hover; Array.Copy(cap, h.Cap, 6); h.Volt = drone.Volt; h.CellVolt = drone.CellVolt; h.Charge = drone.Charge; h.Amp = drone.Amp; h.UsedMah = drone.UsedAh*1000; h.Speed = drone.Speed*3.6; h.Climb = drone.V.Z; h.Time = air; Bearing(h, drone.At.P, vs.Eye, vs.CamUp); Written(h, Fc.Yaw(vs.Eye.R), S.Model, fc.Mode == Mode.Free ? 0 : S.Video, S.Delay);
      h.Landed = fc.Landed; h.Crashed = fc.Crashed; h.Off = fc.Off; h.Flipping = fc.Flipping; h.CanFlip = fc.CanFlip && drone.Prop.Min() > 0; h.LowBattery = lowFor > 1; h.Empty = drone.Charge < 0.05 || drone.CellVolt < 3.1; h.OutOfRange = lost > 0.3; h.Recentre = recentre && !menu.Open && !fc.Crashed && coach == null; h.Broken = drone.Prop.Count(p => p < 1); h.Signal = signal; h.Dirty = drone.Dirty; h.Camera = camera; h.Note = noteLeft > 0 ? note : ""; h.Mouse = mouse.Connected || onPad; h.Pad = onPad; h.MouseName = mouse.Name; h.Muted = S.Mute; h.Sticks = S.Sticks; h.Fps = Engine.GetFramesPerSecond();
    }

    void Bearing(HudState h, V3 p, Pose eye, double camUp) { h.Height = p.Z - field.Home.Z; V3 home = field.Home - p, ex = eye.X, ey = eye.Y; h.Distance = Math.Sqrt(home.X*home.X + home.Y*home.Y); h.HomeTurn = -Math.IEEERemainder(Math.Atan2(home.Y, home.X) - Fc.Yaw(eye.R), 2*Math.PI); h.Pitch = Math.Asin(Math.Clamp(ex.Z, -1, 1))*180/Math.PI; h.Roll = Math.Atan2(ey.Z, eye.Z.Z)*180/Math.PI; h.CamUp = camUp; } // where the pad is, and how the picture lies

    // ---------- 3D mouse and keyboard ----------
    bool Heard { get { return testing || Worn || SpaceMouse.InFront(); } } // the mouse is read directly, so its motion in another program would reach the game as well
    static readonly int[] sign = { 1, -1, -1, -1, -1, 1 };         // the device counts right, towards the user, down, and turns about these
    void ReadStick(double dt) {
      mouse.Read(raw); if (testing) { Array.Clear(raw, 0, 6); if (testStick != null) for (int i = 0; i < 6; i++) raw[i] = testStick[i]*sign[i]; } if (!Heard) Array.Clear(raw, 0, 6); bool free = true;
      for (int i = 0; i < 6; i++) { double v = raw[i]*sign[i]*(S.Invert[i] ? -1 : 1), m = Math.Abs(v); if (m > Math.Max(S.DeadZone, 0.03)) free = false; m = m <= S.DeadZone ? 0 : (m - S.DeadZone)/(1 - S.DeadZone); cap[i] = Math.Sign(v)*Math.Min(1, Math.Pow(m, S.Curve)*(i < 2 ? S.MoveSens : i == 2 ? S.LiftSens : i == 5 ? S.TwistSens : S.TurnSens)); }
      bool acro = fc.Mode == Mode.Acro && shown == null, loose = fc.Mode == Mode.Free || shown != null; double slide = 0.6, lift = loose ? 0.7 : fc.Hold ? 0.5 : 0.28, tilt = acro ? 0.28 : 0.5, twist = acro ? 0.4 : 0.5; // a key is all or nothing, so it gives less than the full cap
      if (!menu.Open) { if (shown != null && side != Side.Free) keys[0] = keys[1] = 0; /* there the arrows go through time */ else { Ramp(0, Key.Right, Key.Left, slide, dt); Ramp(1, Key.Up, Key.Down, slide, dt); } Ramp(2, Key.Pageup, Key.Pagedown, lift, dt); Ramp(3, Key.W, Key.S, tilt, dt); Ramp(4, Key.D, Key.A, tilt, dt); Ramp(5, Key.E, Key.Q, twist, dt); } else Array.Clear(keys, 0, 6);
      for (int i = 0; i < 6; i++) cap[i] = Math.Clamp(cap[i] + keys[i], -1, 1); if (keys.Any(k => Math.Abs(k) > 0.02)) free = false; if (ReadPad(dt)) free = false; for (int i = 0; i < 6; i++) cap[i] = Math.Clamp(cap[i], -1, 1);
      if (menu.Open) recentre = true; else if (recentre && free) recentre = false; if (shown == null && task != null && task.Stage == Stage.Count) recentre = false; /* a push that is there at the start signal counts */ if (recentre || shown == null && (demo || task != null && task.Stage == Stage.Count)) Array.Clear(cap, 0, 6); // after a menu, a crash or a change of steering the drone listens only once the cap has been let go
    }
    void Ramp(int i, Key plus, Key minus, double size, double dt) { double want = ((Input.IsPhysicalKeyPressed(plus) ? 1 : 0) - (Input.IsPhysicalKeyPressed(minus) ? 1 : 0))*size, step = dt*(want == 0 ? 8 : 5)*size; keys[i] += Math.Clamp(want - keys[i], -step, step); if (want == 0 && Math.Abs(keys[i]) < 1e-6) keys[i] = 0; }
    void Buttons() {
      PadButtons(); if (menu.Pad != onPad) { menu.Pad = onPad; } Words.On = onPad;
      uint p = mouse.TakePressed(); if (testing) { p = testButtons; testButtons = 0; } if (p == 0 || !Heard) return; onPad = false; if (shown != null) { ReplayButtons(p); return; }
      if (menu.Open) { if ((p & (SpaceMouse.B3 | SpaceMouse.B4)) != 0) menu.Nav(0, 0, true, false); else if ((p & (SpaceMouse.B1 | SpaceMouse.B2 | SpaceMouse.Menu)) != 0) menu.Nav(0, 0, false, true); return; }
      if ((p & SpaceMouse.B1) != 0) NextWay(); if ((p & SpaceMouse.B2) != 0) NextCam(); if ((p & SpaceMouse.B3) != 0) Again(); if ((p & SpaceMouse.B4) != 0) ToPad(); if ((p & SpaceMouse.Menu) != 0) Pause();
    }
    // Sliding the cap moves through the menu, one step per push. Pushing it down almost to the stop is Enter, once per push.
    const double PressAt = 0.85, PressOff = 0.4; bool capReady;
    void MenuStick() {
      double down = raw[2]; bool most = down >= Math.Max(Math.Abs(raw[0]), Math.Abs(raw[1])); if (down < PressOff) capReady = true; else if (most) { navWait = Math.Max(navWait, 0.2); if (capReady && down >= PressAt) { capReady = false; menu.Nav(0, 0, true, false); } return; } if (navWait > 0) return;
      int dx = raw[0] > 0.45 ? 1 : raw[0] < -0.45 ? -1 : 0, dy = raw[1] > 0.45 ? 1 : raw[1] < -0.45 ? -1 : 0; if (dx == 0 && dy == 0) return; if (Math.Abs(raw[0]) > Math.Abs(raw[1])) dy = 0; else dx = 0; menu.Nav(dx, dy, false, false); navWait = 0.28;
    }
    public override void _UnhandledInput(InputEvent e) {
      var k = e as InputEventKey; if (k == null || !k.Pressed) return; if (radio == null) onPad = false; /* the keys go with a transmitter, its sticks stay in charge */ Key c = k.PhysicalKeycode; if (k.Echo && !((menu.Open || shown != null) && (c == Key.Up || c == Key.Down || c == Key.Left || c == Key.Right))) return; if (c == Key.F11) { S.Fullscreen = !S.Fullscreen; Apply(); return; } if (c == Key.M) { S.Mute = !S.Mute; Apply(); return; } if (shown != null) { ReplayKey(c); GetViewport().SetInputAsHandled(); return; }
      if (menu.Open) { if (c == Key.Up) menu.Nav(0, -1, false, false); else if (c == Key.Down) menu.Nav(0, 1, false, false); else if (c == Key.Left) menu.Nav(-1, 0, false, false); else if (c == Key.Right) menu.Nav(1, 0, false, false); else if (c == Key.Enter || c == Key.KpEnter || c == Key.Space) menu.Nav(0, 0, true, false); else if (c == Key.Escape || c == Key.Backspace) menu.Nav(0, 0, false, true); GetViewport().SetInputAsHandled(); return; }
      if (c == Key.Escape) Pause(); else if (c == Key.C) NextCam(); else if (c == Key.R) ToPad(); else if (c == Key.Space) Again(); else if (c == Key.T) ToggleHold(); else if (c == Key.Key1 || c == Key.Key2 || c == Key.Key3) { if (Bound()) return; S.Mode = (Mode)(c - Key.Key1); Steer(S.Mode); }
    }
  }
}
