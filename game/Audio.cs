// All sound is computed while flying; there are no sound files. Audio is the Godot part: a thread of its own keeps the
// player supplied, so slow or missing frames can't tear the sound. Synth computes the samples and needs no running engine,
// so the same code can be rendered to a file and measured.
namespace Wash {
  using System; using System.Collections.Concurrent; using System.Collections.Generic; using System.Runtime.CompilerServices; using System.Threading; using Godot;

  public partial class Audio : Node {
    public double Volume = 0.7; public bool Mute; // Volume 0..1
    AudioStreamPlayer player; AudioStreamGeneratorPlayback line; Thread worker; volatile Synth synth; volatile bool quit; int rate, lead; readonly Dictionary<string, ulong> last = new Dictionary<string, ulong>();
    public int Skips { get; private set; } public double Lead { get; private set; } // how often the player ran dry; seconds computed ahead

    public override void _Ready() {
      ProcessMode = ProcessModeEnum.Always; rate = (int)AudioServer.GetMixRate(); // Always: the menu clicks while the game is paused
      AddChild(player = new AudioStreamPlayer { Stream = new AudioStreamGenerator { MixRateMode = AudioStreamGenerator.AudioStreamGeneratorMixRate.Custom, MixRate = rate, BufferLength = 0.12f } }); player.Play(); line = (AudioStreamGeneratorPlayback)player.GetStreamPlayback(); lead = (int)(rate*(0.022 + Math.Clamp(AudioServer.GetOutputLatency(), 0.005, 0.05)));
      worker = new Thread(Fill) { IsBackground = true, Priority = ThreadPriority.Highest, Name = "sound" }; worker.Start();
    }
    public override void _ExitTree() { quit = true; worker?.Join(500); player?.Stop(); line?.Dispose(); line = null; }
    // Computes a little ahead, no more than needed: what is already in the queue can't follow the throttle any more. Runs dry once: stays further ahead from then on.
    void Fill() {
      var y = new Synth(rate); var buf = new Vector2[Synth.Block*2]; int room = line.GetFramesAvailable(), seen = -1; synth = y;
      while (!quit) { y.Loud(Gain); // read here, so volume and mute also work while the game is paused
        if (room - line.GetFramesAvailable() < lead) { y.Render(buf); line.PushBuffer(buf); continue; }
        int k = line.GetSkips(); if (seen < 0 || y.Silent) seen = k; else if (k > seen) { Skips += k - seen; seen = k; lead = Math.Min(lead + rate/100, room - 2*buf.Length); } Lead = lead/(double)rate; Thread.Sleep(2);
      }
    }
    double Gain { get { double v = Math.Clamp(Volume, 0, 1); return Mute || !(v > 0) ? 0 : v*v; } } // squared, because loudness is heard roughly logarithmically
    // dt = 0, a paused tree or no call for a quarter of a second: the drone falls silent, single sounds still play
    public void Sync(SoundState s, double dt) { synth?.Set(s, GetTree().Paused ? 0 : dt); }
    public Action<string, double> Heard;                 // every single sound except for the clicks of the menu, also when it is muted: for the film of the flight
    public void Play(string name, double strength = 1) {
      if (name == null) return;
      ulong now = Time.GetTicksMsec(), t, gap = name == "warn" ? 1200u : name == "leaves" ? 250u : name == "hit" || name == "strike" ? 80u : 40u; if (last.TryGetValue(name, out t) && now - t < gap) return; last[name] = now; // no machine-gun effect
      if (name != "click") Heard?.Invoke(name, strength); var y = synth; if (y != null && Gain > 0) y.Play(name, strength);
    }
  }

  public sealed class Synth {
    public const int Block = 64; public static readonly string[] Names = { "hit", "strike", "leaves", "gate", "arm", "land", "crash", "warn", "click", "count", "go", "lap", "miss", "step", "done", "fail", "pop", "trick", "photo", "drop", "bonus", "tick", "splash", "zap" };
    public readonly int Rate; readonly double T; readonly Dictionary<string, float[]> bank = new Dictionary<string, float[]>();
    public Synth(int rate) { Rate = rate; T = Block/(double)rate; var x = new float[Names.Length][]; System.Threading.Tasks.Parallel.For(0, x.Length, i => x[i] = Make(Names[i], rate)); for (int i = 0; i < x.Length; i++) bank[Names[i]] = x[i]; for (int i = 0; i < 4; i++) turn[i] = i*0.31*N; }

    // ---------- from the game's thread: plain numbers, read by the sound thread at the start of a block ----------
    readonly double[] rpm = new double[4], prop = { 1, 1, 1, 1 }, push = new double[4]; double air, dirty, dist, ground = 9, road, loud, frame = 1/60.0; bool leaves, off, outside; volatile bool rest = true; volatile int stamp; readonly ConcurrentQueue<(string, double)> calls = new ConcurrentQueue<(string, double)>();
    static double Ok(double v, double lo, double hi) { return v >= lo ? Math.Min(v, hi) : lo; } // also turns NaN into lo
    public void Loud(double gain) { loud = Ok(gain, 0, 1); }
    public void Set(SoundState s, double dt) {
      rest = !(dt > 0); if (rest) return; frame += (Math.Min(dt, 0.05) - frame)*0.1;
      for (int i = 0; i < 4; i++) { rpm[i] = Ok(s.Rpm[i], 0, 4600); prop[i] = Ok(s.Prop[i], 0, 1); push[i] = Ok(Math.Abs(s.Push[i]), 0, 60); }
      air = Ok(s.Air, 0, 80); dirty = Ok(s.Dirty, 0, 1); dist = Ok(s.Distance, 0, 5000); ground = Ok(s.Ground, 0, 100); road = Ok(s.Road, 0, 1); leaves = s.Leaves; off = s.Off; outside = s.Outside; stamp++;
    }
    public void Play(string name, double strength) { strength = Ok(strength, 0, 1); if (strength > 0 && bank.ContainsKey(name) && calls.Count < 16) calls.Enqueue((name, strength)); }

    // ---------- from the sound thread ----------
    int left; readonly double[] outL = new double[Block], outR = new double[Block];
    public void Render(Span<Vector2> o) { for (int i = 0; i < o.Length; i++) { if (left == 0) { Step(); left = Block; } int k = Block - left--; o[i] = new Vector2((float)outL[k], (float)outR[k]); } }

    // One turn of a motor as curves, all with rms 1: blades lightly loaded, blades heavily loaded, motor (14 magnets), broken propeller;
    // then two envelopes for noise: chopped by the three blades, and one knock per turn.
    const int N = 2048, Kinds = 6; static readonly float[] table = Tables();
    static float[] Tables() {
      var h = new (int k, double a)[][] {
        new[] { (3, 1.0), (6, 0.50), (9, 0.26), (12, 0.13), (15, 0.07), (18, 0.04), (1, 0.07), (2, 0.06), (4, 0.05), (5, 0.04), (7, 0.03), (8, 0.03) },
        new[] { (3, 1.0), (6, 0.86), (9, 0.66), (12, 0.48), (15, 0.32), (18, 0.23), (21, 0.16), (24, 0.12), (27, 0.09), (30, 0.06), (1, 0.12), (2, 0.09), (4, 0.10), (5, 0.08), (7, 0.07), (8, 0.06), (10, 0.05), (11, 0.05), (13, 0.04) },
        new[] { (7, 0.55), (14, 1.0), (21, 0.12), (28, 0.30), (42, 0.22) },
        new[] { (1, 1.0), (2, 0.75), (3, 0.35), (4, 0.55), (5, 0.45), (7, 0.36), (8, 0.28), (10, 0.22), (11, 0.18), (13, 0.13), (14, 0.10), (17, 0.07) } };
      var t = new float[(N + 1)*Kinds];
      for (int j = 0; j < 4; j++) { double p = 0; foreach (var (k, a) in h[j]) p += a*a/2; p = 1/Math.Sqrt(p); for (int i = 0; i <= N; i++) { double v = 0, x = 2*Math.PI*(i%N)/N; foreach (var (k, a) in h[j]) v += a*Math.Sin(k*x + 1.7*k*k); t[i*Kinds + j] = (float)(v*p); } } // scattered phases keep the peaks low
      for (int i = 0; i <= N; i++) { double x = (i%N)/(double)N, c = Math.Cos(6*Math.PI*x), d = (x + 0.5)%1 - 0.5, e = (x + 0.1)%1 - 0.5; t[i*Kinds + 4] = (float)(1 + 0.55*c + 0.25*c*c); t[i*Kinds + 5] = (float)(3.0*Math.Exp(-d*d/0.0035) + 1.3*Math.Exp(-e*e/0.0020)); }
      return t;
    }
    uint seed = 2463534242; double White() { seed ^= seed << 13; seed ^= seed >> 17; seed ^= seed << 5; return (int)seed*4.656612873e-10; }
    double Wander(double s, double tau) { double k = Math.Min(1, T/tau); return s*(1 - k) + Math.Sqrt(2*k)*(White() + White() + White()); } // slow random movement, deviation 1
    double Pole(double hz) { return 1 - Math.Exp(-2*Math.PI*hz/Rate); }
    static double Near(double tau, double t) { return 1 - Math.Exp(-t/tau); }

    readonly double[] turn = new double[4], r1 = new double[4], r2 = new double[4], load = new double[4], inc = new double[4], drift = new double[4], flick = new double[4], beat = new double[4], whole = { 1, 1, 1, 1 };
    static readonly double[] odd = { -0.009, 0.0035, 0.008, -0.003 }; readonly double[,] g = new double[4, Kinds]; readonly double[] want = new double[Kinds];
    readonly double[] toneL = new double[Block], toneR = new double[Block], hissL = new double[Block], hissR = new double[Block], rat = new double[Block], uiB = new double[Block], bodyL = new double[Block], bodyR = new double[Block];
    double idle = 9, fade, d1, d2, near = 1, width = 1, wash, wind, gust, burble, low, rustle, hum; bool was; int seen; double gWash, gWind, gRust, gShelf, gNear, gFade;
    double tL, tR, n1, n2, n3, w1, w2, w3, b1, b2, b3, k1, k2, q1, q2, laL, laR, lbL, lbR, hpL, hpR, shL, shR; // filter memories
    struct Voice { public float[] X; public double At, Step, L, R; public bool Ui; } readonly Voice[] voices = new Voice[12];

    [MethodImpl(MethodImplOptions.AggressiveOptimization)]
    void Step() {
      int s = stamp; if (s != seen) { seen = s; idle = 0; } else idle += T; bool live = idle < 0.25 && !off && !rest, any = false; while (calls.TryDequeue(out var c)) Start(c.Item1, c.Item2); foreach (var v in voices) any |= v.X != null;
      if (fade < 1e-3) { for (int i = 0; i < 4; i++) { r1[i] = r2[i] = rpm[i]; whole[i] = prop[i]; } d1 = d2 = dist; was = outside; wind = air; wash = dirty; } // nothing audible: jump, don't glide
      fade += ((live ? 1 : 0) - fade)*Near(live ? 0.03 : off ? 0.12 : 0.04, T); if (!live && fade < 1e-3) fade = 0;
      Array.Clear(toneL); Array.Clear(toneR); Array.Clear(hissL); Array.Clear(hissR); Array.Clear(rat); Array.Clear(uiB); Array.Clear(bodyL); Array.Clear(bodyR);
      Silent = !(fade > 0 || gFade > 0 || any || tail > 1e-5); if (!Silent) Mix(); Limit();
    }

    double tail;
    [MethodImpl(MethodImplOptions.AggressiveOptimization)]
    void Mix() {
      // the game reports once per frame: two smoothing steps, as short as the frame rate allows, turn the stairs into a curve
      double k = Near(Math.Clamp(frame*0.5, 0.004, 0.010), T), k15 = Near(0.015, T); wash += (dirty - wash)*k15; wind += (air - wind)*Near(0.04, T);
      // distance and Doppler
      if (outside != was || Math.Abs(dist - d2) > 15) { was = outside; d1 = d2 = dist; } double before = d2, kd = Near(0.05, T); d1 += (dist - d1)*kd; d2 += (d1 - d2)*kd;
      double away = outside ? Math.Clamp((d2 - before)/T, -80, 80) : 0, doppler = 343/(343 + away); near += ((outside ? 1.15/(1 + d2/5) : 1) - near)*k15; width += ((outside ? 0 : 1) - width)*k15;
      gust = Wander(gust, 0.11); burble = Wander(burble, 0.012); low = Wander(low, 0.05); double hissHz = 0, strong = 1e-9;

      for (int m = 0; m < 4; m++) {
        r1[m] += (rpm[m] - r1[m])*k; r2[m] += (r1[m] - r2[m])*k; whole[m] += (prop[m] - whole[m])*k15; double w = r2[m], x = w/1000, ld = push[m]/(1.667e-6*w*w + 0.08); load[m] += (Math.Min(ld, 1.6) - load[m])*k15; ld = load[m]; double on = Math.Min(1, x*8), p = whole[m], bad = 1 - p;
        // no two motors run quite alike (a fixed difference of up to 0.9 %; the simulation has none) and the air never hits the blades evenly: small wandering of pitch and strength, large in the own wash
        drift[m] = Wander(drift[m], 0.8); flick[m] = Wander(flick[m], 0.012); beat[m] = Wander(beat[m], 0.008); double bend = 1 + odd[m] + 0.0015*drift[m] + (0.0016 + 0.020*wash)*flick[m], sway = Math.Max(0.1, 1 + (0.13 + 0.42*wash)*beat[m]);
        double tone = 0.052*x*(0.42 + 0.58*ld)*sway*(0.12 + 0.88*p), hard = Math.Clamp(0.20 + 0.14*(x - 0.5) + 0.34*(ld - 0.6) + 0.25*wash, 0, 1);
        want[0] = tone*(1 - hard); want[1] = tone*hard; want[2] = 0.0085*Math.Sqrt(x)*(0.55 + 0.45*ld)*on; want[3] = 0.105*Math.Pow(x, 0.95)*bad*sway; want[4] = 0.025*Math.Pow(x, 1.08)*(0.5 + 0.5*ld)*(1 - 0.25*wash)*(0.8 + 0.2*sway)*(0.2 + 0.8*p); want[5] = 0.120*Math.Pow(x, 0.95)*bad*sway;
        hissHz += w*want[4]; strong += want[4];
        double i0 = inc[m], i1 = w*bend*doppler/(2*Math.PI)*N/Rate, di = (i1 - i0)/Block, ph = turn[m]; inc[m] = i1; bool right = m < 2; double seat = 1 + (m%2 == 1 ? 0.14 : -0.20)*width, pl = (right ? 1 - 0.42*width : 1)*seat, pr = (right ? 1 : 1 - 0.42*width)*seat; // the microphone sits in front, between left and right
        double a0 = g[m, 0], a1 = g[m, 1], a2 = g[m, 2], a3 = g[m, 3], a4 = g[m, 4], a5 = g[m, 5]; const double inv = 1.0/Block; double e0 = (want[0] - a0)*inv, e1 = (want[1] - a1)*inv, e2 = (want[2] - a2)*inv, e3 = (want[3] - a3)*inv, e4 = (want[4] - a4)*inv, e5 = (want[5] - a5)*inv;
        var t = table; for (int i = 0; i < Block; i++) {
          i0 += di; ph += i0; if (ph >= N) ph -= N; int j = (int)ph; double f = ph - j; j *= Kinds; a0 += e0; a1 += e1; a2 += e2; a3 += e3; a4 += e4; a5 += e5;
          double v = a0*(t[j] + (t[j+6] - t[j])*f) + a1*(t[j+1] + (t[j+7] - t[j+1])*f) + a2*(t[j+2] + (t[j+8] - t[j+2])*f) + a3*(t[j+3] + (t[j+9] - t[j+3])*f), h = a4*t[j+4], r = a5*t[j+5];
          toneL[i] += v*pl; toneR[i] += v*pr; hissL[i] += h*pl; hissR[i] += h*pr; rat[i] += r;
        }
        turn[m] = ph; for (int j = 0; j < Kinds; j++) g[m, j] = want[j];
      }

      // noises, and the tones once more dulled (kt), because high tones tire the ear and noise doesn't: propeller hiss (rises with the speed), wind, burble of the own wash, rattle of a broken propeller, leaves
      double hz = 1500 + 1.1*hissHz/strong, ka = Pole(hz), kb = Pole(420), aH = 3.4*Math.Sqrt(3000/hz);
      hum += (road - hum)*Near(0.12, T); double hw = 110 + 15*wind + 160*hum, kw = Pole(hw), aW = Math.Sqrt(Rate/hw)*0.9, v0 = gWind, v1 = 0.10*Math.Pow(Math.Min(wind, 60)/27, 1.1)*Math.Max(0.25, 1 + 0.28*gust)*(0.08 + 0.92*width) + 0.11*hum; // cars and the train: a low rushing
      double kbL = Pole(460), kbH = Pole(110), u0 = gWash, u1 = 0.25*wash*Math.Max(0, 0.55 + 0.55*burble + 0.35*low)*Math.Min(1, r2[0]/500);
      if (leaves && White() > 1 - 150*T) rustle = 0.4 + 0.6*Math.Abs(White()); rustle *= 1 - Near(0.018, T); double l0 = gRust, l1 = 0.22*rustle, kq = Pole(900), kr = Pole(3800), kk = Pole(2400), kl = Pole(500);
      double f0 = gFade, f1 = fade, n0 = gNear, near1 = near, sh0 = gShelf, sh1 = 0.75*Math.Exp(-ground/0.35), ks = Pole(260), kt = Pole(2600);
      double cut = outside ? Math.Max(350, 9500/(1 + d2/38)) : 6200, kc = Pole(cut), ko = Pole(48); const double st = 1.0/Block;
      for (int i = 0; i < Block; i++) {
        double z = White(), y = White(), q = (i + 1)*st; n1 += (z - n1)*ka; n2 += (n1 - n2)*ka; n3 += (n2 - n3)*kb; double hiss = (n2 - n3)*aH;
        w1 += (y - w1)*kw; w2 += (w1 - w2)*kw; w3 += (w2 - w3)*ko; double wnd = (w2 - w3)*aW*(v0 + (v1 - v0)*q);
        b1 += (z - b1)*kbL; b2 += (b1 - b2)*kbL; b3 += (b2 - b3)*kbH; double bur = (b2 - b3)*9*(u0 + (u1 - u0)*q);
        k1 += (y - k1)*kk; k2 += (k1 - k2)*kl; q1 += (y - q1)*kr; q2 += (q1 - q2)*kq; double common = wnd + bur + (k1 - k2)*2.2*rat[i] + (q1 - q2)*2.2*(l0 + (l1 - l0)*q), e = (f0 + (f1 - f0)*q)*(n0 + (near1 - n0)*q);
        tL += (toneL[i] - tL)*kt; tR += (toneR[i] - tR)*kt; double L = (tL + hiss*hissL[i] + common)*e, R = (tR + hiss*hissR[i] + common)*e; bodyL[i] = L + 1e-18; bodyR[i] = R + 1e-18;
      }
      gWind = v1; gWash = u1; gRust = l1; gFade = f1; gNear = near1; gShelf = sh1; Voices();
      // through the air and the microphone: dull with distance; more bass close to the ground
      tail = 0; for (int i = 0; i < Block; i++) {
        double L = bodyL[i], R = bodyR[i], sh = sh0 + (sh1 - sh0)*(i + 1)*st; laL += (L - laL)*kc; laR += (R - laR)*kc; lbL += (laL - lbL)*kc; lbR += (laR - lbR)*kc; hpL += (lbL - hpL)*ko; hpR += (lbR - hpR)*ko; L = lbL - hpL; R = lbR - hpR; shL += (L - shL)*ks; shR += (R - shR)*ks;
        bodyL[i] = L + sh*shL + uiB[i]; bodyR[i] = R + sh*shR + uiB[i]; tail = Math.Max(tail, Math.Abs(L) + Math.Abs(hpL));
      }
    }

    // ---------- single sounds ----------
    void Start(string name, double s) {
      int i = Array.FindIndex(voices, v => v.X == null); if (i < 0) return; bool ui = name == "gate" || Array.IndexOf(Names, name) >= 7, vary = name == "hit" || name == "strike" || name == "leaves" || name == "crash"; double pan = ui || outside || name == "arm" ? 0 : 0.25*White();
      double level = ui ? s : (0.12 + 0.88*s)*(outside ? Math.Min(1, 1.15/(1 + dist/5)) : 1); voices[i] = new Voice { X = bank[name], Step = vary ? (name == "hit" ? 1.12 - 0.2*s : 1)*(1 + 0.08*White()) : 1, L = level*(1 - pan), R = level*(1 + pan), Ui = ui };
    }
    void Voices() {
      for (int n = 0; n < voices.Length; n++) {
        ref Voice v = ref voices[n]; if (v.X == null) continue; var x = v.X;
        for (int i = 0; i < Block; i++) { int j = (int)v.At; if (j >= x.Length - 1) { v.X = null; break; } double y = x[j] + (x[j+1] - x[j])*(v.At - j); v.At += v.Step; if (v.Ui) uiB[i] += y*v.L; else { bodyL[i] += y*v.L; bodyR[i] += y*v.R; } }
      }
    }

    // ---------- limiter and volume ----------
    // One block of delay: the gain has already come down when the peak arrives, so nothing is ever cut off. The volume comes after it, so the sound is the same at any volume.
    const double Top = 0.89; readonly double[] holdL = new double[Block], holdR = new double[Block]; double need = 1, gain = 1, vol; public double Squeeze { get; private set; } = 1; public bool Silent { get; private set; } = true;
    void Limit() {
      double peak = 0; for (int i = 0; i < Block; i++) peak = Math.Max(peak, Math.Max(Math.Abs(bodyL[i]), Math.Abs(bodyR[i]))); double next = peak > Top ? Top/peak : 1, to = Math.Min(Math.Min(need, next), gain + (1 - gain)*Near(0.15, T));
      double v1 = vol + (loud - vol)*Near(0.02, T); if (loud == 0 && v1 < 1e-5) v1 = 0;
      for (int i = 0; i < Block; i++) { double q = (i + 1)/(double)Block, a = (gain + (to - gain)*q)*(vol + (v1 - vol)*q); outL[i] = holdL[i]*a; outR[i] = holdR[i]*a; holdL[i] = bodyL[i]; holdR[i] = bodyR[i]; }
      gain = to; need = next; vol = v1; Squeeze = to;
    }

    // ---------- computing the single sounds ----------
    public static float[] Make(string name, int rate) {
      float[] x; switch (name) {
        case "click": x = New(0.045, rate); Tone(x, rate, 0, 1150, 0.006, 1); Tone(x, rate, 0, 480, 0.010, 0.8); return End(x, rate, 0.09);
        case "hit": x = New(0.32, rate); Knock(x, rate, 0, 1, 215, 0.045); Noise(x, rate, 0, 0.010, 500, 3200, 0.8, 21); return End(x, rate, 0.65); // carbon plate: short and dry
        case "strike": x = New(0.42, rate); Noise(x, rate, 0, 0.085, 500, 3000, 1, 22, 82, 46); Tone(x, rate, 0, 340, 0.03, 0.5); Tone(x, rate, 0.004, 610, 0.02, 0.35); return End(x, rate, 0.60);
        case "leaves": { x = New(0.75, rate); var r = new Random(23); for (int i = 0; i < 46; i++) { double at = 0.52*r.NextDouble()*r.NextDouble(); Noise(x, rate, at, 0.004 + 0.010*r.NextDouble(), 700 + 900*r.NextDouble(), 2600 + 2200*r.NextDouble(), 0.3 + 0.7*r.NextDouble(), 100 + i); } return End(x, rate, 0.26); }
        case "gate": x = New(0.26, rate); Beep(x, rate, 0, 0.09, 659, 0.8, 0.05); Beep(x, rate, 0.075, 0.16, 988, 0.7, 0.03); return End(x, rate, 0.085);
        case "arm": { x = New(0.62, rate); double[] f = { 523, 659, 784 }; for (int i = 0; i < 3; i++) for (int m = 0; m < 4; m++) Beep(x, rate, i*0.14 + m*0.0011, 0.115, f[i]*(1 + 0.0015*(m - 1.5)), 0.25, 0.5); for (int m = 0; m < 4; m++) Beep(x, rate, 0.46 + m*0.0013, 0.11, 392, 0.25, 0.5); return End(x, rate, 0.17); } // the speed controllers use the motors as loudspeakers
        case "land": x = New(0.45, rate); Tone(x, rate, 0, 92, 0.045, 1); Tone(x, rate, 0, 163, 0.028, 0.6); Knock(x, rate, 0.006, 0.18, 240, 0.03); Noise(x, rate, 0, 0.05, 250, 1600, 0.45, 24); return End(x, rate, 0.36);
        case "crash": {
          x = New(1.35, rate); double[] at = { 0, 0.055, 0.13, 0.25, 0.41, 0.62 }, a = { 1, 0.65, 0.75, 0.45, 0.3, 0.16 }, f = { 150, 260, 190, 310, 230, 280 }; Tone(x, rate, 0, 74, 0.07, 1.1);
          for (int i = 0; i < 6; i++) { Knock(x, rate, at[i], a[i], f[i], 0.05); Noise(x, rate, at[i], 0.018 + 0.03*a[i], 350, 3000, 0.9*a[i], 30 + i); } Noise(x, rate, 0.02, 0.10, 500, 2600, 0.6, 40, 95, 30); return End(x, rate, 0.80);
        }
        case "count": x = New(0.20, rate); Beep(x, rate, 0, 0.15, 587, 1, 0.08); return End(x, rate, 0.14);
        case "go": x = New(0.50, rate); Beep(x, rate, 0, 0.42, 1175, 1, 0.22); return End(x, rate, 0.16);
        case "lap": x = New(0.42, rate); Beep(x, rate, 0, 0.09, 659, 0.8, 0.05); Beep(x, rate, 0.08, 0.09, 880, 0.8, 0.05); Beep(x, rate, 0.16, 0.22, 1319, 0.8, 0.08); return End(x, rate, 0.12);
        case "miss": x = New(0.34, rate); Beep(x, rate, 0, 0.12, 311, 1, 0.08); Beep(x, rate, 0.14, 0.17, 247, 1, 0.08); return End(x, rate, 0.16);
        case "step": x = New(0.30, rate); Beep(x, rate, 0, 0.09, 784, 0.8, 0.05); Beep(x, rate, 0.09, 0.18, 1047, 0.8, 0.06); return End(x, rate, 0.10);
        case "done": x = New(0.85, rate); Beep(x, rate, 0, 0.13, 523, 0.8, 0.07); Beep(x, rate, 0.13, 0.13, 659, 0.8, 0.07); Beep(x, rate, 0.26, 0.13, 784, 0.8, 0.07); Beep(x, rate, 0.39, 0.42, 1047, 0.9, 0.16); return End(x, rate, 0.13);
        case "fail": x = New(0.70, rate); Beep(x, rate, 0, 0.18, 392, 0.9, 0.09); Beep(x, rate, 0.19, 0.18, 330, 0.9, 0.09); Beep(x, rate, 0.38, 0.28, 262, 0.9, 0.12); return End(x, rate, 0.13);
        case "pop": x = New(0.22, rate); Noise(x, rate, 0, 0.012, 300, 5200, 1, 51); Tone(x, rate, 0, 190, 0.018, 0.9); return End(x, rate, 0.42);
        case "trick": x = New(0.34, rate); Beep(x, rate, 0, 0.08, 784, 0.8, 0.05); Beep(x, rate, 0.07, 0.08, 1047, 0.8, 0.05); Beep(x, rate, 0.14, 0.16, 1319, 0.8, 0.06); return End(x, rate, 0.11);
        case "photo": x = New(0.20, rate); Noise(x, rate, 0, 0.006, 900, 6000, 1, 52); Tone(x, rate, 0, 1500, 0.004, 0.5); Noise(x, rate, 0.075, 0.009, 700, 5000, 0.8, 53); Tone(x, rate, 0.075, 900, 0.006, 0.5); return End(x, rate, 0.26); // the two clacks of a shutter
        case "drop": x = New(0.22, rate); Beep(x, rate, 0, 0.07, 880, 0.8, 0.05); Beep(x, rate, 0.06, 0.12, 587, 0.8, 0.06); return End(x, rate, 0.12);
        case "bonus": x = New(0.24, rate); Beep(x, rate, 0, 0.07, 988, 0.7, 0.04); Beep(x, rate, 0.06, 0.14, 1319, 0.7, 0.05); return End(x, rate, 0.08);
        case "tick": x = New(0.08, rate); Tone(x, rate, 0, 1760, 0.010, 1); return End(x, rate, 0.12);
        case "zap": x = New(0.42, rate); for (int i = 0; i < 9; i++) Noise(x, rate, 0.004 + i*0.017 + 0.007*(i*i%3), 0.004 + 0.002*(i%3), 1400, 9000, 0.9 - 0.08*i, 61 + i); Tone(x, rate, 0, 100, 0.07, 0.35); Beep(x, rate, 0.12, 0.16, 1319, 0.45, 0.05); return End(x, rate, 0.24); // a discharge that breaks off
        case "splash": x = New(1.1, rate); Noise(x, rate, 0, 0.05, 250, 3500, 1, 54); Noise(x, rate, 0.08, 0.16, 400, 2600, 0.6, 55); Tone(x, rate, 0, 70, 0.06, 0.8); return End(x, rate, 0.60);
        case "warn": x = New(0.46, rate); Beep(x, rate, 0, 0.13, 1175, 1, 0.10); Beep(x, rate, 0.19, 0.17, 1175, 1, 0.10); return End(x, rate, 0.17); // between the tones of a hovering drone, so it is heard without being loud
      }
      return New(0.05, rate);
    }
    static float[] New(double seconds, int rate) { return new float[(int)(seconds*rate)]; }
    // brings the peak to the wanted level and lets the last 20 ms run out to exactly zero
    static float[] End(float[] x, int rate, double peak) {
      double m = 0; int n = x.Length, fade = Math.Min(n/3, rate/50); for (int i = 0; i < fade; i++) x[n - 1 - i] *= (float)(0.5 - 0.5*Math.Cos(Math.PI*i/fade));
      foreach (float v in x) m = Math.Max(m, Math.Abs(v)); if (m > 0) for (int i = 0; i < n; i++) x[i] *= (float)(peak/m); return x;
    }
    static void Tone(float[] x, int rate, double at, double f, double decay, double amp) { int a = (int)(at*rate), n = Math.Min(x.Length - a, (int)(decay*9*rate)); for (int i = 0; i < n; i++) { double t = i/(double)rate; x[a + i] += (float)(amp*Math.Min(1, t/0.0012)*Math.Exp(-t/decay)*Math.Sin(2*Math.PI*f*t)); } }
    static void Knock(float[] x, int rate, double at, double amp, double f, double decay) { double[] ratio = { 1, 1.71, 2.63, 4.1, 6.2 }, a = { 1, 0.75, 0.6, 0.35, 0.18 }; for (int k = 0; k < 5; k++) Tone(x, rate, at, f*ratio[k], decay/(1 + 0.6*k), amp*a[k]); }
    static void Beep(float[] x, int rate, double at, double len, double f, double amp, double buzz) { int a = (int)(at*rate), n = Math.Min(x.Length - a, (int)(len*rate)); for (int i = 0; i < n; i++) { double t = i/(double)rate, e = Math.Clamp(Math.Min(t/0.010, (len - t)/0.035), 0, 1); e = 0.5 - 0.5*Math.Cos(Math.PI*e); x[a + i] += (float)(amp*e*(Math.Sin(2*Math.PI*f*t) + buzz*Math.Sin(6*Math.PI*f*t) + buzz*0.5*Math.Sin(10*Math.PI*f*t))); } }
    // dying noise between two frequencies; chop: beaten by the blades, falling from chop0 to chop1 beats per second
    static void Noise(float[] x, int rate, double at, double decay, double lo, double hi, double amp, int seed, double chop0 = 0, double chop1 = 0) {
      var r = new Random(seed); int a = (int)(at*rate), n = Math.Min(x.Length - a, (int)(decay*7*rate)); double l1 = 0, l2 = 0, h = 0, ph = 0, kl = 1 - Math.Exp(-2*Math.PI*hi/rate), kh = 1 - Math.Exp(-2*Math.PI*lo/rate);
      for (int i = 0; i < n; i++) { double t = i/(double)rate, u = t/(decay*4), c = 1; if (chop0 > 0) { ph += (chop0 + (chop1 - chop0)*Math.Min(1, u))/rate; double s = 0.5 + 0.5*Math.Cos(2*Math.PI*ph); c = 0.12 + 1.6*s*s*s*s; } l1 += (r.NextDouble()*2 - 1 - l1)*kl; l2 += (l1 - l2)*kl; h += (l2 - h)*kh; x[a + i] += (float)(amp*4*Math.Min(1, t/0.0008)*Math.Exp(-t/decay)*c*(l2 - h)); }
    }
  }
}
