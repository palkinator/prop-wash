// Cars, vans, buses and trucks in the streets and the train on the viaduct. They drive on the right along the streets SX and CY (not along y = 120, where the piers stand); at a crossing only one of the four directions moves at a time, which the traffic lights show, so nobody can meet anybody there.
// Every step all of them move on by exact steps; thinking (whom to follow, brake, may I go) is done by one of them per step, so each does it 50 times a second. The course of things depends only on the number of steps since the start.
namespace Wash {
  using System; using System.Collections.Generic;

  public partial class City {
    class Driver {
      public Mover M; public double Half, Off, Fast, Slow, Gas, V, A;       // half length; distance from the middle of the street; speed on the straight and in a bend; how strongly it speeds up; now: speed, acceleration
      public int I, J, D, To; public double Len, Rest, Begin, Bow;          // drives in direction D (0 east, 1 north, 2 west, 3 south) towards the crossing I, J and then in direction To; length of this street, what is left to the middle of the crossing; where the bend begins, its length
      public bool Arc, Go; public double U, Yaw; public V3 P; public int Held = -1; public double Halt = double.NaN, Stay; public Random R; public Quat Q; // in the bend: how far, direction, place. Go: may cross. Held: crossing it still occupies. Halt: bus stop, Stay: seconds left there
      public double Left { get { return Half > 3.5 ? BendLong : BendOut; } }
      public double E { get { return Arc ? Begin - U : Rest; } }            // way to the crossing, goes on below zero in the bend
    }
    readonly List<Driver> drivers = new List<Driver>(); readonly List<Mover> coaches = new List<Mover>(); long ticks; double today, trainNext, trainX; int trainWay; bool onTrack;
    readonly int[] owner = new int[24]; readonly double[] since = new double[24], asked = new double[96]; readonly double[] amber = new double[24];
    const double BendIn = 8.5, BendOut = 11, BendLong = 8.8, Ramp = 0.3, Brake = 2.2, TrainV = 15, TrainEnd = 332; static readonly double unit = UnitBend(); static readonly V3[] dirs = { V3.UX, V3.UY, -V3.UX, -V3.UY }; // bends: straight pieces cut off at the corner to the right, to the left, and to the left for bus and truck, which turn late, or their tail would swing into the parked cars; the curvature grows and falls over 30 % of the length each
    static double Curve(double t) { return (t < Ramp ? t/Ramp : t > 1 - Ramp ? (1 - t)/Ramp : 1)*Math.PI/2/(1 - Ramp); } // of a quarter turn of length 1
    static double UnitBend() { double a = 0, x = 0; const int n = 4000; for (int i = 0; i < n; i++) { double k = Curve((i + 0.5)/n)/n; x += Math.Cos(a + k/2)/n; a += k; } return x; } // how far a bend of length 1 reaches along the first street

    // 0 red, 1 green, 2 amber, 3 amber blinking (no traffic); n as in the Look of the fitting "light"
    public int Lamp(int k) { return !Traffic || drivers.Count == 0 ? 12 : owner[k] | (amber[k] > 0 ? today - amber[k] > 2.2 ? 0 : 8 : 4); } public byte[] Shown; // for a film: which direction of crossing k moves and, four times that, its colour. Shown: the lights of a film instead of the real ones
    public int Signal(int n) { if (Shown != null) { int v = Shown[n >> 2]; return v >> 2 == 3 ? 3 : (v & 3) == (n & 3) ? v >> 2 : 0; } if (!Traffic || drivers.Count == 0) return 3; int k = n >> 2, d = n & 3; return owner[k] != d ? 0 : amber[k] > 0 && today - amber[k] > 2.2 ? 0 : amber[k] > 0 ? 2 : 1; }

    protected override void Park() { foreach (var d in drivers) Movers.Remove(d.M); foreach (var m in coaches) Movers.Remove(m); drivers.Clear(); coaches.Clear(); onTrack = false; }

    static double Street_(int d, int i, int j) { return d%2 == 0 ? Math.Abs(SX[i] - SX[i - (d == 0 ? 1 : -1)]) : Math.Abs(CY[j] - CY[j - (d == 1 ? 1 : -1)]); } // length of the street that leads in direction d to this crossing
    static bool Inside(int i, int j) { return i >= 0 && i < 6 && j >= 0 && j < 4; } static int NextI(int i, int d) { return i + (d == 0 ? 1 : d == 2 ? -1 : 0); } static int NextJ(int j, int d) { return j + (d == 1 ? 1 : d == 3 ? -1 : 0); }
    void Set_(Driver c, int i, int j, int d, double done) { // begins a new street; done: how far it has already come from the last crossing
      c.I = i; c.J = j; c.D = d; c.Len = Street_(d, i, j); c.Rest = c.Len - done; c.Arc = false; c.Go = false; c.Yaw = d*Math.PI/2; c.Q = Quat.Axis(V3.UZ, c.Yaw); bool wide = c.Half > 3.5; double best = -1; c.To = d; // long ones turn only to the left, to the right they would cut the corner
      for (int k = -1; k <= 1; k++) { int t = (d + k + 4)%4, a = NextI(i, t), b = NextJ(j, t); if (k < 0 && wide || !Inside(a, b)) continue; bool edge = t%2 == 0 ? j == 0 || j == 3 : i == 0 || i == 5; double w = c.R.NextDouble()*(k == 0 ? 1.5 : 1)*(edge ? 0.45 : 1); if (w > best) { best = w; c.To = t; } }
      if (c.To != d) { bool right = c.To == (d + 3)%4; double cut = right ? BendIn : c.Left; c.Begin = right ? cut + c.Off : cut - c.Off; c.Bow = cut/unit; } else { c.Begin = 0; c.Bow = 0; }
      c.Halt = double.NaN; if (c.M.Kind == "bus") foreach (var f in Fittings) if (f.Kind == "shelter") { V3 n = new V3(SX[i], CY[j], 0), q = n - f.At.P; double along = q.Dot(dirs[d]), side = q.Dot(dirs[d].Cross(V3.UZ)); if (side < 0 && side > -8 && along > 20 && along < c.Rest - 12) { c.Halt = along; c.Stay = 7; } }
    }
    void Begin_() {
      ticks = 0; today = 0; trainNext = 18; trainWay = 1; for (int i = 0; i < 24; i++) { owner[i] = i%2; since[i] = -99; amber[i] = 0; } Array.Fill(asked, -9); var dice = new Random(12); var lanes = new List<(int, int, int)>(); for (int i = 0; i < 6; i++) for (int j = 0; j < 4; j++) for (int d = 0; d < 4; d++) if (Inside(NextI(i, d + 2 & 3), NextJ(j, d + 2 & 3)) && (d%2 == 0 ? j > 0 && j < 3 : i > 0 && i < 5)) lanes.Add((i, j, d)); // everybody begins alone in a street of the inner part
      string[] kinds = { "bus", "truck", "bus", "truck", "van", "car", "car", "van", "car", "car", "car", "van", "car", "car", "car", "car", "car", "car" }; for (int n = 0; n < kinds.Length; n++) {
        string k = kinds[n]; var c = new Driver { M = Vehicles.Make(k, 100 + n*37), Half = k == "car" ? 2.15 : k == "van" ? 2.8 : k == "truck" ? 4.1 : 5.9, Off = k == "bus" || k == "truck" ? 1.4 : 1.7, R = new Random(400 + n) }; /* the wide ones keep further from the parked cars */ double r = c.R.NextDouble(); c.Fast = k == "car" ? 11.2 + 2.6*r : k == "van" ? 11.5 : k == "truck" ? 10 : 9.5; c.Slow = k == "car" ? 4.4 : k == "van" ? 4 : 3.4; c.Gas = k == "car" ? 1.9 : k == "van" ? 1.6 : 1.0;
        int at = dice.Next(lanes.Count); var l = lanes[at]; while (c.Half > 3.5 && l.Item1%5 == 0) { at = dice.Next(lanes.Count); l = lanes[at]; } lanes.RemoveAt(at); Set_(c, l.Item1, l.Item2, l.Item3, 0); c.Rest = 34 + (c.Len - 60)*c.R.NextDouble(); if (c.Rest < c.Halt) c.Halt = double.NaN; c.V = c.Fast*0.8; Place_(c, 0); drivers.Add(c); Movers.Add(c.M); }
    }
    static void Place_(Driver c, double turn) { var m = c.M; if (!c.Arc) { V3 f = dirs[c.D]; m.At = new Pose(new V3(SX[c.I] - f.X*c.Rest + f.Y*c.Off, CY[c.J] - f.Y*c.Rest - f.X*c.Off, 0), c.Q); m.V = f*c.V; m.Turn = 0; m.Steer = 0; } }

    protected override void Drive(double dt) {
      if (drivers.Count == 0) Begin_(); today += dt; int think = (int)(ticks++%20); if (think < drivers.Count) Think(drivers[think]);
      for (int i = 0; i < drivers.Count; i++) { var c = drivers[i]; double v = c.V + c.A*dt; if (v < 0) v = 0; c.V = v; double way = v*dt; var m = c.M; m.Roll += way;
        if (!c.Arc) { c.Rest -= way; V3 f = dirs[c.D]; m.At.P = new V3(SX[c.I] - f.X*c.Rest + f.Y*c.Off, CY[c.J] - f.Y*c.Rest - f.X*c.Off, 0); m.V = f*v;
          if (c.To != c.D) { if (c.Rest <= c.Begin) { c.Arc = true; c.U = c.Begin - c.Rest; c.P = m.At.P; } } else if (c.Rest <= 0) { double over = -c.Rest; c.Held = c.I*4 + c.J; Set_(c, NextI(c.I, c.D), NextJ(c.J, c.D), c.D, over); }
        } else {
          double s = c.To == (c.D + 1)%4 ? 1 : -1, k = s*Curve(Math.Min(1, (c.U + way/2)/c.Bow))/c.Bow, mid = c.Yaw + k*way/2; V3 f = new V3(Math.Cos(mid), Math.Sin(mid), 0); c.U += way; c.Yaw += k*way; c.P += f*way;
          if (c.U < c.Bow) { m.At = new Pose(c.P, Quat.Axis(V3.UZ, c.Yaw)); m.V = f*v; m.Turn = k*v; m.Steer = Math.Atan(k*c.Half*1.25); }
          else { double done = (s < 0 ? BendIn + c.Off : c.Left - c.Off) + c.U - c.Bow; c.Held = c.I*4 + c.J; Set_(c, NextI(c.I, c.To), NextJ(c.J, c.To), c.To, done); Place_(c, 0); } } }
      Rail(dt);
    }

    void Think(Driver c) {
      double e = c.E, want = c.Arc ? c.Slow : c.Fast; if (c.Held >= 0 && c.Len - c.Rest - c.Half > 6.5 && !c.Arc) c.Held = -1;
      if (c.To != c.D && !c.Arc) want = Math.Min(want, Math.Sqrt(c.Slow*c.Slow + 2*1.7*Math.Max(0, e - c.Begin - 0.5)));
      double to = c.To == c.D ? e : e - c.Begin + c.Bow, from = c.To == c.D ? 0 : c.To == (c.D + 3)%4 ? BendIn + c.Off : c.Left - c.Off; int ni = NextI(c.I, c.To), nj = NextJ(c.J, c.To); bool room = true; // to: way to the point where the next street begins for it, 'from' metres behind the crossing
      foreach (var o in drivers) { if (o == c) continue; double gap; if (o.I == c.I && o.J == c.J && o.D == c.D) { double oe = o.E; if (oe >= e) continue; gap = e - oe; } else if (o.I == ni && o.J == nj && o.D == c.To && !o.Arc) { double past = o.Len - o.Rest; gap = to + past - from; if (o.V < 5 && past - o.Half < 12 + 2*c.Half) room = false; } else continue; Follow(gap - c.Half - o.Half, o.V, ref want); }
      if (Movers.Count > drivers.Count + coaches.Count) foreach (var m in Movers) if (m.At.P.Z < 3 && !Own(m)) { V3 q = c.M.At.Inv*m.At.P; if (q.X > 0 && q.X < 45 && Math.Abs(q.Y) < 2.3 + Math.Abs(q.X)*0.02) Follow(q.X - c.Half - Math.Min(m.Reach, 6), Math.Max(0, m.V.Dot(c.M.At.X)), ref want); } // a vehicle that belongs to a game
      if (!c.Arc && !c.Go) { double line = e - c.Half - StopLine; if (line < c.V*c.V/(2*Brake) + 8) { if (line > -1 || c.V < 0.1) c.Go = Ask(c, room); else c.Go = true; } if (!c.Go) want = Math.Min(want, Math.Sqrt(2*Brake*Math.Max(0, line - 0.4))); }
      if (c.Halt < c.Rest + 0.01 && !c.Arc) { double way = c.Rest - c.Halt; want = Math.Min(want, Math.Sqrt(2*1.3*Math.Max(0, way - 0.1))); if (way < 0.6 && c.V < 0.15) { want = 0; c.Stay -= 0.02; if (c.Stay < 0) c.Halt = double.NaN; } }
      c.A = Math.Clamp((want - c.V)*4, -4.5, c.Gas); if (want < 0.05 && c.V < 0.015) { c.V = 0; c.A = 0; }
    }
    bool Own(Mover m) { foreach (var d in drivers) if (d.M == m) return true; return coaches.Contains(m); }
    static void Follow(double gap, double v, ref double want) { if (gap > 60) return; double w = Math.Sqrt(v*v*0.85 + 2*Brake*Math.Max(0, gap - 2.4)); if (w < want) want = w; } // so that it still stops 2.4 m behind if the other one brakes
    bool Ask(Driver c, bool room) { // may it cross: only if nobody of another direction is on the crossing or allowed to go there, and not for ever if others wait
      int k = c.I*4 + c.J, d = c.D; bool busy = false, mine = owner[k] == d, wait = false; foreach (var o in drivers) if (o != c && (o.Held == k || o.Go && o.I == c.I && o.J == c.J) && !(o.D == d && o.Held != k && mine) && !(o.Held == k && mine && Same(o, c))) busy = true;
      for (int q = 0; q < 4; q++) if (q != d && today - asked[k*4 + q] < 0.05) wait = true; if (room && !busy && (!mine || !wait || today - since[k] < 7)) { if (!mine) { owner[k] = d; since[k] = today; amber[k] = 0; } else if (!wait) amber[k] = 0; return true; }
      asked[k*4 + d] = today; if (mine) { if (wait && amber[k] == 0) amber[k] = today; if (!wait) since[k] = today; } else if (amber[k] == 0 && today - since[k] > 5) amber[k] = today; return false;
    }
    static bool Same(Driver gone, Driver c) { return gone.D == c.To; } // it drives ahead in the street this one is going to: following is enough

    void Rail(double dt) { // three coaches, once to the east, once to the west
      if (!onTrack) { if (today < trainNext) return; if (coaches.Count == 0) for (int i = 0; i < 3; i++) coaches.Add(Vehicles.Make("coach", i)); onTrack = true; trainX = -TrainEnd - 45; for (int i = 0; i < 3; i++) { var m = coaches[i]; m.V = V3.UX*(trainWay*TrainV); m.At.R = Quat.Axis(V3.UZ, trainWay > 0 ? 0 : Math.PI); m.Look = i == 0 ? 0 : i == 2 ? 2 : 1; } }
      double before = trainX; trainX += TrainV*dt; for (int i = 0; i < 3; i++) { var m = coaches[i]; double x = trainX - i*18, old = before - i*18; m.Roll += TrainV*dt; m.At.P = new V3(x*trainWay, 120, 7.6); if (old < -TrainEnd && x >= -TrainEnd) Movers.Add(m); if (old < TrainEnd && x >= TrainEnd) Movers.Remove(m); }
      if (trainX - 36 > TrainEnd + 1) { onTrack = false; trainWay = -trainWay; trainNext = today + 20; }
    }
  }
}
