// What a lesson is made of: exercises, each with one thing to do, how it is recognised, and how the teacher does it.
// Everything is measured on the drone, never on the cap, so it works with every setting.
namespace Wash.Lessons {
  using System; using System.Collections.Generic; using System.Globalization;

  // something that is counted for the stars; the smaller the better. Is: how it is written, Need: what the next star wants
  class Measure { public string Id, Is, Need; public double Three, Two, V; public int Level { get { return V <= Three + 1e-9 ? 3 : V <= Two + 1e-9 ? 2 : 1; } } public string Now { get { return string.Format(CultureInfo.InvariantCulture, Is, V); } } public string Next { get { return string.Format(CultureInfo.InvariantCulture, Need, Level == 2 ? Three : Two); } } }

  abstract class Exercise {
    public string Goal = "", Hint = ""; public double[] Cue = new double[6]; public readonly List<Mark> Lights = new List<Mark>(); public double Done; // Done 0..1
    public V3 Home; public double HomeYaw, Range = 80;                                 // Home: where the drone comes back to after a crash, Z above the ground; Range: how far from there it may go before it is called back
    public virtual void Placed() { }                                                  // Home is known now: put up the lights
    public virtual void Begin(Practice l, Drone d) { Done = 0; }                       // also after a crash
    public abstract bool Fly(Practice l, Drone d, Fc f, V3 before, double dt);         // true: done
    public abstract void Teach(Tutor t, double[] c, double dt);
    [ThreadStatic] public static Where Site; public readonly Where Where = Site;       // Site: the place of the lesson that is being put together right now, see School.Add
    protected double Floor(double x, double y) { return Place.Height(Where, x, y); } protected V3 On(double x, double y, double up) { return new V3(x, y, Floor(x, y) + up); } // roofs and decks do not count as ground, the water of the canal does
    public static double Off(double a, double b) { return Math.Abs(Math.IEEERemainder(a - b, 2*Math.PI)); }
    public static double Nose(Drone d) { V3 x = d.At.X, z = d.At.Z; return Math.Abs(x.Z) < 0.95 ? Math.Atan2(x.Y, x.X) : Math.Atan2(-z.Y*x.Z, -z.X*x.Z); }
  }

  static class Wording {
    public static T Say<T>(this T e, string goal, string hint, double fwd = 0, double lift = 0, double tilt = 0, double lean = 0, double twist = 0) where T : Exercise { e.Goal = goal; e.Hint = hint; e.Cue = new[] { 0, fwd, lift, tilt, lean, twist }; return e; }
    public static T From<T>(this T e, double x, double y, double z, double yaw = 0) where T : Exercise { e.Home = new V3(x, y, z); e.HomeYaw = yaw; return e; }
  }

  // ---------- a lesson made of exercises ----------
  class Practice : Lesson {
    public bool Counted; /* starts with 3 2 1 by itself instead of waiting for the hand */ public readonly List<Exercise> Do = new List<Exercise>(); public readonly List<Measure> Rated = new List<Measure>(); public Exercise Now; public int Crashes, Helped;
    double said, bump; string word, wordHint; V3 last; bool fallen, far; public const double Limit = 300;
    public Practice(string id, string title, Mode mode, double x, double y, double z, double yaw = 0) { Id = id; Title = title; Mode = mode; Course = new Course { Id = "lesson-" + id, Name = title, Where = Exercise.Site }; Air = z > 0; Start = new V3(x, y, z); Yaw = yaw; }
    public Practice Add(params Exercise[] all) { foreach (var e in all) { if (e.Home.Len2 == 0) { e.Home = Do.Count == 0 ? new V3(Start.X, Start.Y, Math.Max(2, Start.Z)) : Do[Do.Count-1].Home; e.HomeYaw = Do.Count == 0 ? Yaw : Do[Do.Count-1].HomeYaw; } e.Placed(); Do.Add(e); } Parts = Do.Count; return this; }
    public Practice Rate(string id, double three, double two, string isText, string need) { Rated.Add(new Measure { Id = id, Three = three, Two = two, Is = isText, Need = need }); return this; }
    public Practice Ready() { Now = Do[0]; Now.Begin(this, null); Light(); Tell(); return this; }
    public Measure this[string id] { get { return Rated.Find(m => m.Id == id); } }
    public void Worst(string id, double v) { var m = this[id]; if (m != null && v > m.V) m.V = v; } public void Tally(string id, double v = 1) { var m = this[id]; if (m != null) m.V += v; }
    public void Note(string s, string hint = "", double sec = 2.5) { word = s; wordHint = hint; said = sec; }

    public bool Noted { get { return said > 0.2; } }

    public void Light() { Marks.Clear(); foreach (var m in Now.Lights) Marks.Add(m); if (Part < Parts) { var n = Do[Part]; if (n.Lights.Count > 0 && !Marks.Contains(n.Lights[0])) { n.Lights[0].Next = false; Marks.Add(n.Lights[0]); } } }
    void Tell() { if (far) { Goal = "Too far away"; Hint = "Fly back, or press button 3 (Space)"; Array.Clear(Cue, 0, 6); return; } Goal = said > 0 ? word : Now.Goal; Hint = said > 0 ? wordHint : Now.Hint; Array.Copy(Now.Cue, Cue, 6); }
    public override Coach Teacher(Drone d, Fc f) { return new Tutor(this, d, f); }
    public override void Fallen(Drone d, Fc f) { if (Stage != Stage.Fly || fallen) return; Crashes++; fallen = true; }
    public override void Back(Drone d, out V3 at, out double yaw) { at = Now.Home; yaw = Now.HomeYaw; }

    public override void Step(Drone d, Fc f, V3 before, double dt) {
      if (Stage == Stage.Ready) { // in the air the drone waits where it is until the hand moves
        if (Air) { d.At = new Pose(new V3(Start.X, Start.Y, Course.H(Start.X, Start.Y) + Start.Z), Quat.Axis(V3.UZ, Yaw)); d.V = d.Om = V3.Zero; double most = 0; for (int i = 1; i < 6; i++) most = Math.Max(most, Math.Abs(f.Cap[i])); if (most < 0.08 && !Counted) return; } else if (f.Landed) return;
        double slow = Mode == Mode.Acro ? Math.Clamp(400/f.MaxRate, 1, 2) : 1; foreach (var m in Rated) if (m.Id == "lost" || m.Id == "drop") { m.Three = Math.Round(m.Three*slow); m.Two = Math.Round(m.Two*slow); } // who has set slow turning needs more height for the same trick
        Stage = Counted ? Stage.Count : Stage.Fly; if (Counted) { Count = 3; News.Enqueue("count"); } last = d.At.P; Now.Begin(this, d); Light(); Tell(); return;
      }
      if (Stage == Stage.Count && Counted && Time == 0) { if (Air) { d.At = new Pose(new V3(Start.X, Start.Y, Course.H(Start.X, Start.Y) + Start.Z), Quat.Axis(V3.UZ, Yaw)); d.V = d.Om = V3.Zero; } int c = (int)Math.Ceiling(Count); Count -= dt; if ((int)Math.Ceiling(Count) != c && Count > 0) News.Enqueue("count"); if (Count <= 0) { Stage = Stage.Fly; News.Enqueue("go"); } last = d.At.P; Tell(); return; }
      if (Stage == Stage.Count) { int c = (int)Math.Ceiling(Count); Count -= dt; if ((int)Math.Ceiling(Count) != c && Count > 0) News.Enqueue("count"); if (Count <= 0) { Stage = Stage.Fly; News.Enqueue("go"); } Now.Fly(this, d, f, before, dt); last = d.At.P; Tell(); return; }
      if (Stage != Stage.Fly) return; Time += dt; said -= dt; if (d.Touching && !f.Landed) { if (Time > bump) Tally("touch"); bump = Time + 0.6; } // scraping along something is one touch, not many
      if ((before - last).Len > 0.3 || fallen && !f.Crashed && !f.Off) { if (!fallen) Helped++; fallen = false; said = 0; Now.Begin(this, d); Light(); if (Stage != Stage.Fly) { last = d.At.P; Tell(); return; } } last = d.At.P;
      if (Time > Limit) { Fail("Five minutes are over. Take it in smaller steps, or watch the teacher first."); return; } if (f.Crashed || f.Off) return;
      double dx = d.At.P.X - Now.Home.X, dy = d.At.P.Y - Now.Home.Y; far = dx*dx + dy*dy > Now.Range*Now.Range; bool done = Now.Fly(this, d, f, before, dt);
      if (done) { said = 0; if (Part == Parts) { End(); return; } Part++; Now = Do[Part-1]; News.Enqueue("step"); Now.Begin(this, d); Light(); } Progress = (Part - 1 + Math.Clamp(Now.Done, 0, 1))/Parts; Tell();
    }
    void Fail(string why) { Stage = Stage.Done; Passed = false; Stars = 0; Result = why; Clean(); News.Enqueue("fail"); }
    void Clean() { Marks.Clear(); Goal = Hint = ""; Target = Then = -1; Array.Clear(Cue, 0, 6); }
    void End() {
      Stage = Stage.Done; Passed = true; Progress = 1; var t = this["time"]; if (t != null) t.V = Time; int s = 3; foreach (var m in Rated) s = Math.Min(s, m.Level); int falls = Crashes + Helped; string need = null; foreach (var m in Rated) if (m.Level == s && s < 3) { need = m.Next; break; }
      if (falls > 0) { if (need == null || s == 1) need = s == 1 ? need : "no crash and no help"; s = Math.Max(1, s - 1); } Stars = s; var words = new List<string>(); foreach (var m in Rated) words.Add(m.Now); if (Crashes > 0) words.Add(Crashes == 1 ? "1 crash" : Crashes + " crashes"); if (Helped > 0) words.Add("put back " + (Helped == 1 ? "once" : Helped + " times"));
      Result = string.Join(", ", words); Result = char.ToUpperInvariant(Result[0]) + Result.Substring(1) + "." + (s < 3 ? " For " + (s + 1) + " stars: " + need + "." : ""); Clean(); News.Enqueue("done");
    }
  }

  // ---------- the exercises ----------
  // be in a box of light for some seconds; with Yaw set the nose has to point that way; with Quick set the drone has to have been that fast on the way (m/s)
  class Stay : Exercise {
    readonly V3 c, s; readonly double sec; public double Yaw = double.NaN, Quick, Pace = 7; bool was; double top;
    public Stay(double x, double y, double up, double half, double sec, double high = 0) { c = On(x, y, up); s = new V3(half, half, high > 0 ? high : half); this.sec = sec; Lights.Add(new Mark { Kind = MarkKind.Box, At = new Pose(c, Quat.Identity), Size = half }); }
    public override void Begin(Practice l, Drone d) { Done = 0; was = false; top = 0; Lights[0].Fill = 0; Lights[0].Next = true; }
    public override bool Fly(Practice l, Drone d, Fc f, V3 before, double dt) {
      V3 p = d.At.P - c; bool inside = Math.Abs(p.X) < s.X && Math.Abs(p.Y) < s.Y && Math.Abs(p.Z) < s.Z && !f.Landed; double v = d.V.Len; top = Math.Max(top, v); if (was && !inside && Done > 0.05) l.Tally("out"); was = inside; if (!inside) { Done = Math.Max(0, Done - dt*0.3/sec); Lights[0].Fill = Done; return false; }
      if (Quick > 0 && top < (f.Mode == Mode.Angle ? Math.Min(Quick, 0.7*f.MaxSpeed) : Quick)) { l.Note("Too slow on the way, once more", "Go back and slide the cap further forward"); return false; } if (!double.IsNaN(Yaw) && Off(Nose(d), Yaw) > 0.7) { l.Note("Point the nose forward again", "Twist the cap", 0.1); return false; }
      Done += dt/sec; Lights[0].Fill = Math.Min(1, Done); return Done >= 1;
    }
    public override void Teach(Tutor t, double[] c6, double dt) { V3 to = c - t.D.At.P; double flat = Math.Sqrt(to.X*to.X + to.Y*to.Y), yaw = !double.IsNaN(Yaw) ? Yaw : flat > 3 ? Math.Atan2(to.Y, to.X) : t.Yaw0; if (flat > 3) t.Yaw0 = yaw; if (Off(Nose(t.D), yaw) > 0.5 && flat > 3) { t.Go(c6, t.Rest, yaw, 2); return; } t.Rest = t.D.At.P; t.Go(c6, c, yaw, Pace); }
  }
  // turn the nose towards a ring of light and keep it there
  class Face : Exercise {
    readonly V3 to; readonly double sec; V3 from; public Face(double x, double y, double up, double tx, double ty, double sec) { from = On(x, y, up); to = On(tx, ty, up); this.sec = sec; V3 w = to - from; Lights.Add(new Mark { Kind = MarkKind.Ring, At = new Pose(to, Quat.Axis(V3.UZ, Math.Atan2(w.Y, w.X))), Size = 1.5 }); }
    public override void Begin(Practice l, Drone d) { Done = 0; Lights[0].Fill = 0; Lights[0].Next = true; }
    public override bool Fly(Practice l, Drone d, Fc f, V3 before, double dt) { V3 w = to - d.At.P; bool on = Off(Nose(d), Math.Atan2(w.Y, w.X)) < 0.21 && !f.Landed; V3 off = d.At.P - from; l.Worst("drift", Math.Sqrt(off.X*off.X + off.Y*off.Y)); Done = on ? Done + dt/sec : Math.Max(0, Done - dt/sec); Lights[0].Fill = Math.Min(1, Done); return Done >= 1; }
    public override void Teach(Tutor t, double[] c, double dt) { V3 w = to - t.D.At.P; t.Go(c, from, Math.Atan2(w.Y, w.X), 2); }
  }
  // fly through rings of light or real gates, in their order
  class Way : Exercise {
    readonly List<Gate> gates; readonly int first; readonly bool real; int i; double wait; public double Pace = 7; public string Word = "ring";
    public Way(Course c, int first, int n) { real = true; this.first = first; gates = c.Gates.GetRange(first, n); Word = "gate"; }
    public Way(double radius, params (double X, double Y, double Up, double Deg)[] p) { gates = new List<Gate>(); foreach (var q in p) { gates.Add(new Gate { At = new Pose(On(q.X, q.Y, q.Up), Quat.Axis(V3.UZ, q.Deg*Math.PI/180)), W = 2*radius, H = 2*radius, Round = true, Look = Look.Open }); Lights.Add(new Mark { Kind = MarkKind.Ring, At = gates[gates.Count-1].At, Size = radius }); } }
    public Way Slope(double deg) { for (int k = 0; k < gates.Count; k++) { gates[k].At.R = gates[k].At.R*Quat.Axis(V3.UY, deg*Math.PI/180); Lights[k].At = gates[k].At; } return this; }
    public Way Open(double w, double h, string word = "opening") { foreach (var g in gates) { g.Round = false; g.W = w; g.H = h; } Word = word; return this; }            // the light only shows the way: anywhere through the real opening counts
    double lo = double.NegativeInfinity, hi = double.PositiveInfinity; public Way Between(double lo, double hi) { this.lo = lo; this.hi = hi; return this; }                 // heights above the ground to stay in; the seconds outside are counted
    public override void Begin(Practice l, Drone d) { if (d == null || l.Now != this || i >= gates.Count) i = 0; Show(l); }
    void Show(Practice l) { Done = i/(double)gates.Count; for (int k = 0; k < Lights.Count; k++) Lights[k].Next = k == i; if (real) { l.Target = first + i; l.Then = i + 1 < gates.Count ? first + i + 1 : -1; } else l.Target = l.Then = -1; }
    public override bool Fly(Practice l, Drone d, Fc f, V3 before, double dt) {
      var g = gates[i]; int s = g.Pass(before, d.At.P); wait -= dt; if (d.Dirty > 0.3) l.Tally("dirty", dt); if (d.Ground < lo || d.Ground > hi) { l.Tally("band", dt); if (!l.Noted) l.Note(d.Ground > hi ? "Too high, stay below " + hi.ToString("0.#", CultureInfo.InvariantCulture) + " metres" : "Too low", d.Ground > hi ? "Push the cap down a little" : "Lift the cap a little", 0.3); } if (s == 1) { l.News.Enqueue("gate"); i++; Home = g.At*new V3(1.8, 0, 0); Home.Z = Math.Max(1.2, Home.Z - Floor(Home.X, Home.Y)); HomeYaw = Math.Atan2(g.At.X.Y, g.At.X.X); if (i == gates.Count) { l.Target = l.Then = -1; Done = 1; return true; } if (Lights.Count > 0) { l.Marks.Remove(Lights[i-1]); } Show(l); return false; }
      V3 a = g.At.Inv*before, b = g.At.Inv*d.At.P; if (a.X < 0 && b.X >= 0 && wait <= 0 && b.Y*b.Y + b.Z*b.Z < 144) { wait = 2; l.Tally("miss"); l.Note("Missed the " + Word + ", go around", "Back in front of it and through again"); } return false;
    }
    // the teacher follows a smooth curve from ring to ring
    int seg = -1, base0; bool again; double s0; Pose from; static V3 Curve(Pose a, Pose b, double u, out V3 tan) { double k = 1.17*(b.P - a.P).Len, u2 = u*u, u3 = u2*u; V3 m0 = a.X*k, m1 = b.X*k; tan = a.P*(6*u2 - 6*u) + m0*(3*u2 - 4*u + 1) + b.P*(6*u - 6*u2) + m1*(3*u2 - 2*u); return a.P*(2*u3 - 3*u2 + 1) + m0*(u3 - 2*u2 + u) + b.P*(3*u2 - 2*u3) + m1*(u3 - u2); }
    static Quat Flat(V3 v) { return Quat.Axis(V3.UZ, Math.Atan2(v.Y, v.X)); }
    Pose Node(int k) { return k < base0 ? from : k < gates.Count ? gates[k].At : new Pose(gates[k-1].At*new V3(12*(k - gates.Count + 1), 0, 0), gates[gates.Count-1].At.R); }
    V3 Ahead(double metres, out V3 dir) { int k = seg; double u = s0; V3 p, tan; while (true) { p = Curve(Node(k-1), Node(k), u, out tan); double l = Math.Max(1, tan.Len); if (metres <= 0) break; double du = 0.04; metres -= l*du; u += du; if (u >= 1) { if (k >= gates.Count) break; u -= 1; k++; } } dir = tan.Unit; return p; }
    public override void Teach(Tutor t, double[] c, double dt) {
      V3 p = t.D.At.P; if (t.Phase == 0) { var g = gates[i]; V3 q0 = g.At.Inv*p; if (again) { V3 to = g.At*new V3(-8, 0, q0.X > -5 ? 3.8 : 0); if (q0.X < -5 && (to - p).Len < 1.2 && t.D.V.Len < 2.5) again = false; else { V3 e = to - p; t.Go(c, to, q0.X < -5 && e.Len < 4 ? Math.Atan2(g.At.X.Y, g.At.X.X) : Math.Atan2(e.Y, e.X), 5); return; } } // missed: back in front of it, above it where something stands
        V3 w = g.At.P - p; from = new Pose(p, t.D.V.X*t.D.V.X + t.D.V.Y*t.D.V.Y > 4 ? Flat(t.D.V) : Flat(w)); base0 = seg = i; s0 = 0; t.Next(); } if (i > seg) { seg = i; s0 = 0; } V3 tan, q; for (int n = 0; n < 4; n++) { q = Curve(Node(seg-1), Node(seg), s0, out tan); double e = (p - q).Dot(tan)/Math.Max(1, tan.Len2); if (e <= 0) break; s0 = Math.Min(1, s0 + e*0.7); if (s0 >= 1 && seg < gates.Count) { if (i > seg || (gates[seg].At.Inv*p).X > 0) { seg++; s0 = 0; } else break; } }
      if (seg > i + 1 || seg == i + 1 && (gates[i].At.Inv*p).X > 1.5) { t.Phase = 0; again = true; return; } q = Ahead(0, out tan); double v = Math.Max(3, t.D.V.Len); V3 d1, d2; Ahead(v*0.10, out d1); Ahead(v*0.42, out d2); double turn = Math.IEEERemainder(Math.Atan2(d2.Y, d2.X) - Math.Atan2(d1.Y, d1.X), 2*Math.PI)/0.32, slow = Pace/(1 + 0.10*Math.Abs(turn)); if (t.D.V.Len < slow - 2) slow = t.D.V.Len + 2; V3 off = q - p; off = off - tan*off.Dot(tan); V3 wish = d1*slow + off*1.8, ff = (d2 - d1)*(slow/0.32); V3 nose; Ahead(v*0.30, out nose); t.Vel(c, wish, Math.Atan2(nose.Y, nose.X), ff, turn);
    }
  }
  // land on a spot
  class Land : Exercise {
    readonly V3 spot; readonly double r; double fall; bool told; public Land(double x, double y, double r, double roof = double.NaN) { spot = On(x, y, 0); if (!double.IsNaN(roof)) spot.Z = roof; this.r = r; // roof: height of the roof it lies on 
      Lights.Add(new Mark { Kind = MarkKind.Spot, At = new Pose(spot, Quat.Identity), Size = r }); }
    double Over(Drone d) { return d.Ground - (spot.Z - Floor(spot.X, spot.Y)); } // height above the spot
    double Far(V3 p) { return Math.Sqrt((p.X - spot.X)*(p.X - spot.X) + (p.Y - spot.Y)*(p.Y - spot.Y)); }
    public override void Begin(Practice l, Drone d) { Done = fall = 0; told = false; Lights[0].Next = true; }
    public override bool Fly(Practice l, Drone d, Fc f, V3 before, double dt) { if (!d.Touching && Over(d) < 0.5) fall = fall*(1 - dt*20) + Math.Max(0, -d.V.Z)*dt*20; if (!f.Landed) { told = false; return false; } double m = Far(d.At.P); if (m > r || Math.Abs(Over(d)) > 0.5) { if (!told) l.Note("Down, but not on the spot. Lift off again", "Lift the cap, fly over the spot", 4); told = true; return false; } l.Worst("spot", m); l.Worst("fall", fall); return true; }
    public override void Teach(Tutor t, double[] c, double dt) { double m = Far(t.D.At.P), h = Over(t.D); V3 over = new V3(spot.X, spot.Y, 0); if (t.Phase == 0) { t.Go(c, over + V3.UZ*(spot.Z + 1.6), t.Yaw0, 6); if (m < 0.5 && t.D.V.Len < 0.6 && h < 2.4) t.Next(); return; } t.Go(c, over + V3.UZ*t.D.At.P.Z, t.Yaw0, 1); double keep = c[2]; V3 v = new V3((spot.X - t.D.At.P.X)*1.2, (spot.Y - t.D.At.P.Y)*1.2, -0.7); t.Vel(c, v, t.Yaw0, V3.Zero, 0); if (h < 0.09) { c[2] = -0.6; c[3] = c[4] = c[5] = c[1] = 0; } }
  }
}
