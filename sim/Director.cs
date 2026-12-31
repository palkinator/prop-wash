// The cameras of a replay. Because the whole flight is known, they can look ahead: the camera beside the course stands where the drone will
// pass in a moment, and the action camera is steadied with what comes afterwards, as programs for real action cameras do.
namespace Wash {
  using System; using System.Collections.Generic; using System.Threading.Tasks;

  public enum Side { Goggles, Action, Behind, Around, Course, Mixed, Free } // what the pilot saw; the camera on top of the drone, steadied; behind the drone; circling round it; fixed places beside the way; all of these by turns; flown by the player
  public class Director {
    public static readonly string[] Names = { "Goggles", "Action camera", "Behind", "Around", "Beside", "Mixed", "Free" };
    public class Take { public double From, To; public Side Side; public V3 At; } // Course: where it stands; the other two follow the drone
    readonly Film f; readonly Place w; public List<Take> Takes; public bool Ready { get { return Takes != null; } } // sorted, without gaps
    public Director(Film film, Place place) { f = film; w = place; }

    // the pose averaged over the time before and after t, never across a jump. s: width of the bell curve in seconds
    public Pose Calm(double t, double s) {
      double a, b; f.Piece(t, 3*s + 0.02, out a, out b); V3 p = V3.Zero; double qw = 0, qx = 0, qy = 0, qz = 0, sum = 0; var mid = f.At(t).R; const int n = 12; double r = Math.Min(3*s, Math.Min(t - a, b - t)); if (r < 0.005) return f.At(t); // equally far to both sides, or it would drift off near an end
      for (int i = -n; i <= n; i++) { double d = r*i/n, k = Math.Exp(-d*d/(2*s*s)); var q = f.At(t + d); double g = q.R.W*mid.W + q.R.X*mid.X + q.R.Y*mid.Y + q.R.Z*mid.Z < 0 ? -k : k; p += q.P*k; qw += q.R.W*g; qx += q.R.X*g; qy += q.R.Y*g; qz += q.R.Z*g; sum += k; } var c = new Quat(qw, qx, qy, qz); return new Pose(p/sum, qw*qw + qx*qx + qy*qy + qz*qz < 1e-3*sum*sum ? mid : c.Unit); }

    static Pose Facing(V3 eye, V3 to) { V3 x = (to - eye).Unit; if (x.Len < 0.5) x = V3.UX; V3 y = V3.UZ.Cross(x); y = y.Len < 0.02 ? V3.UY : y.Unit; return new Pose(eye, Frame(x, y, x.Cross(y))); }
    static Quat Frame(V3 x, V3 y, V3 z) { return Quat.LookZ(z, x); }
    // circling round the drone: turn and height of the camera in radians, metres away
    public Pose Around(double t, double turn, double up, double far, out double fov) { V3 p = Calm(t, 0.05).P, d = new V3(Math.Cos(turn)*Math.Cos(up), Math.Sin(turn)*Math.Cos(up), Math.Sin(up)); double open = w.Ray(p, d, far + 0.15, false), r = Math.Min(far, open > 0.45 ? open - 0.15 : open*0.6); V3 eye = p + d*r; eye.Z = Math.Max(eye.Z, w.Ground(eye.X, eye.Y) + 0.08); fov = 62; return Facing(eye, p); }
    public Pose Beside(Take c, double t, out double fov) { V3 p = Calm(t, 0.07).P; double d = (Calm(t, 0.35).P - c.At).Len; fov = Math.Clamp(66*Math.Pow(3/Math.Max(1.2, d), 0.62), 15, 72); return Facing(c.At, p); } // it looks closer when the drone is far away
    public Take Now(double t) { if (Takes == null || Takes.Count == 0) return null; int a = 0, b = Takes.Count - 1; while (a < b) { int m = (a + b + 1)/2; if (Takes[m].From <= t) a = m; else b = m - 1; } return Takes[a]; }

    // ---------- finding the places beside the course ----------
    public Task Plan() { return Task.Run(() => { var l = new List<Take>(); try { double t = 0; int n = 0; while (t < f.Length - 0.02) { var c = Next(t, n++); l.Add(c); t = c.To; } } catch (Exception) { l.Clear(); } if (l.Count == 0) l.Add(new Take { To = f.Length + 1, Side = Side.Behind }); Takes = l; }); }
    Take Next(double t, int n) {
      double a, end; f.Piece(t, 9, out a, out end); if (end >= f.Length - 0.02) end = f.Length + 1; else end += Film.Dt; if (end - t < 0.8) return new Take { From = t, To = Math.Max(end, t + 0.05), Side = Side.Behind }; // up to the next jump
      const int tries = 90; const double step = 0.15; int steps = Math.Min(48, (int)((end - t)/step) + 1); var way = new V3[steps]; for (int i = 0; i < steps; i++) way[i] = f.At(Math.Min(t + i*step, f.Length)).P; var good = new double[tries]; var spot = new V3[tries]; var till = new double[tries];
      Parallel.For(0, tries, new ParallelOptions { MaxDegreeOfParallelism = Math.Max(1, System.Environment.ProcessorCount/2) }, i => {
        var r = new Random(n*1000 + i*7 + 3); good[i] = -1; V3 p = way[Math.Min(steps - 1, r.Next(3, 20))]; double turn = r.NextDouble()*2*Math.PI, up = Math.Asin(-0.45 + 1.15*r.NextDouble()), far = 1.3*Math.Pow(6.5, r.NextDouble()); V3 c = p + new V3(Math.Cos(turn)*Math.Cos(up), Math.Sin(turn)*Math.Cos(up), Math.Sin(up))*far; double g = w.Ground(c.X, c.Y); if (c.Z < g + 0.35) c.Z = g + 0.35 + 0.8*r.NextDouble(); if (w.Clear(c) < 0.30) return; foreach (var q in w.GreenAt(c)) if ((q.P - c).Len < q.R + 0.3) return; spot[i] = c;
        int seen = 0, blind = 0, last = 0; double near = 1e9, sum = 0; for (int k = 0; k < steps; k++) { double d = (way[k] - c).Len; near = Math.Min(near, d); if (d < 0.55) return; bool ok = d < 26 && w.Sees(c, way[k]); if (k < 2 && !ok) return; if (ok) { seen++; last = k; blind = 0; sum += Math.Min(1, 4/d); } else if (++blind > 3) break; }
        double len = Math.Min(last*step, 5.5), turnRate = 0; for (int k = 1; k <= last; k++) { V3 u = (way[k] - c).Unit, v = (way[k - 1] - c).Unit; turnRate = Math.Max(turnRate, Math.Acos(Math.Clamp(u.Dot(v), -1, 1))/step); } till[i] = last*step; if (len < 1.5 && end - t > 2) return;
        good[i] = len*0.8 + 2.2*sum/Math.Max(1, seen) + (near < 4 ? 0.8 : 0) - Math.Max(0, turnRate - 3.5)*0.35 - (seen < last ? 0.8 : 0) + r.NextDouble()*0.3; });
      int best = -1; for (int i = 0; i < tries; i++) if (good[i] > 0 && (best < 0 || good[i] > good[best])) best = i; if (best < 0) return new Take { From = t, To = Math.Min(end, t + 1.8), Side = Side.Behind };
      double stop = Math.Min(end, t + Math.Min(6.5, till[best])); if (end - stop < 0.8) stop = end; return new Take { From = t, To = Math.Max(stop, t + 0.3), Side = Side.Course, At = spot[best] };
    }
    // the mixed picture: places beside the course, and in between the other cameras
    static readonly Side[] turns = { Side.Course, Side.Action, Side.Course, Side.Behind, Side.Course, Side.Goggles, Side.Course, Side.Around }; public Side Mix(double t) { if (Takes == null) return Side.Behind; int i = Takes.IndexOf(Now(t)); var s = turns[i%turns.Length]; return s == Side.Course && Takes[i].Side != Side.Course ? Side.Behind : s; }
  }
}
