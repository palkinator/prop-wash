// Exercises that measure tricks: what the drone has turned about its own axes between two moments of level flight, and how high and which way it went.
namespace Wash.Lessons {
  using System; using System.Collections.Generic; using System.Globalization;

  enum Kind { Roll, Flip, BackFlip, Loop, Split, Half }
  // From one level moment to the next. The turning counts up to the first moment upright after having been upside down; wobbling afterwards only has to calm down before the trick is judged.
  class Turns {
    const double Deg = Math.PI/180; double calm; public bool Busy; public double Rx, Ry, Low = 1, T, Z0, Yaw0, Top, TopOver, Hit; public bool RollFirst; public V3 P0; bool over, up1; double nose1, z1;
    public void Clear(Drone d) { Busy = false; calm = 0; Rx = Ry = T = Hit = 0; Low = 1; over = up1 = false; TopOver = -1e9; if (d == null) return; Z0 = Top = d.At.P.Z; Yaw0 = Exercise.Nose(d); P0 = d.At.P; }
    public bool Over { get { return over; } } // has been upside down
    public bool Step(Drone d, double dt) { // true: level again after having been upside down
      double up = d.Up.Z; bool level = up > 0.80 && d.Om.Len < 1.6; if (!Busy) { if (level) { Clear(d); return false; } Busy = true; }
      double z = d.At.P.Z; if (d.Touching) Hit += dt; if (over && !up1 && up > 0.80) { up1 = true; nose1 = Exercise.Nose(d); z1 = z; } if (!up1) { T += dt; Rx += d.Om.X*dt/Deg; Ry += d.Om.Y*dt/Deg; } Top = Math.Max(Top, z); if (up < Low) Low = up; if (up < -0.2) { if (!over) { over = true; RollFirst = Math.Abs(Rx) > Math.Abs(Ry); } TopOver = Math.Max(TopOver, z); }
      calm = level ? calm + dt : 0; if (calm < 0.22) return false; if (over) return true; Clear(d); return false;
    }
    // what it was
    public double Down { get { return Z0 - z1; } } // lower than before when upright again
    public Kind? What() {
      double ax = Math.Abs(Rx), ay = Math.Abs(Ry); bool back = Exercise.Off(nose1, Yaw0) > 1.9; if (Low > -0.6 || T > 9) return null; if (ax > 265 && ax < 800 && ay < 125) return Kind.Roll;
      if (ay > 265 && ay < 800 && ax < 125) return Ry > 0 ? Kind.Flip : TopOver - Z0 > 2.5 && T > 0.8 ? Kind.Loop : Kind.BackFlip; if (back && ax > 90 && ax < 275 && Ry < -90 && Ry > -285) return RollFirst ? Kind.Split : Kind.Half; return null;
    }
  }

  class Trick : Exercise {
    public static double[] Tune = { 14.2, 130, 152, 330, 15, 321 }; // the teacher's loop: speed, turn rate up, down from this angle on, turn rate down, extra lift at the end, let go at
    readonly Kind kind; readonly int side; readonly Turns t = new Turns(); public double Least = 5; // side: 1 to the right, -1 to the left, 0 as he likes
    static readonly string[] names = { "a roll", "a flip forward", "a flip backward", "a loop", "a split S", "a half loop with a half roll" };
    public Trick(Kind k, int side = 0) { kind = k; this.side = side; }
    double arrow; public Trick Arrow(double len) { arrow = len; return this; } public override void Placed() { if (arrow > 0) Lights.Add(new Mark { Kind = MarkKind.Arrow, At = new Pose(On(Home.X, Home.Y, Home.Z), Quat.Axis(V3.UZ, HomeYaw)), Size = arrow }); }
    public override void Begin(Practice l, Drone d) { Done = 0; t.Clear(d); foreach (var m in Lights) m.Next = true; }
    double Height(Drone d) { return d.Ground; }
    public override bool Fly(Practice l, Drone d, Fc f, V3 before, double dt) {
      if (f.Landed) { t.Clear(d); l.Note("Take off and climb to " + Home.Z.ToString("0", CultureInfo.InvariantCulture) + " metres first", "Lift the cap", 0.1); return false; } if (!t.Busy && d.Ground < Least) { t.Clear(d); l.Note("Climb higher first, " + Home.Z.ToString("0", CultureInfo.InvariantCulture) + " metres are good", "Lift the cap", 0.1); return false; }
      bool end = t.Step(d, dt); double turned = kind == Kind.Split || kind == Kind.Half ? (Math.Abs(t.Rx) + Math.Abs(t.Ry))/360 : kind == Kind.Roll ? Math.Abs(t.Rx)/360 : Math.Abs(t.Ry)/360; Done = t.Busy ? Math.Clamp(turned, 0, 0.95) : 0; Lead(); if (!end) return false;
      Kind? w = t.What(); double lost = t.Z0 - d.At.P.Z, down = t.Down, yaw = Off(Nose(d), t.Yaw0)*180/Math.PI, dir = t.Rx; bool half = kind == Kind.Split || kind == Kind.Half; if (half) yaw = 180 - yaw; double hit = t.Hit, tall = t.TopOver - t.Z0; t.Clear(d);
      if (hit > 0) { l.Note("The ground was in the way, higher this time", "Climb first, then again"); return false; } bool right = w == kind || kind == Kind.BackFlip && w == Kind.Loop; if (!right) { string more = w == Kind.BackFlip && kind == Kind.Loop ? "A flip on the spot. Fly faster and tilt back less" : w == null ? "Not all the way round, once more" : "That was " + names[(int)w.Value] + ", once more"; l.Note(more, l.Now.Hint, 3); return false; }
      if (kind == Kind.Roll && side != 0 && Math.Sign(dir) != side) { l.Note("Good, but now to the " + (side > 0 ? "right" : "left"), Hint, 3); return false; }
      if (kind == Kind.Split && down < 1.5) { l.Note("It has to come out lower, once more", Hint, 3); return false; } if (kind == Kind.Half && down > -1) { l.Note("It has to come out higher, once more", Hint, 3); return false; }
      if (kind != Kind.Half) l.Worst("lost", lost); l.Worst("drop", Math.Abs(lost)); l.Worst("yaw", yaw); return true;
    }
    public string Goal2, Hint2; public double[] Cue2; string g1, h1; double[] c1; public Trick Then(string goal, string hint, double lift, double tilt, double lean) { Goal2 = goal; Hint2 = hint; Cue2 = new[] { 0, 0, lift, tilt, lean, 0 }; return this; }
    void Lead() { if (Goal2 == null) return; if (g1 == null) { g1 = Goal; h1 = Hint; c1 = Cue; } bool second = t.Busy && t.Over; Goal = second ? Goal2 : g1; Hint = second ? Hint2 : h1; Cue = second ? Cue2 : c1; }

    public override void Teach(Tutor u, double[] c, double dt) {
      V3 h = On(Home.X, Home.Y, Home.Z), dir = new V3(Math.Cos(HomeYaw), Math.Sin(HomeYaw), 0); var d = u.D; bool run = kind >= Kind.Loop; double back = run ? Math.PI : 0;
      if (u.Phase == 0) { V3 p = kind == Kind.Loop || kind == Kind.Half ? h - dir*12 : run ? h - dir*8 : h; u.Go(c, p, HomeYaw, 8); if (u.Quiet(p, HomeYaw)) u.Next(); return; }
      double sgn = side < 0 ? -1 : 1;
      switch (kind) {
        case Kind.Roll: if (u.Phase == 1) { c[2] = 0.55; if (u.T > 0.38) u.Next(); return; } if (u.Phase == 2) { c[4] = u.Rate(450)*sgn; c[2] = -0.35; if (Math.Abs(u.Rx) > 292) u.Next(); return; } u.Vel(c, V3.Zero, HomeYaw, V3.Zero, 0); if (u.T > 2.5) u.Phase = 0; return;
        case Kind.Flip: case Kind.BackFlip: { double s = kind == Kind.Flip ? 1 : -1; if (u.Phase == 1) { c[2] = 0.55; if (u.T > 0.40) u.Next(); return; } if (u.Phase == 2) { c[3] = u.Rate(450)*s; c[2] = -0.35; if (Math.Abs(u.Ry) > 292) u.Next(); return; } u.Vel(c, V3.Zero, HomeYaw, V3.Zero, 0); if (u.T > 2.5) u.Phase = 0; return; }
        case Kind.Loop: if (u.Phase == 1) { u.Vel(c, dir*(Tune[0] + 1.5), HomeYaw, V3.Zero, 0); if (d.V.Dot(dir) > Tune[0] || u.T > 4) u.Next(); return; } if (u.Phase == 2) { u.Round(c, u.Ry > -Tune[2] ? Tune[1] : Tune[3], u.Ry < -230 ? Tune[4] : 0); if (u.Ry < -Tune[5]) u.Next(); return; } u.Vel(c, V3.Zero, HomeYaw, V3.Zero, 0); if (u.T > 3) u.Phase = 0; return;
        case Kind.Split: if (u.Phase == 1) { u.Vel(c, dir*7, HomeYaw, V3.Zero, 0); if (d.V.Dot(dir) > 5.5 || u.T > 3) u.Next(); return; } if (u.Phase == 2) { c[4] = u.Rate(400); c[2] = -0.2; if (Math.Abs(u.Rx) > 125) u.Next(); return; } if (u.Phase == 3) { c[2] = -0.35; if (u.T > 0.10) { c[3] = u.Rate(-270); c[4] = u.Rate(-150*d.At.Y.Z*Math.Sign(d.Up.Z)); } if (u.Ry < -130) u.Next(); return; } u.Vel(c, V3.Zero, HomeYaw + back, V3.Zero, 0); if (u.T > 3) u.Phase = 0; return;
        case Kind.Half: if (u.Phase == 1) { u.Vel(c, dir*14, HomeYaw, V3.Zero, 0); if (d.V.Dot(dir) > 12.5 || u.T > 4) u.Next(); return; } if (u.Phase == 2) { u.Round(c, 175); if (u.Ry < -150) u.Next(); return; } if (u.Phase == 3) { c[2] = -0.2; if (u.T > 0.10) c[4] = u.Rate(420); if (Math.Abs(u.Rx) > 128) u.Next(); return; } u.Vel(c, V3.Zero, HomeYaw + back, V3.Zero, 0); if (u.T > 3) u.Phase = 0; return;
      }
    }
  }

  // loop over a gate: through, up and over it, through again
  class Over : Exercise {
    public static double[] Tune = { 155, 65, 369, 126, -2.5, 1, 12.9 };
    readonly Gate g; readonly int index; readonly Turns t = new Turns(); bool once, looped; double since; public Over(Course c, int gate) { index = gate; g = c.Gates[gate]; Lights.Add(new Mark { Kind = MarkKind.Arrow, At = new Pose(g.At*new V3(-6, 0, 0), g.At.R), Size = 4 }); }
    public override void Begin(Practice l, Drone d) { t.Clear(d); once = looped = false; Done = 0; l.Target = index; Lights[0].Next = true; }
    public override bool Fly(Practice l, Drone d, Fc f, V3 before, double dt) {
      l.Target = index; since += dt; bool end = t.Step(d, dt); if (f.Landed) t.Clear(d); if (t.Busy && once && t.Ry < -200 && Math.Abs(t.Rx) < 140 && t.Over && t.Hit == 0) looped = true; if (end) t.Clear(d);
      if (g.Pass(before, d.At.P) == 1) { l.News.Enqueue("gate"); if (once && looped && since < 20) { l.Worst("lost", 0); Done = 1; l.Target = -1; return true; } if (once && since > 1) l.Note("Through, but without the loop. Once more", "", 2.5); once = true; looped = false; since = 0; }
      if (d.Ground < 0.3) looped = false; if (once && since > 20) { once = looped = false; } Done = looped ? 0.75 : once ? 0.4 : 0; Goal = !once ? "Fly through the gate" : !looped ? "Now up and back over the gate, upside down" : "Down, and through the gate once more"; Hint = !once ? "Tilt the cap forward, about 40 km/h is right" : !looped ? "Tilt the cap back and hold it, lift on the way up" : "Level out, then tilt forward and aim"; Cue = !once ? new[] { 0, 0, 0, 0.4, 0, 0 } : !looped ? new[] { 0, 0, 0.4, -0.6, 0, 0 } : new[] { 0, 0, 0.0, 0.4, 0, 0 }; return false;
    }
    public override void Teach(Tutor u, double[] c, double dt) {
      V3 dir = g.At.X; double yaw = Math.Atan2(dir.Y, dir.X); var d = u.D; V3 p = g.At.Inv*d.At.P;
      if (u.Phase == 0) { V3 s = g.At*new V3(-16, 0, 0.6); u.Go(c, p.X > -4 ? g.At*new V3(-16, p.Y > 0 ? 6 : -6, 3.5) : s, yaw, 7); if (u.Quiet(s, yaw)) u.Next(); return; }
      if (u.Phase == 1 || u.Phase == 3) { V3 off = g.At.R*new V3(0, -p.Y, -p.Z); u.Vel(c, dir*(u.Phase == 1 ? Tune[6] : 8) + off*2.4, yaw, V3.Zero, 0); if (u.Phase == 1 && p.X > 0.4) u.Next(); if (u.Phase == 3) { if (!once || !looped) { if (p.X > 0.5) u.Phase = 0; } else if (p.X > -2.5 && (Math.Abs(p.Y) > g.W/2 - 0.5 || Math.Abs(p.Z) > g.H/2 - 0.5) || p.X > 0.5) { u.Phase = 5; u.T = 0; } } return; }
      if (u.Phase == 5) { u.Go(c, g.At*new V3(-9, 0, p.X > -6 ? 4.5 : 0.3), yaw, 7); if (!once) u.Phase = 0; else if (p.X < -7 && Math.Abs(p.Y) < 0.8 && Math.Abs(p.Z) < 0.8 && d.V.Len < 2) { u.Phase = 3; u.T = 0; } return; } // came out beside the gate: back over it and through
      if (u.Phase == 2) { double a = -u.Ry; bool top = a > Tune[3] && a < 235 && p.X > Tune[4]; u.Round(c, top ? Tune[1] : a < 180 ? Tune[0] : Tune[2], top ? Tune[5] : 0); if (a > 312) u.Next(); return; } u.Vel(c, V3.Zero, yaw, V3.Zero, 0);
    }
  }

  // a push tips the drone, the pilot levels it and stops it
  class Gust : Exercise {
    readonly V3 tip; double left, calm, wait, t; readonly double secs = 0.22; public Gust(double roll, double pitch) { tip = new V3(roll, pitch, 0)*(Math.PI/180); }
    public override void Begin(Practice l, Drone d) { left = secs; calm = t = 0; wait = 0.9; Done = 0; foreach (var m in Lights) { m.Fill = 0; m.Next = true; } }
    public override void Placed() { Lights.Add(new Mark { Kind = MarkKind.Box, At = new Pose(On(Home.X, Home.Y, Home.Z), Quat.Identity), Size = 14 }); }
    public override bool Fly(Practice l, Drone d, Fc f, V3 before, double dt) {
      if (wait > 0) { wait -= dt; return false; } if (left > 0) { left -= dt; d.At.R = (d.At.R*Quat.Exp(tip*(dt/secs))).Unit; return false; } t += dt; V3 h = On(Home.X, Home.Y, Home.Z) - d.At.P; double size = Lights[0].Size; bool inside = Math.Abs(h.X) < size && Math.Abs(h.Y) < size && Math.Abs(h.Z) < size;
      bool good = inside && d.Up.Z > 0.978 && Math.Sqrt(d.V.X*d.V.X + d.V.Y*d.V.Y) < 2.2 && !f.Landed; calm = good ? calm + dt : Math.Max(0, calm - dt); Lights[0].Fill = Done = Math.Min(1, calm/1.0); if (!inside) l.Note("Come back into the box", "Tilt towards it, then level again", 0.1); if (calm < 1.0) return false; l.Worst("calm", t - 1.0); return true;
    }
    public override void Teach(Tutor u, double[] c, double dt) { V3 h = On(Home.X, Home.Y, Home.Z); if (wait > 0 || left > 0 || t < 0.12) return; V3 w = h - u.D.At.P; u.Vel(c, w*(w.Len > 3 ? 0.35 : 0.15), HomeYaw, V3.Zero, 0); }
  }

  // tip over and fall along the tower, then catch it
  class Dive : Exercise {
    readonly double high, low; readonly V3 c; double fast, steep, calm; bool fell; string g0, h0; double[] c0; public Dive(double x, double y, double high, double low) { this.high = high; this.low = low; c = On(x, y, 0); for (int i = 0; i < 3; i++) Lights.Add(new Mark { Kind = MarkKind.Ring, At = new Pose(c + V3.UZ*(high - 7 - i*(high - 16)/2.4), Quat.Axis(V3.UY, Math.PI/2)), Size = 3.2 }); }
    public override void Begin(Practice l, Drone d) { fast = steep = calm = 0; fell = false; Done = 0; foreach (var m in Lights) m.Next = true; }
    public override bool Fly(Practice l, Drone d, Fc f, V3 before, double dt) {
      if (g0 == null) { g0 = Goal; h0 = Hint; c0 = Cue; } double h = d.At.P.Z - c.Z, v = -d.V.Z; if (h > high - 4 && !fell) { fast = steep = 0; } fast = Math.Max(fast, v); if (v > 4) steep = Math.Max(steep, -d.At.X.Z); if (v > 8 && steep > 0.6) fell = true; if (d.Touching) { if (fell) l.Note("Too late. Climb and pull up earlier", "Look at the height, begin at half of it", 4); fell = false; }
      Done = Math.Clamp((high - h)/(high - 3), 0, 0.9); bool catchNow = fell && h < 0.55*high; Goal = catchNow ? "Catch it: nose up, then throttle" : fell ? "Let it fall along the tower" : g0; Hint = catchNow ? "Tilt back until level, then lift the cap" : fell ? "Keep the cap pushed down a little" : h0; Cue = catchNow ? new[] { 0, 0, 0.7, -0.6, 0, 0 } : fell ? new[] { 0, 0, -0.4, 0, 0, 0 } : c0;
      if (!fell && h < high*0.4 && !l.Noted) { l.Note("Too gentle. Climb to " + high.ToString("0", CultureInfo.InvariantCulture) + " m and tip further", "Lift the cap, then tilt forward all the way", 0.1); return false; } calm = fell && d.Up.Z > 0.85 && d.V.Len < 4 && !f.Landed ? calm + dt : 0; if (calm < 0.7) return false; double dx = d.At.P.X - c.X, dy = d.At.P.Y - c.Y;
      if (h > low) { fell = false; l.Note("Caught too early, let it fall further", "Climb and tip over once more", 4); return false; } l.Worst("catch", h); l.Worst("aside", Math.Sqrt(dx*dx + dy*dy)); return true;
    }
    public override void Teach(Tutor u, double[] k, double dt) {
      var d = u.D; double h = d.At.P.Z - c.Z, v = -d.V.Z, turn = Math.Min(270, u.F.MaxRate*0.9); if (u.Phase == 0) { u.Go(k, c + V3.UZ*high, HomeYaw, 6); if (u.Quiet(c + V3.UZ*high, HomeYaw)) u.Next(); return; }
      if (u.Phase == 1) { u.Pose(k, Quat.Axis(V3.UZ, HomeYaw)*Quat.Axis(V3.UY, 1.36), 250); k[2] = u.T < 0.4 ? -0.5 : -0.85; if (h - 2 < v*v/(2*30) + v*(0.16 + 60/turn + (u.F.Hold ? 0.45 : 0)) + 1.5) u.Next(); return; } if (u.Phase == 2) { u.Pose(k, Quat.Axis(V3.UZ, HomeYaw), turn); k[2] = -0.5; if (d.At.X.Z > -0.45 || u.T > 2) u.Next(); return; }
      V3 w = c + V3.UZ*4.5 - d.At.P; u.Vel(k, w*0.8, HomeYaw, V3.Zero, 0); if (v > 3 && d.Up.Z > 0.5) u.Push(k, Spec.Mass/4*(Spec.G + Math.Min(35, v*v/(2*Math.Max(1, h - 4))))/d.Up.Z); if (u.T > 5) u.Phase = 0;
    }
  }

  // sink down: with Feel it has to shake in its own wash, otherwise the height is only a way down
  class Sink : Exercise {
    readonly double sec; double shake; public Sink(double sec) { this.sec = sec; } public override void Begin(Practice l, Drone d) { shake = 0; Done = 0; }
    public override bool Fly(Practice l, Drone d, Fc f, V3 before, double dt) { if (d.Ground < 5) { l.Note("Too low for this, climb again", "Lift the cap", 0.3); return false; } shake += dt*(d.Dirty > 0.25 ? 1 : -d.V.Z > 4.5 ? 0.5 : 0); /* in strong wind it does not shake, the wash is blown away; sinking fast for twice as long counts as well */ Done = Math.Min(1, shake/sec); return Done >= 1; }
    public override void Teach(Tutor u, double[] c, double dt) { if (u.Phase == 1) { u.Go(c, On(Home.X, Home.Y, Home.Z), HomeYaw, 8); if (u.Quiet(On(Home.X, Home.Y, Home.Z), HomeYaw)) u.Phase = 0; return; } if (u.D.Ground < 8) u.Next(); u.Vel(c, new V3(0, 0, -5.5), HomeYaw, V3.Zero, 0); }
  }

  // thrown into the air in some attitude
  class Throw : Exercise {
    readonly Quat how; readonly V3 speed; double z0, calm, t; bool flying; public Throw(double roll, double pitch, double vx, double vy, double vz) { how = Quat.Rpy(roll, pitch, 0); speed = new V3(vx, vy, vz); }
    public override void Begin(Practice l, Drone d) { Done = calm = t = 0; flying = false; if (d == null || l.Stage != Stage.Fly) return; l.Stage = Stage.Count; l.Count = 3; l.News.Enqueue("count"); }
    public override bool Fly(Practice l, Drone d, Fc f, V3 before, double dt) {
      if (l.Stage == Stage.Count || !flying) { V3 p = On(Home.X, Home.Y, Home.Z); d.At = new Pose(p, Quat.Axis(V3.UZ, HomeYaw)*how); d.V = d.Om = V3.Zero; if (l.Stage == Stage.Count) return false; flying = true; d.V = Quat.Axis(V3.UZ, HomeYaw)*speed; z0 = p.Z; }
      t += dt; bool good = d.Up.Z > 0.92 && d.V.Len < 3.5 && !d.Touching && !f.Landed; calm = good ? calm + dt : Math.Max(0, calm - 2*dt); Done = Math.Min(1, calm/0.8); if (d.Up.Z > 0.6 && d.V.Z > -1) { } l.Worst("lost", z0 - d.At.P.Z); return calm >= 0.8;
    }
    public override void Teach(Tutor u, double[] c, double dt) { if (u.Phase == 0) u.Next(); if (u.T < 0.12) return; u.Vel(c, V3.Zero, Fc.Yaw(u.D.At.R), V3.Zero, 0); if (u.D.Up.Z < 0.3) c[2] = -0.6; }
  }
}
