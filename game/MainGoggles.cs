// The game in a headset: starting anew with or without one, and what is different while it is worn. The picture itself: Goggles.cs, its display: HudGoggles.cs.
namespace Wash {
  using System; using Godot;

  public partial class Main {
    Goggles goggles; string[] again; bool InGoggles { get { return goggles != null; } } bool Worn { get { return goggles != null && goggles.Worn; } } // again: how the game was told to start the next time, for the tests

    // where the picture and the menus belong: into the window, or into the picture for the headset. Main adds its two layers to it.
    Node Wall(string[] args, out string why) {
      var x = Goggles.Find(); why = ""; if (x != null) { goggles = new Goggles(x); AddChild(goggles); return goggles.Stage; }
      if (Array.IndexOf(args, "--goggles") >= 0) why = Goggles.Runtime ? "No headset was found. Connect it and start Link in it first, then try again." : "This computer has no active OpenXR runtime yet. See the steps on the right."; return this; }
    void StartGoggles(string why) {
      menu.Worn = InGoggles; menu.Headset = why; menu.Wear += Wear; if (!InGoggles) { if (why != "") menu.OpenGoggles(); return; }
      Engine.MaxFps = 0; goggles.Off += Rest_; goggles.Gone += () => { menu.Headset = "The headset has ended the connection. The game goes on in this window."; Rest_(); };
    }
    void Rest_() { if (exporting) return; if (shown != null) playing = false; else if (!demo && !menu.Open) Pause(); } // the headset was taken off
    void Wear(bool on) { // Vulkan has to know about the headset from the start, so the game begins anew
      again = on ? new[] { "--xr-mode", "on", "--", "--goggles" } : new[] { "--xr-mode", "off" }; if (testing) return; OS.SetRestartOnExit(true, again); Leave(); }
    void SyncGoggles() { if (goggles == null) return; goggles.Angle = S.Screen; goggles.Fixed = S.Worn; goggles.Reading = menu.Open || demo || shown != null; }
    // what the display of real goggles shows besides
    void Written(HudState h, double yaw, int model, int video, int delay) { h.Osd = S.Osd == 1 || S.Osd == 0 && InGoggles; h.Name = Models.All[Math.Clamp(model, 0, Models.All.Count - 1)].Name; h.Kind = video; h.Lag = delay; double north = 90 - yaw*180/Math.PI; h.Heading = (north%360 + 360)%360; }
  }
}
