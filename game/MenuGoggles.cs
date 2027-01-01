// The part of the settings about the headset and the display of the goggles.
namespace Wash {
  using System; using Godot;

  public partial class Menu {
    public bool Worn; public string Headset = ""; public event Action<bool> Wear; // the game runs in the headset; what became of the last try; start anew with or without it

    void GogglesTab(Pen p, float a, float b, float step, ref int row) {
      var s = Settings; float y = 130; Head(p, "VR HEADSET", a, y, W); y += 34; p.Text(Worn ? "The game runs in the headset." : "The game runs on the monitor.", a + 14, y, 16, Ui.Text); y += 30;
      int id = items.Count; Button(p, a + 14, y - 8, 250, Worn ? "Back to the monitor" : "Start in the headset", row++, () => Wear?.Invoke(!Worn), true); if (id == focus) help = Worn ? "The game closes and starts again in its window." : "The game closes and starts again in the headset. Quest Link has to run before."; y += 54; if (Headset != "") y = p.Para(Headset, a + 14, y, W - 28, 16, 22, Ui.Amber, 3) + 8;
      Head(p, "SCREEN IN THE HEADSET", a, y += 8, W); y += 34;
      Slider(p, a, y, row++, "Width", s.Screen, 36, 90, 2, 0, "\u00b0", v => s.Screen = v, "How much of your view the picture fills. Real goggles: 44 to 54 degrees. Larger is closer to a cinema."); y += step;
      Choice(p, a, y, row++, "Place", new[] { "Goes with head", "In the room" }, s.Worn ? 0 : 1, v => s.Worn = v == 0, "Goes with head: as in real goggles. In the room: it stays where it is when you look around. Menus always stand in the room."); y += step + 16;
      Head(p, "DISPLAY WHILE FLYING", a, y, W); y += 34;
      Choice(p, a, y, row++, "As in FPV goggles", new[] { "In headset", "Always", "Never" }, s.Osd, v => s.Osd = v, "The display that a flight controller writes into the picture, as in Betaflight, instead of the one of this game. In the FPV view only."); y += step;

      y = 130; Head(p, "HOW TO CONNECT A META QUEST", b, y, W); y += 30;
      foreach (var t in new[] { "1.  Install Meta Horizon Link on this computer and sign in with the account of the headset.", "2.  In its settings, under General, next to OpenXR Runtime, set it as active, and allow Unknown Sources. Without that the headset stays empty.", "3.  Connect the headset with a USB-C cable of at least 5 Gb/s, or over 5 GHz Wi-Fi (Air Link), and start Link in the headset.", "4.  Press Start in the headset on this page, then put it on." }) y = p.Para(t, b + 14, y, W - 14, 16, 22, Ui.Text, 3) + 10;
      p.Para("Steam Link with SteamVR or Virtual Desktop can be used instead, if they are the active OpenXR runtime. You fly with the 3D mouse, the controller or the transmitter as always; the controllers of the headset are not used. The window on the monitor shows the same picture.", b + 14, y + 6, W - 14, 15, 21, Ui.Dim, 7);
    }
  }
}
