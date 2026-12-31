// The way: outline and arrows of the gate to fly through next, the marks of a lesson, lights and trails of the other drones. All of it is rebuilt every frame as a list of strokes and drawn in one call (and once more, weakly, through things in front).
namespace Wash {
  using System; using System.Collections.Generic; using Godot;

  public partial class View {
    const int StrokeMax = 2560; float[] strokes = new float[320*20]; int strokeN, strokeShown = -1; MultiMesh strokeMesh; MultiMeshInstance3D strokeNode, strokeBehind; double mil; V3 seer; // mil: a thousandth of the picture's width at 1 m
    static readonly V3 Next = new V3(0.06, 1.30, 0.62), Later = new V3(0.80, 0.90, 0.92), Full = new V3(1.45, 0.72, 0.05), Wrong = new V3(1.10, 0.10, 0.06); // light, may be brighter than white
    // colours of the opponents by Other.Colour (0: the player), also for the display
    public static readonly Color[] RivalInk = { new Color(0.88f, 0.36f, 0.07f), new Color(0.86f, 0.10f, 0.10f), new Color(0.98f, 0.80f, 0.10f), new Color(0.62f, 0.24f, 0.86f), new Color(0.12f, 0.52f, 0.96f) };

    void BuildGuide() {
      var a = new Godot.Collections.Array(); a.Resize((int)Mesh.ArrayType.Max); a[(int)Mesh.ArrayType.Vertex] = new[] { new Vector3(-1, -1, 0), new Vector3(1, -1, 0), new Vector3(1, 1, 0), new Vector3(-1, 1, 0) }; a[(int)Mesh.ArrayType.Index] = new[] { 0, 1, 2, 0, 2, 3 }; var quad = new ArrayMesh(); quad.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, a);
      strokeMesh = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true, UseCustomData = true, Mesh = quad, InstanceCount = strokes.Length/20, VisibleInstanceCount = 0 }; var all = new Aabb(new Vector3(-900, -100, -900), new Vector3(1800, 600, 1800)); var front = Variant("mark", ""); var behind = Variant("mark", "THROUGH"); behind.RenderPriority = 1; front.RenderPriority = 2;
      AddChild(strokeBehind = new MultiMeshInstance3D { Multimesh = strokeMesh, MaterialOverride = behind, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, CustomAabb = all, Visible = false }); AddChild(strokeNode = new MultiMeshInstance3D { Multimesh = strokeMesh, MaterialOverride = front, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, CustomAabb = all, Visible = false });
    }
    void Put(V3 x, V3 y, V3 at, V3 ink, double alpha, double kind, double least, double through, double extra) {
      if (alpha < 0.005) return; if (strokeN*20 >= strokes.Length) { if (strokeN >= StrokeMax) return; Array.Resize(ref strokes, strokes.Length*2); } int o = strokeN++*20; var b = strokes; b[o] = (float)x.X; b[o + 1] = (float)y.X; b[o + 2] = 0; b[o + 3] = (float)at.X; b[o + 4] = (float)x.Z; b[o + 5] = (float)y.Z; b[o + 6] = 0; b[o + 7] = (float)at.Z; b[o + 8] = (float)-x.Y; b[o + 9] = (float)-y.Y; b[o + 10] = 0; b[o + 11] = (float)-at.Y;
      b[o + 12] = (float)ink.X; b[o + 13] = (float)ink.Y; b[o + 14] = (float)ink.Z; b[o + 15] = (float)Math.Min(1, alpha); b[o + 16] = (float)kind; b[o + 17] = (float)least; b[o + 18] = (float)through; b[o + 19] = (float)extra;
    }
    // half: half the width in metres; least: and at least this many thousandths of the picture's width
    void Stroke(V3 a, V3 b, double half, double least, V3 ink, double alpha, double through = 0, double extra = 0) { Put(b - a, V3.UX*half, a, ink, alpha, 0, least*mil, through, extra); }
    void Face(V3 mid, V3 x, V3 y, V3 ink, double alpha, double through = 0, double fade = 0) { Put(x, y, mid, ink, alpha, 1, 0, through, fade); }
    void Lamp(V3 at, double r, double least, V3 ink, double alpha, double through = 0) { Put(V3.Zero, V3.UX*r, at, ink, alpha, 2, least*mil, through, 0); }
    void Haze(V3 at, double r, V3 ink, double alpha) { Put(V3.Zero, V3.UX*r, at, ink, alpha, 4, 0, 0, 0); } // glow without an edge
    void Hoop(Pose p, double r, double half, double least, V3 ink, double alpha, double through, double fill = 0, bool dashed = false) { // around X; filled clockwise from the top, seen from the front
      int n = Math.Clamp((int)(16 + r*10), 20, 48); V3 y = p.Y, z = p.Z; for (int i = 0; i < n; i++) { if (dashed && i%2 == 1) continue; double a = i*2*Math.PI/n, b = (i + 1)*2*Math.PI/n; bool done = i + 0.5 < fill*n; Stroke(p.P + (z*Math.Cos(a) - y*Math.Sin(a))*r, p.P + (z*Math.Cos(b) - y*Math.Sin(b))*r, done ? half*1.5 : half, done ? least*1.4 : least, done ? Full : ink, alpha, through); }
    }
    void Edges(Pose p, double w, double h, double half, double least, V3 ink, double alpha, double through, bool dashed) { // rectangle across X
      V3 y = p.Y*w, z = p.Z*h; V3[] c = { p.P - y - z, p.P + y - z, p.P + y + z, p.P - y + z }; for (int i = 0; i < 4; i++) { V3 a = c[i], b = c[(i + 1)%4]; if (!dashed) { Stroke(a, b, half, least, ink, alpha, through, 0.98); continue; } int n = Math.Max(3, (int)Math.Round((b - a).Len/0.30) | 1); for (int k = 0; k < n; k += 2) Stroke(V3.Lerp(a, b, k/(double)n), V3.Lerp(a, b, (k + 1)/(double)n), half, least, ink, alpha, through, k == 0 || k == n - 1 ? 0.5 : 0); }
    }
    // arrowhead lying along the way and turned so that one sees it from the side
    void Chevron(V3 tip, V3 way, V3 look, double long_, double wide, double half, double least, V3 ink, double alpha, double through) { V3 s = way.Cross(look).Unit; if (s.Len < 0.5) return; V3 b = tip - way*long_; Stroke(b + s*wide, tip, half, least, ink, alpha, through, 0.3); Stroke(b - s*wide, tip, half, least, ink, alpha, through, 0.3); }

    // An opening to fly through along X. From the front: outline, further away also a light pane, and arrows before it. From behind: broken red outline, the arrows come towards the viewer.
    void Opening(Pose at, double w, double h, bool round, bool next, double fill) {
      V3 o = seer - at.P; double d = Math.Max(0.1, o.Len), along = o.Dot(at.X); bool front = along <= 0; double near = Drone.Smooth(0.5, 2.5, d);
      if (!next) { double q = 0.62*near; if (round) Hoop(at, w/2 - 0.05, 0.014, 0.75, Later, q, 0, fill); else Edges(at, w/2 - 0.05, h/2 - 0.05, 0.014, 0.75, Later, q, 0, false); return; }
      V3 ink = front ? Next : Wrong; double strong = front ? 1 : 0.9, half = 0.042, least = 1.45, back = 0.38; if (round) Hoop(at, w/2 - 0.06, half, least, ink, strong*(0.4 + 0.6*near), back, fill, !front); else Edges(at, w/2 - 0.06, h/2 - 0.06, half, least, ink, strong*(0.4 + 0.6*near), back, !front);
      double pane = (front ? 0.36 : 0.24)*(1 - Drone.Smooth(0.08, 0.25, Math.Max(w, h)/d)); // the smaller it looks, the stronger
      if (pane > 0.01) { if (round) Put(at.Y*(w/2 - 0.09), at.Z*(w/2 - 0.09), at.P, ink, pane, 3, 0, 0.4, 0); else Face(at.P, at.Y*(w/2 - 0.09), at.Z*(h/2 - 0.09), ink, pane, 0.4); }
      double size = Math.Clamp(d/22, 1, 2.4), slant = at.X.Cross(o).Len/d, seen = Drone.Smooth(0.14, 0.42, slant); for (int k = 0; k < 3; k++) { V3 tip = at.P - at.X*((0.55 + 0.75*k)*size); double e = (seer - tip).Len; Chevron(tip, at.X, seer - tip, 0.30*size, 0.30*size, 0.032*size, 1.15, ink, seen*Drone.Smooth(1.5, 4, e)*(1 - 0.22*k), back); }
    }

    Pose Way(Challenge t, Gate q) { return t is Game && (seer - q.At.P).Dot(q.At.X) > 0 ? new Pose(q.At.P, (q.At.R*Quat.Axis(V3.UZ, Math.PI)).Unit) : q.At; } // in the games an opening is right from either side
    void Guide(ViewState s) {
      var t = s.Task; if (t == null || t.Stage == Stage.Done) return; var g = t.Course != null ? t.Course.Gates : M.Gates; if (t.Course != null && t.Course != M.Course) return;
      if (t.Then >= 0 && t.Then < g.Count && t.Then != t.Target) { var q = g[t.Then]; Opening(Way(t, q), q.W, q.H, q.Round, false, 0); } if (t.Target >= 0 && t.Target < g.Count) { var q = g[t.Target]; Opening(Way(t, q), q.W, q.H, q.Round, true, 0); }
      foreach (var m in t.Marks) Sign(m); if (t is Game play) Lights(play);
    }
    void Sign(Mark m) {
      double S = Math.Max(0.05, m.Size), f = Math.Clamp(m.Fill, 0, 1), d = (seer - m.At.P).Len; V3 ink = m.Next ? Next : Later; double a = m.Next ? 1 : 0.55, half = m.Next ? 0.026 : 0.012, least = m.Next ? 1.05 : 0.70, back = m.Next ? 0.35 : 0;
      switch (m.Kind) {
        case MarkKind.Ring: Opening(m.At, 2*S + 0.10, 2*S + 0.10, true, m.Next, f); break;
        case MarkKind.Box: { // edges, the corners heavier; the time already spent in it rises like water
          V3 x = m.At.X*S, y = m.At.Y*S, z = m.At.Z*S; double level = 2*f - 1; Func<int, double> su = i => i%4 == 1 || i%4 == 2 ? 1 : -1, sv = i => i%4 > 1 ? 1 : -1; for (int i = 0; i < 4; i++) { double u = su(i), v = sv(i); V3 c = m.At.P + x*u + y*v, e = m.At.P + x*su(i + 1) + y*sv(i + 1); foreach (int k in new[] { -1, 1 }) { bool done = k < 0 ? f > 0 : f > 0.999; V3 p = c + z*k, q = e + z*k; Stroke(p, q, half*(done ? 1.3 : 0.7), least*(done ? 1.3 : 1), done ? Full : ink, a*0.9, back, 1); }
            double pane = m.Next ? 0.13*(1 - Drone.Smooth(0.12, 0.35, 2*S/d)) : 0; if (pane > 0.004) Face((c + e)*0.5, (e - c)*0.5, z, ink, pane, 0.4); // from far away also its sides
            if (f > 0) Stroke(c - z, c + z*level, half*1.3, least*1.2, Full, a, back); if (f < 1) Stroke(c + z*level, c + z, half*0.7, least, ink, a*0.9, back); if (f > 0 && f < 1) Stroke(c + z*level, e + z*level, half*1.3, least*1.2, Full, a, back, 1);
            if (m.Next) foreach (int k in new[] { -1, 1 }) { V3 p = c + z*k; if (k > 0 || f <= 0) { double l = 0.22; Stroke(p, p - x*(u*l), half*1.4, least*1.3, ink, a, back, 0.6); Stroke(p, p - y*(v*l), half*1.4, least*1.3, ink, a, back, 0.6); Stroke(p, p - z*(k*l), half*1.4, least*1.3, ink, a, back, 0.6); } } } break; }
        case MarkKind.Spot: { // circle on the ground with a cross and a low fence of light, which stays visible above the grass
          V3 c = m.At.P; double g = Math.Max(M.Ground(c.X, c.Y), town ? 0 : -99), e = Math.Max(0.4, S); bool on = c.Z > g + 0.35; V3 up = V3.UZ; if (!on) { if (!town) /* the streets are flat, and by the kerb or the quay the slope would be a wrong one */ up = new V3(M.Ground(c.X - e, c.Y) - M.Ground(c.X + e, c.Y), M.Ground(c.X, c.Y - e) - M.Ground(c.X, c.Y + e), 2*e).Unit; c = new V3(c.X, c.Y, Math.Max(c.Z, g) + 0.05); } V3 nose = m.At.X - up*m.At.X.Dot(up); if (nose.Len < 0.1) nose = V3.UX - up*up.X; nose = nose.Unit; var flat = new Pose(c, Quat.LookZ(nose, up)); /* its Z is the nose */ V3 l = up.Cross(nose); double see = back + 0.25;
          int n = Math.Clamp((int)(16 + S*10), 24, 48); for (int i = 0; i < n; i++) { double t0 = i*2*Math.PI/n, t1 = (i + 1)*2*Math.PI/n; V3 p = c + (nose*Math.Cos(t0) - l*Math.Sin(t0))*S, q = c + (nose*Math.Cos(t1) - l*Math.Sin(t1))*S; bool done = i + 0.5 < f*n; Stroke(p, q, half*(done ? 1.5 : 1), least*(done ? 1.35 : 1), done ? Full : ink, a, see); if (m.Next) Face((p + q)*0.5 + up*0.14, (q - p)*0.5, up*0.14, done ? Full : ink, 0.42, 0.2, 1); }
          double r = Math.Min(0.35*S, 0.5); Stroke(c - nose*r, c + nose*r, half*0.8, least*0.8, ink, a*0.9, see); Stroke(c - l*r, c + l*r, half*0.8, least*0.8, ink, a*0.9, see);
          double hang = Drone.Smooth(7, 18, d); if (m.Next && hang > 0.01) { double k = Math.Clamp(d/16, 1, 3.5); V3 tip = c + V3.UZ*(0.6 + 0.35*k); for (int i = 0; i < 2; i++) Chevron(tip + V3.UZ*(i*0.42*k), -V3.UZ, seer - tip, 0.30*k, 0.34*k, 0.026*k, 1, ink, hang, back); } break; } // from far away: arrows from above
        case MarkKind.Arrow: { // seen along its length the shaft is only a point, there a second head across the first makes a star of it
          V3 w = m.At.X, tip = m.At.P + w*S, o = seer - (m.At.P + w*(S*0.5)); double head = Math.Min(0.34*S, 0.6), u = Math.Clamp((seer - m.At.P).Dot(w), 0, S), by = Drone.Smooth(0.4, 1.6, (seer - m.At.P - w*u).Len), slant = w.Cross(o).Len/Math.Max(0.1, o.Len), end = 1 - Drone.Smooth(0.15, 0.45, slant); V3 look = slant > 0.03 ? o : m.At.Z; a *= by;
          Stroke(m.At.P, tip - w*(half*1.5), half*1.2, least*1.2, ink, a, back); Chevron(tip, w, look, head, head*0.62, half*1.2, least*1.2, ink, a, back); if (end > 0.01) Chevron(tip, w, w.Cross(look), head, head*0.62, half*1.2, least*1.2, ink, a*end, back); if (f > 0) Stroke(m.At.P, m.At.P + w*(S*f), half*1.7, least*1.5, Full, a, back); break; }
      }
    }

    void ShowGuide(ViewState s, double dt, double tan) {
      strokeN = 0; mil = tan*2/1000; seer = shot.Eye; Guide(s); ShowOthers(s, dt); bool any = strokeN > 0; if (strokeNode.Visible != any) strokeNode.Visible = strokeBehind.Visible = any; if (any) { if (strokeMesh.InstanceCount*20 != strokes.Length) { strokeMesh.InstanceCount = strokes.Length/20; strokeShown = -1; } strokeMesh.Buffer = strokes; } if (strokeN != strokeShown) strokeMesh.VisibleInstanceCount = strokeShown = strokeN;
    }
  }
}
