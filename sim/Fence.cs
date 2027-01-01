// The fence round the grounds of the old foundry: brick pillars with bars and a gate towards the street, slabs of concrete along the south, wire netting towards the quarter in the east and the canal. It is open wherever
// the recorded races and the leader cross it (tests/fpv: routes), and people have cut a few more holes. Same rule as everywhere: what is not open can be seen and is solid.
namespace Wash {
  using System;

  public partial class City {
    public const double FX0 = 118.1, FX1 = 191.9, FY0 = -191.9, FY1 = -126, FenceH = 2.15; public int Fence0, Fence1;     // the line of the fence; Solids from .. to
    static readonly V3 wire = new V3(0.50, 0.51, 0.50), bars = new V3(0.13, 0.17, 0.15);

    // three strands of barbed wire over a straight piece, leaning outwards (out)
    void Barbs(V3 a, V3 b, V3 up, V3 away) { for (int i = 0; i < 3; i++) { V3 o = V3.UZ*(up.Z + 0.10 + i*0.13) + away*(0.07 + i*0.09); Pole(a + o, b + o, 0.009, Stuff.Metal, corr); } }
    // wire netting from a to b on posts of concrete. torn: 1 the end at a, 2 the end at b is cut
    void Netting(V3 a, V3 b, V3 away, int torn = 0, double z0 = 0.19) {
      V3 d = b - a; double l = d.Len; V3 u = d.Unit; int n = Math.Max(1, (int)Math.Round(l/2.7)); double deg = Math.Atan2(u.Y, u.X)*180/Math.PI;
      for (int i = 0; i <= n; i++) { V3 p = a + u*(l*i/n); Lay(At_(p.X, p.Y, 1.18, deg), new V3(0.06, 0.06, 1.08), Finish.Concrete, raw*(0.92 + 0.04*(i*7%5)), 16); Pole(p + V3.UZ*2.2, p + V3.UZ*2.56 + away*0.29, 0.022, Stuff.Metal, corr); }
      for (int i = 0; i < n; i++) { V3 m = a + u*(l*(i + 0.5)/n); Works.Add(new Piece { At = At_(m.X, m.Y, (z0 + FenceH)/2, deg), Half = new V3(l/n/2 - 0.06, 0.03, (FenceH - z0)/2), Skin = Finish.Net, Ink = wire, Rim = (i == 0 ? torn & 1 : 0) | (i == n - 1 ? torn & 2 : 0) }); }
      Solids.Add(Solid.Box(At_((a.X + b.X)/2, (a.Y + b.Y)/2, (z0 + FenceH)/2, deg), new V3(l/2, 0.03, (FenceH - z0)/2), Stuff.Metal)); foreach (double z in new[] { z0 + 0.02, FenceH }) Pole(a + V3.UZ*z, b + V3.UZ*z, 0.012, Stuff.Metal, wire*0.8); Barbs(a, b, V3.UZ*2.2, away);
    }
    // slabs of concrete between posts; the outer face is flat
    void Slabwork(double x0, double x1, double y, int without = -1) {
      int n = Math.Max(1, (int)Math.Round((x1 - x0)/3)); double w = (x1 - x0)/n; for (int i = 0; i <= n; i++) Lay(x0 + i*w - 0.07, x0 + i*w + 0.07, y - 0.07, y + 0.07, 0.1, 2.24, Finish.Concrete, raw*(0.90 + 0.05*(i*3%4)), 16);
      for (int i = 0; i < n; i++) { double a = x0 + i*w + 0.07, b = a + w - 0.14; int boards = i == without ? 3 : 4; Lay(a, b, y - 0.03, y - 0.01, 0.13, 0.15 + boards*0.5, Finish.Concrete, raw*0.86, 19); for (int k = 0; k < boards; k++) Lay(a, b, y - 0.07, y - 0.03, 0.15 + k*0.5, 0.15 + k*0.5 + 0.488, Finish.Concrete, raw*(0.88 + 0.05*((i*5 + k*3)%6)), 11); }
      foreach (double z in new[] { 2.30, 2.44 }) Pole(new V3(x0, y, z), new V3(x1, y, z), 0.009, Stuff.Metal, corr); for (int i = 0; i <= n; i++) Pole(new V3(x0 + i*w, y, 2.2), new V3(x0 + i*w, y, 2.47), 0.014, Stuff.Metal, corr);
    }
    // bars on a low wall between brick pillars, along y; cut: only the wall is left
    void Railing(double x, double y0, double y1, bool cut = false) {
      int n = cut ? 1 : Math.Max(1, (int)Math.Round((y1 - y0)/4.7)); double w = (y1 - y0)/n; for (int i = 0; i < n; i++) { double a = y0 + i*w + 0.22, b = a + w - 0.44; Lay(x - 0.15, x + 0.15, a, b, 0.1, 0.55, Finish.Brick, clay*0.9, 28); Lay(x - 0.19, x + 0.19, a, b, 0.55, 0.62, Finish.Concrete, raw, 12); if (!cut) Lay(At_(x, (a + b)/2, 1.40, 90), new V3((b - a)/2, 0.03, 0.72), Finish.Bars, bars, 0, Stuff.Metal); }
      for (int i = cut ? 1 : 0; i <= (cut ? 0 : n); i++) Pillar(x, y0 + i*w, 0.22, 2.3);
    }
    void Pillar(double x, double y, double r, double h) { Lay(x - r, x + r, y - r, y + r, 0.1, h, Finish.Brick, clay, 48); Lay(x - r - 0.06, x + r + 0.06, y - r - 0.06, y + r + 0.06, h, h + 0.09, Finish.Concrete, raw, 0); }

    void Fence() {
      Fence0 = Solids.Count; foreach (var k in new[] { (FX0 - 0.6, FX0 + 0.6, FY0 - 0.5, FY1 + 0.5), (FX1 - 0.6, FX1 + 0.3, FY0 - 0.5, FY1 + 0.5), (FX0, FX1, FY0 - 0.3, FY0 + 0.6), (FX0, FX1, FY1 - 0.6, FY1 + 0.6), (FX0 - 2, FX0 + 4, -174, -166), (FX0 - 3, FX0 + 3, -147.5, -142), (147.5, 152.5, FY0 - 1, FY0 + 4), (147.5, 152.5, FY1 - 4, FY1 + 4) }) Keep.Add(k);
      // the street: the gate stands open, further on somebody has cut the bars out
      Railing(FX0, FY0, -174, false); Pillar(FX0, -173.9, 0.32, 2.5); Pillar(FX0, -166.1, 0.32, 2.5); Railing(FX0, -166, -147.2, false); Railing(FX0, -147.2, -142.2, true); Railing(FX0, -142.2, FY1, false);
      foreach (int k in new[] { -1, 1 }) { double y = -170 + k*3.62; Lay(At_(FX0 + 2.0, y, 1.22), new V3(1.6, 0.03, 0.98), Finish.Bars, bars, 0, Stuff.Metal); foreach (double x in new[] { FX0 + 0.38, FX0 + 3.62 }) Pole(new V3(x, y, 0.2), new V3(x, y, 2.2), 0.035, Stuff.Metal, bars); foreach (double z in new[] { 0.24, 2.2 }) Pole(new V3(FX0 + 0.38, y, z), new V3(FX0 + 3.62, y, z), 0.03, Stuff.Metal, bars); }
      Gap("Foundry fence, street gate", FX0, -170, 1.45, 0, 7, 2.4); Gap("Foundry fence, cut in the bars", FX0, -144.7, 1.75, 0, 4.5, 2.2);
      // the south: two places without slabs, one of them in line with the loading door
      Slabwork(FX0, 148.5, FY0, 6); Slabwork(151.5, 179.8, FY0, 3); Slabwork(184.2, FX1, FY0); Gap("Foundry fence, missing slabs", 150, FY0, 1.3, 90, 2.8, 2.2); Gap("Foundry fence, at the loading door", 182, FY0, 1.35, 90, 4.2, 2.3);
      foreach (var (x, y, t, d) in new[] { (149.4, -189.4, 0.0, 14.0), (150.7, -188.7, 0.06, -23), (149.9, -190.6, 0.0, 78) }) Lay(new Pose(new V3(x, y, Kerb + 0.025 + t), Quat.Axis(V3.UZ, d*Math.PI/180)), new V3(d > 50 ? 0.9 : 1.35, 0.24, 0.025), Finish.Concrete, raw*0.95, 32);
      // the east: a sliding gate for lorries, pushed open, and a stretch that has been torn away
      V3 e = V3.UX, n = V3.UY; Netting(new V3(FX1, FY0, 0), new V3(FX1, -187.7, 0), e, 2); Netting(new V3(FX1, -182.7, 0), new V3(FX1, -176.5, 0), e, 1); Netting(new V3(FX1, -168.5, 0), new V3(FX1, FY1, 0), e);
      Lay(FX1 - 0.33, FX1 - 0.25, -177, -160, 0.1, Kerb + 0.02, Finish.Rust, corr, 48, Stuff.Metal); { const double x = FX1 - 0.29, a = -168.3, b = -160.2; Works.Add(new Piece { At = At_(x, (a + b)/2, 1.2, 90), Half = new V3((b - a)/2, 0.03, 0.95), Skin = Finish.Net, Ink = wire }); Solids.Add(Solid.Box(At_(x, (a + b)/2, 1.2, 90), new V3((b - a)/2, 0.03, 0.95), Stuff.Metal)); foreach (double z in new[] { 0.27, 2.17 }) Pole(new V3(x, a, z), new V3(x, b, z), 0.04, Stuff.Metal, moss); for (int i = 0; i <= 3; i++) Pole(new V3(x, a + (b - a)*i/3, 0.25), new V3(x, a + (b - a)*i/3, 2.17), 0.03, Stuff.Metal, moss); }
      Gap("Foundry fence, goods gate", FX1, -172.5, 1.45, 0, 7.6, 2.4); Gap("Foundry fence, torn netting", FX1, -185.2, 1.35, 0, 4.6, 2.2);
      // the canal: a hole cut with pliers, the strands above it still there
      Netting(new V3(FX0 + 0.3, FY1, 0), new V3(148.55, FY1, 0), n, 2); Netting(new V3(151.45, FY1, 0), new V3(FX1, FY1, 0), n, 1); foreach (double z in new[] { FenceH }) Pole(new V3(148.55, FY1, z), new V3(151.45, FY1, z), 0.012, Stuff.Metal, wire*0.8); Barbs(new V3(148.55, FY1, 0), new V3(151.45, FY1, 0), V3.UZ*2.2, n); Gap("Foundry fence, hole towards the canal", 150, FY1, 1.15, 90, 2.6, 1.85);
      Fence1 = Solids.Count;
    }
  }
}
