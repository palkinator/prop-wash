// The page that explains the cap, the keys and the buttons.
namespace Wash {
  using System; using System.Collections.Generic; using System.Linq; using Godot;

  public partial class Menu {
    static readonly string[][] motions = { // motion of the cap, keys, what it does in Acro, Angle, Free (null = nothing). Must agree with Fc.Step and FreeCam.Step
      new[] { "Slide left, right", "Arrow left / right", null, null, "Moves to the side." }, new[] { "Slide forward, back", "Arrow up / down", null, "Sets the speed: forward, or slowly backwards.", "Moves where the camera looks, or back." }, new[] { "Lift, push down", "Page Up / Page Down", "More or less throttle. The centre is hover.", "Climbs or sinks. The centre keeps the height.", "Moves up or down." },
      new[] { "Tilt forward, back", "W / S", "Turns the nose down or up, as fast as you tilt.", "Leans forward or back. Counts instead of the slide.", "Looks down or up." }, new[] { "Lean left, right", "A / D", "Rolls to the side, as fast as you lean.", "Leans to the side and flies there.", "Tips the picture to the side." }, new[] { "Twist left, right", "Q / E", "Turns left or right, as fast as you twist.", "Turns left or right.", "Turns left or right." } };
    static readonly string[][] functions = { // function, button of the 3D mouse, key
      new[] { "Way of steering, in free flight", "1", "1, 2, 3" }, new[] { "Goggles, behind, ground. Free: speed 4, 12, 35 m/s", "2", "C" }, new[] { "Back in the air. Free: makes the horizon straight", "3", "Space" }, new[] { "To the pad. Lesson, race: from the start", "4", "R" }, new[] { "Menu", "Menu", "Esc" }, new[] { "Throttle stays, on or off", "", "T" }, new[] { "Sound on or off", "", "M" }, new[] { "Full screen", "", "F11" } };
    void ControlsPage(Pen p) {
      Title(p, "CONTROLS"); const float x = 40, xm = 124, xk = 276, cw = 266; float y = 80, xa = 1240 - 3*cw + 14; p.Text("THE CAP", x, y, 14, Ui.Dim, -1, true); p.Text("KEYS", xk, y, 14, Ui.Dim, -1, true); for (int m = 0; m < 3; m++) p.Text(m == 2 ? "FREE CAMERA" : Ui.ModeCaps[m], xa + m*cw, y, 14, m == (int)Settings.Mode ? Ui.Accent : Ui.Dim, -1, true); y += 13; p.HLine(x, y, 1200, Ui.Line);
      for (int i = 0; i < 6; i++, y += 56) {
        Cap(p, x + 32, y + 30, i); float c = y + 28; p.Text(motions[i][0], xm, c, 15, Ui.Text); p.Text(motions[i][1], xk, c, 15, Ui.Text); p.HLine(x, y + 56, 1200, faint);
        for (int m = 0; m < 3; m++) { string t = motions[i][2 + m]; if (t == null) { p.Text("not used", xa + m*cw, c, 15, Ui.Off); continue; } var l = p.Wrap(t, 15, cw - 24, 2); p.Para(t, xa + m*cw, c - (l.Length - 1)*10, cw - 24, 15, 20, Ui.Text, 2); }
      }
      string[] letGo = { "Stops turning, stays tilted.", Settings.Brake ? "Levels, brakes and stops." : "Levels and slides on.", "Stops." }; p.Text("Let go", xm, y + 20, 15, Ui.Text, -1, true); for (int m = 0; m < 3; m++) p.Text(letGo[m], xa + m*cw, y + 20, 15, Ui.Text, -1, true); y += 62;
      for (int i = 0; i < 2; i++) { float cx = x + i*620; Head(p, "FUNCTION", cx, y, 580); p.Text("BUTTON", cx + 392, y, 14, Ui.Dim, -1, true); p.Text("KEY", cx + 486, y, 14, Ui.Dim, -1, true); for (int k = 0; k < 4; k++) { var f = functions[i*4 + k]; float fy = y + 30 + k*24; p.Text(f[0], cx, fy, 15, Ui.Text); p.Text(f[1] == "" ? "\u2013" : f[1], cx + 392, fy, 15, f[1] == "" ? Ui.Dim : Ui.Text); p.Text(f[2], cx + 486, fy, 15, Ui.Text); } }
      Button(p, x, 648, 140, "Back", 0, Return, true); p.Text("Button: on the 3D mouse. With \"throttle stays\" the lift moves the throttle in Acro and Angle, and it stays there.", 1240, 667, 14, Ui.Dim, 1);
    }
    // the cap seen from behind on the left and above, moved a little in its direction, with an arrow. Right, forward, up in units of its radius
    static void Solid(Pen p, Vector2[] v, Color c) { p.C.DrawColoredPolygon(v, c); p.C.DrawPolyline(v.Append(v[0]).ToArray(), c, 1.2f, true); } // the line smooths the edge
    static Vector2 See(double r, double f, double u) { return new Vector2((float)(r*0.88 + f*0.47), (float)(r*0.24 - f*0.45 - u*0.85)); }
    void Cap(Pen p, float x, float y, int axis) {
      if (p.C == null) return; float k = 19*p.S; Vector2 o = p.At(x, y); double tilt = axis == 3 ? 0.26 : 0, lean = axis == 4 ? 0.26 : 0, mr = axis == 0 ? 0.18 : 0, mf = axis == 1 ? 0.18 : 0, mu = axis == 2 ? 0.22 : 0; const int n = 36; var foot = new Vector2[n]; var low = new Vector2[n]; var top = new Vector2[n + 1];
      Func<double, double, double, Vector2> at = (r, f, u) => { double u1 = u - r*lean - f*tilt, r1 = r + u*lean, f1 = f + u*tilt; return o + See(r1 + mr, f1 + mf, u1 + mu)*k; };
      for (int i = 0; i < n; i++) { double a = i*Math.PI*2/n, c = Math.Cos(a), q = Math.Sin(a); foot[i] = o + See(c*1.12, q*1.12, -0.42)*k; low[i] = at(c, q, -0.2); top[i] = at(c*0.94, q*0.94, 0.5); } top[n] = top[0];
      var side = Geometry2D.ConvexHull(low.Concat(top).ToArray()); Solid(p, foot, new Color(0.30f, 0.32f, 0.32f)); Solid(p, side[..^1], new Color(0.42f, 0.45f, 0.45f)); Solid(p, top[..n], new Color(0.60f, 0.63f, 0.63f));
      var way = new List<Vector2>(); if (axis == 0) { way.Add(o + See(1.35, 0, 0.1)*k); way.Add(o + See(2.2, 0, 0.1)*k); } else if (axis == 1) { way.Add(o + See(0, 0.5, 0.55)*k); way.Add(o + See(0, 2.0, 0.55)*k); } else if (axis == 2) { way.Add(o + See(0, 0, 0.75)*k); way.Add(o + See(0, 0, 1.75)*k); }
      else for (int i = 0; i <= 14; i++) { double a = axis == 5 ? Math.PI*(1.0 + i/14.0*0.95) : Math.PI*(0.68 - i/14.0*0.52); way.Add(o + (axis == 3 ? See(0, Math.Cos(a)*1.45, Math.Sin(a)*1.45) : axis == 4 ? See(Math.Cos(a)*1.45, 0, Math.Sin(a)*1.45) : See(-Math.Cos(a)*1.4, Math.Sin(a)*1.4, 0.15))*k); }
      Vector2 e = way[way.Count - 1], d = (e - way[way.Count - 2]).Normalized(), s = new Vector2(-d.Y, d.X); float h = 7*p.S; p.C.DrawPolyline(way.ToArray(), Ui.Accent, Mathf.Max(1.6f, 2.2f*p.S), true); p.C.DrawColoredPolygon(new[] { e + d*h, e + s*h*0.65f, e - s*h*0.65f }, Ui.Accent);
    }
  }
}
