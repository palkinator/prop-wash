// The lessons in the city and the two exercises that only they need: the dive between the towers and the way down the lift shaft. All numbers belong to the houses in City.cs; heights of rings are above the street, over the canal above the water.
namespace Wash {
  using System; using System.Collections.Generic; using Wash.Lessons;

  public static partial class School {
    static void Streets() {
      group = "City"; where = Where.City; mode = Mode.Angle; const double E = 0, N = Math.PI/2, W = Math.PI;
      Add("street", "Down the street", "Fly along the middle of the street like a car: low, at one height and at an even speed. Stop before the crossing. Lamps and parked cars stand at both sides.", p => p.Timed(26, 50).Rate("band", 0.5, 4, "{0:0.0} s too high or too low", "less than {0:0.0} s too high or too low").Rate("out", 1, 3, "{0:0} times out of the box", "out of the box at most {0:0} times").Add(
        new Way(2.0, (-24, -40, 2.4, 0), (-10, -40, 2.4, 0), (2, -40, 2.4, 0)) { Pace = 7 }.Between(0.8, 4.2).From(-38, -40, 2.4).Say("Fly along the street, low and even", "Slide the cap forward and hold it there", fwd: 0.35), new Stay(15, -40, 3.2, 3, 1.2) { Pace = 7 }.From(0, -40, 2.4).Say("Stop in the box before the crossing", "Let the cap go early, the drone brakes itself", fwd: 0.2),
        new Way(2.0, (42, -40, 2.4, 0), (58, -40, 2.4, 0), (74, -40, 2.4, 0)) { Pace = 12 }.Between(0.8, 4.2).From(15, -40, 2.4).Say("Over the crossing and on, faster now", "Slide the cap further forward and hold it", fwd: 0.6), new Stay(92, -40, 3.2, 3, 1.2) { Pace = 12 }.From(72, -40, 2.4).Say("Stop before the next crossing", "Let the cap go earlier than before", fwd: 0.2)), -38, -40, 2.4);
      Add("roof", "Land on the roof", "Climb beside a house until you look down on its roof, fly over it and land in the middle. The second roof is the landing place on top of the glass tower, 80 metres up.", p => p.Timed(60, 110).Rate("spot", 1.0, 2.0, "{0:0.0} m from the middle of the spot", "within {0:0.0} m of the middle").Rate("fall", 1.3, 2.5, "touched down with {0:0.0} m/s", "touch down below {0:0.0} m/s").Add(
        new Stay(173, -36, 12.5, 2.5, 0.8).Say("Climb into the box beside the house", "Lift the cap and keep your distance", lift: 0.3), new Land(173, -17, 2.5, 9).From(173, -36, 12.5, N).Say("Fly over the roof and land on the spot", "Stop above it, push the cap down gently", fwd: 0.2, lift: -0.2),
        new Stay(155, -18, 84, 2.5, 0.8).From(164, -17, 11.5, W).Say("Up along the glass tower into the box", "Lift the cap, look at the height", lift: 0.4), new Land(138, -18, 2.5, 80).From(155, -18, 84, W).Say("Land on top of the tower", "Stop above it, push the cap down gently", fwd: 0.2, lift: -0.2)), 173, -40, 2.4, N);
      Add("park", "In the car park", "Slow and exact: in through an opening 1.7 metres high, up the ramp to the next floor, and out on the same side. Between two floors every small move of the lift counts.", p => p.Timed(32, 60).Rate("touch", 0, 2, "touched {0:0} times", "{0:'touch at most '0' times';;'touch nothing'}").Add(
        new Way(0.8, (-107.9, 72.1, 4.72, 0)) { Pace = 3.5 }.Open(7, 1.7).From(-118, 72.1, 4.72).Say("In through the opening, first floor", "Get the height right first, then slide slowly", fwd: 0.2), new Way(0.9, (-94, 72.1, 4.3, 0), (-85, 80, 5.9, 90)) { Pace = 3.2 }.Open(3, 1.9).From(-104, 72.1, 4.5).Say("Turn left and fly up the ramp", "Twist left, lift a little on the ramp", fwd: 0.15, lift: 0.1, twist: -0.4),
        new Way(0.8, (-94, 87.9, 7.55, 180), (-107.9, 87.9, 7.72, 180)) { Pace = 3.2 }.Open(7, 1.7).From(-85, 82, 6.2, N).Say("Left again, and out through the opening", "Twist left, then slide slowly forward", fwd: 0.2, twist: -0.4)), -118, 72.1, 4.72);

      mode = Mode.Acro;
      Add("corner", "Round the corner", "Four street corners, left and right. Lean the cap to the inside just before the corner, tilt it back to pull the drone round, and level out when you look along the next street.", p => p.Timed(48, 85).Rate("miss", 0, 2, "{0:0} rings missed", "at most {0:0} missed").Rate("touch", 0, 2, "touched {0:0} times", "{0:'touch at most '0' times';;'touch nothing'}").Add(
        new Way(2.6, (-70, -40, 3.4, 0), (-53, -37, 3.4, 45), (-50, -14, 3.4, 90), (-50, 14, 3.4, 90), (-47, 37, 3.4, 45), (-26, 40, 3.4, 0), (4, 40, 3.4, 0), (27, 37, 3.4, -45), (30, 14, 3.4, -90), (30, -14, 3.4, -90), (33, -37, 3.4, -45), (54, -40, 3.4, 0)) { Pace = 9 }.Say("Follow the rings round the corners", "Lean to the inside, tilt back to come round, level out", tilt: -0.3, lean: 0.4)), -92, -40, 3.4);
      Add("arches", "Through the arches", "Four narrow arches in one straight line, then the open doors of the market hall. Keep the height exactly and look at the far end, not at the walls. Small moves only.", p => p.Timed(48, 85).Rate("touch", 0, 2, "touched {0:0} times", "{0:'touch at most '0' times';;'touch nothing'}").Add(
        new Way(1.7, (-182, 0, 2.2, 0), (-136, 0, 2.2, 0), (-104, 0, 2.2, 0), (-66, 0, 2.2, 0)) { Pace = 8 }.Open(4.4, 4.3, "arch").Say("Straight through the four arches", "Tiny moves: tilt for speed, lean to stay in line", tilt: 0.2, lean: 0.1), new Way(2.4, (42.2, 0, 3.0, 0), (97.8, 0, 3.0, 0)) { Pace = 11 }.Open(9, 5.7, "door").From(-54, 0, 2.2).Say("Over the square and through the market hall", "Tilt forward a little more, keep the height", tilt: 0.3),
        new Stay(112, 0, 3.6, 3.4, 0.8) { Pace = 9 }.From(100, 0, 2.6).Say("Stop in the street behind the hall", "Tilt back past level, wait, then level it", tilt: -0.3)), -196.5, 0, 2.2);
      Add("canal", "Under the bridges", "Down on the canal, below the street and low over the water, under four bridges. In the water the drone is lost, so keep one height and correct it early, a little at a time.", p => p.Timed(35, 65).Rate("band", 1, 5, "{0:0.0} s too high or too low", "less than {0:0.0} s too high or too low").Rate("touch", 0, 2, "touched {0:0} times", "{0:'touch at most '0' times';;'touch nothing'}").Add(
        new Way(1.3, (-50, -110, 1.7, 0), (-10, -110, 1.7, 0), (30, -110, 1.7, 0), (110, -110, 1.7, 0)) { Pace = 10 }.Open(14, 2.8, "bridge").Between(0.4, 3.2).Say("Low over the water, under the four bridges", "Tilt forward, small moves of the lift", tilt: 0.25, lift: 0.1), new Stay(134, -110, 2.2, 1.9, 0.8) { Pace = 8 }.From(122, -110, 1.7).Say("Stop over the water behind the last bridge", "Tilt back past level, wait, then level it", tilt: -0.3)), -88, -110, 1.7);
      Add("shaft", "Down the shaft", "Down through the lift shaft of a building site, 5 metres wide. Sink slowly: faster than 4 m/s the drone falls into its own wind and shakes. The view from behind (button 2 or C) shows the walls best.", p => p.Timed(32, 60).Rate("dirty", 0.4, 2.5, "{0:0.0} s of shaking", "less than {0:0.0} s of shaking").Rate("touch", 0, 2, "touched {0:0} times", "{0:'touch at most '0' times';;'touch nothing'}").Add(
        new Stay(66, 69, 28.6, 1.8, 1.0) { Yaw = W, Pace = 4 }.Say("Hover in the box above the shaft", "Tilt and lean a little, level at once", tilt: 0.2, lean: 0.1), new Down(66, 69, 4.6, 1.9, 24.4, 17.4, 10.4, 3.4).From(66, 69, 28.6, W).Say("Sink slowly through the shaft", "Push the cap down a little, keep level", lift: -0.15),
        new Way(1.2, (60, 72.6, 1.7, 145), (50, 74.7, 1.7, 180)) { Pace = 4 }.From(66, 69, 1.7, W).Say("At the bottom: out between the pillars", "Turn right a little, tilt forward gently", tilt: 0.15, twist: 0.3)), 72, 69, 28.6, W);
      Add("tower", "Down the tower", "Fall between the glass towers, nose first: tilt the cap forward until you look down at the street. At 30 metres tilt it back until level, lift it, and fly out along the street. Early is just right.", p => p.Rate("catch", 10, 17, "still falling at {0:0.0} m", "end the fall below {0:0} m").Rate("touch", 0, 2, "touched {0:0} times", "{0:'touch at most '0' times';;'touch nothing'}").Timed(20, 45).Add(
        new Plunge(147, 0, 76, E, 32, 4.6, 4).Say("Tip over the edge and fall nose down", "Tilt forward until you see the street", lift: -0.3, tilt: 0.7), new Stay(198, 0, 5.2, 4, 0.8) { Pace = 9 }.From(184, 0, 4).Say("Stop in the street behind the houses", "Tilt back past level, wait, then level it", tilt: -0.3)), 147, 0, 76, E);
    }
  }
}
namespace Wash.Lessons {
  using System; using System.Collections.Generic; using System.Globalization;

  // tip over at the top of a wall, fall, and leave through a ring just above the street, a run in front of the wall
  class Plunge : Exercise {
    readonly double high, floor, up; readonly V3 top, dir; readonly Gate end; double fast, steep, caught; bool fell, now; string g0, h0; double[] c0;
    public Plunge(double x, double y, double high, double yaw, double run, double up, double radius) {
      this.high = high; this.up = up; top = On(x, y, high); floor = top.Z - high; dir = new V3(Math.Cos(yaw), Math.Sin(yaw), 0); end = new Gate { At = new Pose(new V3(top.X, top.Y, floor + up) + dir*run, Quat.Axis(V3.UZ, yaw)), W = 2*radius, H = 2*radius, Round = true, Look = Look.Open };
      Lights.Add(new Mark { Kind = MarkKind.Ring, At = end.At, Size = radius }); foreach (var (a, z, deg) in new[] { (2.5, 60.0, 85.0), (6.0, 42.0, 80.0), (10.5, 24.0, 70.0) }) Lights.Add(new Mark { Kind = MarkKind.Ring, At = new Pose(top + dir*a + V3.UZ*(z - high), Quat.Axis(V3.UZ, yaw)*Quat.Axis(V3.UY, deg*Math.PI/180)), Size = 3 }); // where a good dive leads through, nobody has to hit them
    }
    public override void Begin(Practice l, Drone d) { fast = steep = 0; caught = high; fell = now = false; Done = 0; foreach (var m in Lights) m.Next = m == Lights[0]; }
    public override bool Fly(Practice l, Drone d, Fc f, V3 before, double dt) {
      if (g0 == null) { g0 = Goal; h0 = Hint; c0 = Cue; } double h = d.At.P.Z - floor, v = -d.V.Z; if (h > high - 6 && v < 3) fell = false; if (!fell && v < 1) fast = steep = 0; fast = Math.Max(fast, v); if (v > 4) steep = Math.Max(steep, -d.At.X.Z); if (fast > 11 && steep > 0.6) fell = true; if (v > 5) caught = h;
      Done = Math.Clamp((high - h)/high, 0, 0.9); now = fell && (now || h < Math.Max(12, 4 + v*v/40 + v*0.35) + 4); Goal = now ? "Pull out along the street, through the ring" : fell ? "Let it fall along the glass" : g0; Hint = now ? "Tilt back until level and lift the cap" : fell ? "Keep the cap pushed down a little" : h0; Cue = now ? new[] { 0, 0, 0.7, -0.6, 0, 0 } : fell ? new[] { 0, 0, -0.4, 0, 0, 0 } : c0;
      if (d.Touching && fell && h < 1) { fell = false; fast = steep = 0; l.Note("Too late. Climb and pull up earlier", "Look at the height: begin at 30 metres", 4); }
      int s = end.Pass(before, d.At.P); if (s == 1 && fell) { l.News.Enqueue("gate"); l.Worst("catch", caught); Done = 1; return true; } if (s == 1 || !fell && h < high*0.45 && !l.Noted) { l.Note("Too gentle. Climb to " + high.ToString("0", CultureInfo.InvariantCulture) + " m and tip over further", "Lift the cap, then tilt forward all the way", 1); return false; }
      if (fell && (end.At.Inv*d.At.P).X > 1) { fell = false; l.Note("Not through the ring. Climb and dive once more", "Lift the cap, back to the top of the towers", 4); } return false;
    }
    public override void Teach(Tutor u, double[] k, double dt) {
      var d = u.D; double h = d.At.P.Z - floor, v = -d.V.Z, turn = Math.Min(300, u.F.MaxRate*0.9); if (u.Phase == 0) { u.Go(k, top, HomeYaw, 7); if (u.Quiet(top, HomeYaw)) u.Next(); return; }
      if (u.Phase == 1) { double y = end.At.Y.Dot(d.At.P - top), push = -y*0.8 - end.At.Y.Dot(d.V)*1.2, aside = Math.Abs(push) < 0.8 ? 0 : Math.Clamp(Math.Atan2(push, 4), -1, 1), back = Math.Clamp((d.V.Dot(dir) - 5)*0.12, 0, 0.6); /* wind: turn the belly against it */ u.Pose(k, Quat.Axis(V3.UZ, HomeYaw + aside)*Quat.Axis(V3.UY, 1.40 + back), 250); k[2] = u.T < 0.4 ? -0.5 : -0.8 + 0.5*Math.Max(Math.Abs(aside), back); if (h - up - 1 < v*v/(2*26) + v*(0.16 + 45/turn + (u.F.Hold ? 0.2 : 0))) u.Next(); return; }
      // pull out: as much lift as the height that is left asks for, and forward along the street; then level through the ring
      V3 p = end.At.Inv*d.At.P; if (p.X > 0.5 || !fell && h < 12) { u.Vel(k, V3.Zero, HomeYaw, V3.Zero, 0); if (p.X > 0.5 && u.T > 4 || !fell) u.Phase = 0; return; }
      double ahead = d.V.Dot(dir), side = d.V.Dot(end.At.Y); V3 want = dir*Math.Clamp((11 - ahead)*2, -6, 9) + end.At.Y*Math.Clamp(-side*2 - p.Y*1.5, -5, 5) + V3.UZ*(Spec.G + (v > 2.5 ? Math.Clamp(v*v/(2*Math.Max(1.5, h - up)), 0, 45) : Math.Clamp((up - h)*2 + v*2.6, -5, 8)));
      u.Pose(k, Quat.LookZ(want, dir), turn); u.Push(k, Math.Max(0, want.Dot(d.Up))*Spec.Mass/4);
    }
  }

  // sink through openings that lie one below the other, without getting into the own wash
  class Down : Exercise {
    readonly List<Gate> gates = new List<Gate>(); readonly V3 axis; readonly double half; int i;
    public Down(double x, double y, double wide, double radius, params double[] z) { axis = new V3(x, y, 0); half = wide/2; foreach (double h in z) { var at = new Pose(new V3(x, y, h), Quat.Axis(V3.UY, Math.PI/2)); gates.Add(new Gate { At = at, W = wide, H = wide, Look = Look.Open }); Lights.Add(new Mark { Kind = MarkKind.Ring, At = at, Size = radius }); } }
    public override void Begin(Practice l, Drone d) { if (d == null || l.Now != this || i >= gates.Count) i = 0; Show(l); }
    void Show(Practice l) { Done = i/(double)gates.Count; for (int k = 0; k < Lights.Count; k++) Lights[k].Next = k == i; }
    public override bool Fly(Practice l, Drone d, Fc f, V3 before, double dt) {
      if (d.Dirty > 0.3) { l.Tally("dirty", dt); if (!l.Noted) l.Note("Too fast, it shakes in its own wind", "Lift the cap until it is calm again", 0.6); } if (gates[i].Pass(before, d.At.P) == 1) { l.News.Enqueue("gate"); l.Marks.Remove(Lights[i]); Home = new V3(axis.X, axis.Y, Math.Max(1.5, gates[i].At.P.Z - 1.4 - Floor(axis.X, axis.Y))); i++; if (i == gates.Count) { Done = 1; return true; } Show(l); return false; }
      V3 p = d.At.P - axis; if (d.At.P.Z < gates[i].At.P.Z - 0.5 && !l.Noted) l.Note("You left the shaft. Climb back over it", "Lift the cap", 0.5); return false;
    }
    public override void Teach(Tutor u, double[] c, double dt) {
      V3 p = d0(u), over = new V3(axis.X, axis.Y, Math.Max(u.D.At.P.Z, gates[i].At.P.Z + 1)); double off = Math.Sqrt(p.X*p.X + p.Y*p.Y); if (off > half - 0.7 || u.D.At.P.Z < gates[i].At.P.Z) { u.Go(c, over, HomeYaw, 3); return; }
      u.Vel(c, new V3(-p.X*1.3, -p.Y*1.3, off < 0.9 ? -3.1 : -0.5), HomeYaw, V3.Zero, 0);
    }
    V3 d0(Tutor u) { return u.D.At.P - axis; }
  }
}
