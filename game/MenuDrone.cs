// The page of the drones: models on the left, their paints below, a large picture on the right. What is in focus is chosen at once, so the picture follows the cap.
namespace Wash {
  using System; using System.Collections.Generic; using System.Globalization; using Godot;

  public partial class Menu {
    ModelView stand; Rect2 standAt; readonly Dictionary<int, int> worn = new Dictionary<int, int>(); // worn: the paint each model had last, since the program was started
    Model Chosen { get { int n = Models.All.Count; if (n == 0) return null; Settings.Fit(); return Models.All[Settings.Model]; } }
    static string[] Paints(int m) { return Models.All[m].Paints ?? Array.Empty<string>(); }
    void Choose(int model, int paint) { if (model < 0 || model >= Models.All.Count) return; paint = Math.Clamp(paint, 0, Math.Max(0, Paints(model).Length - 1)); worn[Settings.Model] = Settings.Paint; worn[model] = paint; if (Settings.Model == model && Settings.Paint == paint) return; Settings.Model = model; Settings.Paint = paint; Changed(); }

    void DronePage(Pen p) {
      const float x = 40, w = 372, px = 452, pw = 788, ph = 478; var all = Models.All; int n = all.Count; Title(p, "DRONE", "All of them fly the same. Times, points and medals count for every drone."); var o = Chosen; if (o == null) { Button(p, x, 648, 140, "Back", 0, Return); return; }
      Head(p, "MODEL", x, 84, w); int from, to; float step, h = Math.Min(n*36, 324); Roll(p, x, 104, w, h, n, Settings.Model, out from, out to, out step); if (n*36 <= h) { step = 36; from = 0; to = n; }
      for (int i = 0; i < n; i++) {
        int k = i; float y = 104 + (i - from)*step; bool on = i == Settings.Model, shown = Entry(p, x, y, w, step - 1, i, i >= from && i < to, on, () => Choose(k, worn.TryGetValue(k, out int q) ? q : 0), Return);
        items[items.Count - 1].Adj = d => { int m = Paints(k).Length; if (m > 1) Choose(k, (Settings.Paint + d + m)%m); }; if (shown) p.Text(p.Fit(all[i].Name, 17, w - 30, on), x + 16, y + step/2, 17, Ui.Text, -1, on); // left and right change the paint without leaving the model
      }
      float py = 104 + h + 30; var paints = Paints(Settings.Model); int row = n; Head(p, "PAINT", x, py, w); py += 24; float at = x;
      for (int i = 0; i < paints.Length; i++) { // as many beside each other as fit
        int k = i; string t = p.Fit(paints[i], 15, w - 28, true); float bw = Math.Min(w, Ui.Width(t, p.Px(15), true)/p.S + 28); if (at > x && at + bw > x + w + 0.5f) { at = x; py += 40; row++; }
        int id = Add(p, new Item { Row = row, Focus = () => Choose(Settings.Model, k), Ok = Return, Pick = true }, at, py, bw, 34); bool on = i == Settings.Paint, f = id == focus; if (on) p.Fill(at, py, bw, 34, f ? Ui.Accent : chosen); else p.Box(at, py, bw, 34, id == hover ? Ui.Dim : Ui.Line); p.Text(t, at + bw/2, py + 17, 15, on ? Ui.Dark : Ui.Dim, 0, on); at += bw + 8;
      }
      Button(p, x, 648, 140, "Back", row + 1, Return); standAt = p.Rect(px, 80, pw, ph); p.Fill(px, 80, pw, ph, new Color(0, 0, 0, 0.25f)); p.Box(px - 1, 79, pw + 2, ph + 2, Ui.Line);
      p.Text(p.Fit(o.Name, 24, pw - 200, true), px, 586, 24, Ui.Text, -1, true); p.Text(paints.Length > 0 ? p.Fit(paints[Settings.Paint], 16, 190) : "", px + pw, 587, 16, Ui.Accent, 1); p.Para(o.Text ?? "", px, 616, pw, 16, 23, Ui.Text, 3);
      Foot(p, "Up, down: model     Left, right: paint     Enter, push the cap down, Esc or button 1: done");
    }
    // the turning model is a picture of its own and costs time, so it only exists while its page is open
    void Stand() {
      if (page != Page.Drone || Models.All.Count == 0) { stand?.QueueFree(); stand = null; return; }
      bool fresh = stand == null; if (fresh) stand = new ModelView { MouseFilter = MouseFilterEnum.Ignore, Stretch = true }; stand.Model = Settings.Model; stand.Paint = Settings.Paint; if (fresh) AddChild(stand); stand.Position = standAt.Position; stand.Size = standAt.Size;
    }
  }
}
