// Menus. This file: opening pages, mouse, keyboard and cap, the common drawing tools and the start page; the other pages are in Menu*.cs.
// Drawn by hand like the HUD, on a 1280 x 720 canvas. Every page is one function that draws and registers its controls in the same
// pass. It is run once without drawing (Build) whenever something changes, so mouse and keyboard always know where the controls are.
namespace Wash {
  using System; using System.Collections.Generic; using System.Linq; using Godot;

  public partial class Menu : Control {
    public Settings Settings = new Settings(); public Progress Progress; public string Device = ""; bool pad; public bool Pad { get { return pad; } set { if (pad == value) return; pad = value; Build(); } } /* the Xbox controller was used last */ public bool Open { get { return page != Page.None; } }
    public event Action<Mode> Fly; public event Action<string, bool> Learn; public event Action<string, Mode> Race; public event Action<string, Mode> Play; public event Action Again;
    public event Action Resume, ToPad, Home, Quit, SettingsChanged; public event Action<string> Sound; // Sound: "click". After Fly, Learn, Race, Again, Resume and ToPad the caller hides the menu, after Home it shows the start page

    enum Page { None, Main, School, Races, Games, Fly, Replays, Drone, Controls, Settings, Pause, Result, Wait }
    // Row: up and down go from row to row, left and right along a row. Zone: 0 the list or the only column, 1 the buttons beside the list; up and down stay in a zone, left and right change it at the end of a row. Pick: one click only chooses, a double click is OK
    class Item { public Rect2 R; public int Row, Zone; public bool Pick; public Action Ok, Focus; public Action<int> Adj; public Action<float> Set, Tap; } // Set: follows the mouse while it is held; Tap: once for every press. Both get the place along the item, 0 to 1
    readonly List<Item> items = new List<Item>(); readonly int[] kept = new int[Enum.GetValues<Page>().Length], door = { -1, -1 }; int focus, hover = -1, drag = -1, tick; Page page, under; ulong quiet; bool follow; // door: where the focus lands when it enters a zone; follow: the list scrolls to the focus
    HudState state = new HudState(); ModeStats[] stats = new ModeStats[0];
    const string keysHelp = "Arrows or slide the cap: choose, change     Enter or push the cap down: OK     Esc or button 1: back";

    public override void _Ready() { Ui.Init(); SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect); MouseFilter = MouseFilterEnum.Stop; Visible = Open; MouseExited += () => { hover = -1; QueueRedraw(); }; Resized += Build; }

    // ---------- opening pages ----------
    public void ShowMain() { under = Page.None; Go(Page.Main, page == Page.Main ? focus : kept[(int)Page.Main]); }
    public void ShowPause(HudState h, ModeStats[] byMode) { state = h ?? state; stats = byMode ?? stats; Go(Page.Pause, 0); Hush(200); }
    public void ShowWait(string text) { wait = text ?? ""; if (page == Page.Wait) QueueRedraw(); else Go(Page.Wait, 0); } string wait = ""; // while Main is busy building something: one line, nothing to choose
    public void HideAll() { if (page == Page.Main) kept[(int)page] = focus; page = Page.None; Visible = false; items.Clear(); drag = hover = -1; Stand(); }
    void Go(Page p, int at) { device = -1; if (page != Page.None) kept[(int)page] = focus; page = p; focus = at; hover = drag = -1; top = 0; follow = Visible = true; Build(); }
    public void OpenSettings() { Sub(Page.Settings); } public void OpenControls() { Sub(Page.Controls); } public void OpenFly() { Sub(Page.Fly); } public void OpenGoggles() { tab = 3; Sub(Page.Settings); }
    void Sub(Page p) { under = page; Go(p, 0); }              // these pages return to where they were opened
    void Return() { if (under == Page.Result) { Home?.Invoke(); return; } var u = under == Page.None ? Page.Main : under; Go(u, kept[(int)u]); } // a finished flight can't be gone back to
    void Hush(int ms) { quiet = Time.GetTicksMsec() + (ulong)ms; } // the hand is still flying when such a page opens
    void Changed() { SettingsChanged?.Invoke(); }
    void Pick(Mode m) { if (Settings.Mode == m) return; Settings.Mode = m; Changed(); }

    // ---------- input ----------
    public void Nav(int dx, int dy, bool ok, bool back) {
      if (!Open) return; ulong now = Time.GetTicksMsec(); if (now < quiet) { if (dx != 0 || dy != 0) quiet = now + 350; return; } // a cap or key that is still held from flying keeps the page still until it is let go
      if (items.Count == 0) Build(); if (items.Count == 0) return; focus = Math.Clamp(focus, 0, items.Count - 1); var it = items[focus];
      if (back) { Click(); Back(); return; }
      if (dy != 0) { // nearest control in the next row, first and last row are joined
        int row = int.MaxValue, d = Math.Sign(dy); var zone = items.Where(o => o.Zone == it.Zone).ToList(); foreach (var o in zone) { int r = (o.Row - it.Row)*d; if (r > 0 && r < row) row = r; } int want = row == int.MaxValue ? (d > 0 ? zone.Min(o => o.Row) : zone.Max(o => o.Row)) : it.Row + d*row;
        float least = float.MaxValue, x = it.R.Position.X; int at = focus; for (int i = 0; i < items.Count; i++) if (items[i].Row == want && items[i].Zone == it.Zone) { var r = items[i].R; float gap = Math.Max(0, Math.Max(r.Position.X - x, x - r.End.X)); if (gap < least) { least = gap; at = i; } } SetFocus(at);
      }
      if (dx != 0) {
        if (it.Adj != null) it.Adj(Math.Sign(dx));
        else { int i = focus + Math.Sign(dx), z = it.Zone + Math.Sign(dx); if (i >= 0 && i < items.Count && items[i].Row == it.Row && items[i].Zone == it.Zone) SetFocus(i); else if (z >= 0 && z < 2) { int to = door[z] >= 0 && door[z] < items.Count ? door[z] : items.FindIndex(o => o.Zone == z); if (to >= 0) SetFocus(to); } }
      }
      if (ok && it.Ok != null) { Click(); it.Ok(); }
      if (Open) Build();
    }
    void SetFocus(int i) { focus = i; follow = true; items[i].Focus?.Invoke(); }
    void Click() { Sound?.Invoke("click"); }
    void Back() { if (page == Page.Pause) Resume?.Invoke(); else if (page == Page.Result) { if (result is Wash.Race) OpenRaces(result.Id); else if (result is Game) OpenGames(result.Id); else OpenSchool(result.Id); } else if (page != Page.Main) Return(); else { focus = items.Count - 1; Build(); } } // on the start page: go to Quit, but don't leave the game by accident
    int Hit(Vector2 p) { for (int i = 0; i < items.Count; i++) if (items[i].R.HasPoint(p)) return i; return -1; }
    public override void _GuiInput(InputEvent e) {
      var m = e as InputEventMouseMotion; var b = e as InputEventMouseButton;
      if (m != null) { if (drag >= 0 && drag < items.Count) { Slide(items[drag], m.Position); return; } int h = Hit(m.Position); if (h != hover) { hover = h; QueueRedraw(); } return; }
      if (b == null) return; if (b.Pressed && (b.ButtonIndex == MouseButton.WheelUp || b.ButtonIndex == MouseButton.WheelDown)) { AcceptEvent(); top += b.ButtonIndex == MouseButton.WheelUp ? -2 : 2; Build(); return; }
      if (b.ButtonIndex != MouseButton.Left) return; AcceptEvent(); if (!b.Pressed) { drag = -1; return; }
      int i = Hit(b.Position); if (i < 0) return; var it = items[i]; SetFocus(i); if (it.Tap != null) { Click(); it.Tap((b.Position.X - it.R.Position.X)/it.R.Size.X); } else if (it.Set != null) { drag = i; Click(); Slide(it, b.Position); } else if (it.Ok != null && (!it.Pick || b.DoubleClick)) { Click(); it.Ok(); }
      if (Open) Build();
    }
    void Slide(Item it, Vector2 p) { it.Set(Mathf.Clamp((p.X - it.R.Position.X)/it.R.Size.X, 0, 1)); Build(); }
    public override void _Process(double dt) { if (Open && (page == Page.Controls ? device == 2 : ++tick%12 == 0)) { if (page == Page.Controls && Desk.Changed()) Build(); QueueRedraw(); } } // keys like F11, M, 1 to 3 change settings from outside

    // ---------- drawing ----------
    static readonly Color cover = new Color(0.045f, 0.052f, 0.05f, 0.88f), focusFill = new Color(0.45f, 0.80f, 0.90f, 0.20f), hoverFill = new Color(1, 1, 1, 0.09f), selFill = new Color(1, 1, 1, 0.06f), chosen = new Color(0.78f, 0.81f, 0.80f), faint = new Color(1, 1, 1, 0.08f);
    const float W = 572, X2 = 668;                             // width of each half of a wide page; left edge of the right half
    float Narrow { get { return page == Page.Main ? 440 : page == Page.Fly ? 624 : 0; } } // these pages keep to the left, the meadow gets the rest
    Pen Canvas(CanvasItem c) { Vector2 z = GetViewportRect().Size; float s = Mathf.Max(0.2f, Mathf.Min(z.X/1280, z.Y/720)); return new Pen(c, s, Narrow > 0 ? 0 : Mathf.Round((z.X - 1280*s)/2), Mathf.Round((z.Y - 720*s)/2)); }
    void Build() { if (!Open || !IsInsideTree()) return; Run(Canvas(null)); focus = Math.Clamp(focus, 0, Math.Max(0, items.Count - 1)); follow = false; Stand(); QueueRedraw(); }
    public override void _Draw() { if (!Open) return; var p = Canvas(this); Vector2 z = GetViewportRect().Size; DrawRect(new Rect2(0, 0, Narrow > 0 ? Mathf.Round(Narrow*p.S) : z.X, z.Y), page == Page.Wait ? new Color(cover, 1) : cover); Run(p); }
    void Run(Pen p) {
      items.Clear(); door[0] = door[1] = -1; bool said = Words.On; Words.On = pad && page != Page.Controls && page != Page.Settings;
      switch (page) { case Page.Main: MainPage(p); break; case Page.School: SchoolPage(p); break; case Page.Races: RacesPage(p); break; case Page.Games: GamesPage(p); break; case Page.Fly: FlyPage(p); break; case Page.Replays: ReplaysPage(p); break; case Page.Drone: DronePage(p); break; case Page.Controls: ControlsPage(p); break; case Page.Settings: SettingsPage(p); break; case Page.Pause: PausePage(p); break; case Page.Result: ResultPage(p); break; case Page.Wait: WaitPage(p); break; } Words.On = said;
    }
    int Add(Pen p, Item it, float x, float y, float w, float h) { it.R = p.Rect(x, y, w, h); items.Add(it); return items.Count - 1; }
    static void Title(Pen p, string t, string right = "") { p.Text(t, 40, 36, 24, Ui.Text, -1, true); p.Say(right, 1240, 38, 15, Ui.Dim, 1); p.HLine(40, 58, 1200, Ui.Line); }
    static void Head(Pen p, string t, float x, float y, float w) { p.Text(t, x, y, 14, Ui.Dim, -1, true); p.HLine(x, y + 13, w, Ui.Line); }
    int Button(Pen p, float x, float y, float w, string label, int row, Action ok, bool main = false, int zone = 0) {
      int i = Add(p, new Item { Row = row, Zone = zone, Ok = ok }, x, y, w, 36); bool f = i == focus; if (f) p.Fill(x, y, w, 36, Ui.Accent); else { p.Fill(x, y, w, 36, i == hover ? hoverFill : selFill); p.Box(x, y, w, 36, main ? Ui.Accent : Ui.Line); }
      p.Text(p.Fit(label, 17, w - 24, f), x + 14, y + 18, 17, f ? Ui.Dark : Ui.Text, -1, f); return i;
    }
    static void Foot(Pen p, string t) { p.Say(t, 40, 698, 14, Ui.Dim); }
    // a row of square choices; the item of the whole row must have been added before (id)
    void Seg(Pen p, int id, float x, float y, float w, float h, string[] names, int on, Action<int> pick) {
      bool f = id == focus; int n = names.Length; items[id].R = p.Rect(x, y, w*n, h);
      for (int i = 0; i < n; i++) { if (i == on) p.Fill(x + i*w, y, w, h, f ? Ui.Accent : chosen); else p.Box(x + i*w, y, w, h, Ui.Line); p.Text(names[i], x + i*w + w/2, y + h/2, 15, i == on ? Ui.Dark : Ui.Dim, 0, i == on); }
      if (f) p.Box(x - 3, y - 3, w*n + 6, h + 6, Ui.Accent); items[id].Set = v => pick(Math.Min(n - 1, (int)(v*n))); // mouse: position along the row
    }
    // one of many names, changed with left and right or with the two arrows
    void Step(Pen p, int id, float x, float y, float w, float h, string name, Action<int> by) { bool f = id == focus; items[id].R = p.Rect(x, y, w, h); p.Fill(x, y, w, h, selFill); p.Box(x, y, w, h, f ? Ui.Accent : Ui.Line); if (f) p.Box(x + 1, y + 1, w - 2, h - 2, Ui.Accent); foreach (int k in new[] { -1, 1 }) p.Text(k < 0 ? "<" : ">", k < 0 ? x + 16 : x + w - 16, y + h/2, 17, f ? Ui.Accent : Ui.Dim, 0, true); p.Text(name, x + w/2, y + h/2, 16, Ui.Text, 0, f); items[id].Tap = v => by(v < 0.5f ? -1 : 1); }
    // a list that may be longer than its place: which lines are to be seen, and how high one is. 'at': the line that must be visible after the focus has moved
    int top; void Roll(Pen p, float x, float y, float w, float h, int n, int at, out int from, out int to, out float step) {
      step = Math.Clamp(h/Math.Max(1, n), 24, 30); int room = (int)(h/step + 0.01f); if (follow) { if (at - 1 < top) top = at - 1; if (at + 1 > top + room - 1) top = at + 2 - room; } top = Math.Clamp(top, 0, Math.Max(0, n - room)); from = top; to = Math.Min(n, top + room);
      if (n > room) { p.Fill(x + w + 8, y, 4, room*step, Ui.Track); p.Fill(x + w + 8, y + room*step*top/n, 4, room*step*room/n, Ui.Dim); }
    }
    // one line of a list. The item is registered even when it is out of sight, so that the focus can go there
    bool Entry(Pen p, float x, float y, float w, float h, int row, bool shown, bool sel, Action choose, Action ok) {
      int id = Add(p, new Item { Row = row, Pick = true, Focus = choose, Ok = ok }, x, y, w, shown ? h : 0); if (!shown) { items[id].R = new Rect2(p.At(x, 0), Vector2.Zero); return false; }
      bool f = id == focus; if (f || sel) p.Fill(x, y, w, h, f ? focusFill : hoverFill); else if (id == hover) p.Fill(x, y, w, h, selFill); if (f || sel) p.Fill(x, y, 4, h, f ? Ui.Accent : Ui.Dim); return true;
    }
    static readonly string[] onOff = { "Off", "On" }, holds = { "Goes to hover", "Stays" };

    static readonly string[] placeNames = { "Meadow", "City" }; static string In(Where w) { return placeNames[Math.Clamp((int)w, 0, 1)]; }

    // ---------- start ----------
    void MainPage(Pen p) {
      const float x = 40, w = 360; p.Text("PROP WASH", x, 56, 40, Ui.Text, -1, Style.Title); p.Say("One drone, a meadow and a city.", x, 94, 16, Ui.Dim); float y = 126; int n = School.All.Count, passed = School.All.Count(l => Stars(l.Id) > 0), medals = Courses.All.Count(c => Math.Max(Mine(c.Id, Mode.Acro).Medal, Mine(c.Id, Mode.Angle).Medal) > 0), won = Wash.Games.All.Count(g => Math.Max(Scored(g.Id, Mode.Acro).Medal, Scored(g.Id, Mode.Angle).Medal) > 0);
      Line(p, x, ref y, w, 0, "Flight school", passed + " of " + n + " passed", () => OpenSchool()); Line(p, x, ref y, w, 1, "Races", medals + " of " + Courses.All.Count + " with a medal", () => OpenRaces()); Line(p, x, ref y, w, 2, "Games", won + " of " + Wash.Games.All.Count + " with a medal", () => OpenGames()); Line(p, x, ref y, w, 3, "Free flight", Settings.Place == Where.City && Settings.Start > 0 ? City.Starts[Settings.Start].Name : In(Settings.Place), () => { Sub(Page.Fly); focus = (Settings.Place == Where.City ? 2 : 1) + (int)Settings.Mode; Build(); });
      Line(p, x, ref y, w, 4, "Replays", Films == null || Films.Saved == 0 ? "" : Films.Saved + " saved", OpenReplays); y += 10;
      Line(p, x, ref y, w, 5, "Drone", Chosen == null ? "" : Chosen.Name, () => { Sub(Page.Drone); focus = Settings.Model; Build(); }); Line(p, x, ref y, w, 6, "Controls", "", () => Sub(Page.Controls)); Line(p, x, ref y, w, 7, "Settings", "", () => Sub(Page.Settings)); Line(p, x, ref y, w, 8, "Quit", "", () => Quit?.Invoke());
      p.Say("Arrows or slide the cap: choose", x, 676, 14, Ui.Dim); p.Say("Enter or push the cap down: OK", x, 698, 14, Ui.Dim); if (p.C != null) { float r = GetViewportRect().Size.X/p.S; p.Text(p.Fit(Device ?? "", 16, r - Narrow - 40, Style.Strong), r - 24, 30, 16, Ui.Text, 1, Style.Strong, true); }
    }
    void Line(Pen p, float x, ref float y, float w, int row, string name, string about, Action ok) {
      const float h = 49; int id = Add(p, new Item { Row = row, Ok = ok }, x, y, w, h); bool f = id == focus; p.Fill(x, y, w, h, f ? Ui.Accent : id == hover ? hoverFill : selFill);
      p.Text(name, x + 18, y + h/2, 22, f ? Ui.Dark : Ui.Text, -1, true); p.Text(p.Fit(about, 15, 190), x + w - 14, y + h/2 + 1, 15, f ? Ui.Dark : Ui.Dim, 1); y += h + 6;
    }
    // no control at all, so that a cap that is still pushed can't choose anything. The three marks move as long as the program is alive
    void WaitPage(Pen p) { p.Text("PROP WASH", 40, 56, 40, Ui.Text, -1, Style.Title); int cut = wait.IndexOf("\n"); if (cut >= 0) { p.Text(wait.Substring(0, cut), 40, 132, 24, Ui.Accent, -1, true); p.Para(wait.Substring(cut + 1), 40, 176, 1100, 20, 30, Ui.Text); return; } p.Text(p.Fit(wait, 24, 1200, true), 40, 132, 24, Ui.Text, -1, true); p.Say("This takes a few seconds, and only once.", 40, 164, 16, Ui.Dim); int on = (int)(Time.GetTicksMsec()/400%3); for (int i = 0; i < 3; i++) if (i == on) p.Fill(40 + i*20, 190, 12, 12, Ui.Accent); else p.Box(40 + i*20, 190, 12, 12, Ui.Off); }
    int Stars(string lesson) { return Progress == null ? 0 : Math.Clamp(Progress.Stars(lesson), 0, 3); }
    static readonly Best nothing = new Best(); Best Mine(string course, Mode m) { return Progress == null ? nothing : Progress.Race(course, m); }
    // what was reached before the flight that is just being flown, so that the result page can say what has changed
    readonly Dictionary<string, double> before = new Dictionary<string, double>();
    void Begin(string lesson, bool watch) { if (lesson == null) return; before[lesson] = Stars(lesson); Learn?.Invoke(lesson, watch); }
    Best Scored(string id, Mode m) { return Progress == null ? nothing : Progress.Played(id, m); }
    void Enter(string id, Mode m) { var g = Wash.Games.Find(id); if (g == null) return; if (g.Only != null) m = g.Only.Value; else if (Settings.RaceMode != m) { Settings.RaceMode = m; Changed(); } before["game." + id + m] = Scored(id, m).Time; Play?.Invoke(id, m); }
    void Compete(string course, Mode m) { if (course == null) return; before[course + m] = Mine(course, m).Time; if (Settings.RaceMode != m) { Settings.RaceMode = m; Changed(); } Race?.Invoke(course, m); }
  }
}
