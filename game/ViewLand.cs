// The ground: noise, turf picture, maps of the meadow, terrain out to the hills, and the grass. All pictures are laid out along Godot x and z.
namespace Wash {
  using System; using System.Collections.Generic; using System.Threading.Tasks; using Godot;

  // soft tiling noise, computed once; the same numbers go to the shaders as a picture
  static class Grain {
    public const int N = 512; public static readonly float[][] Ch = { new float[N*N], new float[N*N], new float[N*N], new float[N*N] }; public static byte[] Pic;
    static readonly float[] Cos = new float[1024], Sin = new float[1024]; static readonly int[] Perm = new int[1024];
    static Grain() { var r = new Random(3); for (int i = 0; i < 1024; i++) { Cos[i] = (float)Math.Cos(i*Math.PI*2/1024); Sin[i] = (float)Math.Sin(i*Math.PI*2/1024); int k = r.Next(i + 1); Perm[i] = Perm[k]; Perm[k] = i; } }
    static int H(int x, int y, int seed) { return Perm[(Perm[(x + seed*61) & 1023] + y) & 1023]; } static float F(float t) { return t*t*t*(t*(t*6 - 15) + 10); }
    static float P2(float x, float y, int per, int seed) { // gradient noise with period 'per', about -0.7..0.7
      int xi = (int)MathF.Floor(x), yi = (int)MathF.Floor(y); float fx = x - xi, fy = y - yi, u = F(fx), gx = fx - 1, gy = fy - 1; int x0 = xi%per, y0 = yi%per, x1 = (xi + 1)%per, y1 = (yi + 1)%per;
      int a = H(x0, y0, seed), b = H(x1, y0, seed), c = H(x0, y1, seed), d = H(x1, y1, seed); float p = Cos[a]*fx + Sin[a]*fy, q = Cos[c]*fx + Sin[c]*gy; p += (Cos[b]*gx + Sin[b]*fy - p)*u; q += (Cos[d]*gx + Sin[d]*gy - q)*u; return p + (q - p)*F(fy); }
    static float Fbm(float x, float y, int per, int oct, int seed, bool ridge, float gain) { float s = 0, a = 1, n = 0; for (int i = 0; i < oct; i++) { float v = P2(x*per, y*per, per, seed + i*17); s += a*(ridge ? 0.5f - 1.6f*MathF.Abs(v) : v); n += a; a *= gain; per *= 2; } return s/n; }
    public static void Make() {
      const int cells = 14; var cx = new float[cells*cells]; var cy = new float[cells*cells]; var r = new Random(8); for (int i = 0; i < cx.Length; i++) { cx[i] = (float)r.NextDouble(); cy[i] = (float)r.NextDouble(); }
      Parallel.For(0, N, j => { for (int i = 0; i < N; i++) { float x = i/(float)N, y = j/(float)N; int o = j*N + i; Ch[0][o] = 0.5f + 0.95f*Fbm(x, y, 5, 6, 1, false, 0.55f); Ch[1][o] = 0.5f + 0.95f*Fbm(x, y, 11, 6, 40, false, 0.62f); Ch[3][o] = 0.5f + 0.8f*Fbm(x, y, 6, 6, 80, true, 0.55f);
        float u = x*cells, v = y*cells, best = 9; int ui = (int)u, vi = (int)v; for (int b = -1; b <= 1; b++) for (int a = -1; a <= 1; a++) { int k = (vi + b + cells)%cells*cells + (ui + a + cells)%cells; float dx = ui + a + cx[k] - u, dy = vi + b + cy[k] - v; best = Math.Min(best, dx*dx + dy*dy); } Ch[2][o] = 1 - MathF.Sqrt(best)*0.95f; } });
      Pic = new byte[N*N*4]; for (int c = 0; c < 4; c++) for (int i = 0; i < N*N; i++) Pic[i*4 + c] = B(Ch[c][i]);
    }
    public static byte B(float v) { return (byte)(Math.Clamp(v, 0, 1)*255 + 0.5f); }
    public static float At(int ch, double x, double y) { x = (x - Math.Floor(x))*N; y = (y - Math.Floor(y))*N; int i = (int)x, j = (int)y; float u = (float)(x - i), v = (float)(y - j); i &= N - 1; j &= N - 1; int i1 = (i + 1) & (N - 1), j1 = (j + 1) & (N - 1); var g = Ch[ch]; float a = g[j*N + i], b = g[j1*N + i]; a += (g[j*N + i1] - a)*u; b += (g[j1*N + i1] - b)*u; return a + (b - a)*v; }
    public static float St(double a, double b, double x) { double t = Math.Clamp((x - a)/(b - a), 0, 1); return (float)(t*t*(3 - 2*t)); }
  }

  public partial class View {
    // towards the sun, rig axes: 27 degrees high, to the left of the first gate and a little behind the pilot
    public static readonly V3 SunDir = new V3(Math.Cos(2.15)*Math.Cos(0.475), Math.Sin(2.15)*Math.Cos(0.475), Math.Sin(0.475));
    const double FieldM = 840, YardM = 256, FarM = 3800; const int FieldN = 1024, YardN = 2048, FarN = 1024;

    // ---------- the shape of the land; exactly Meadow.Hill as far as anybody can fly, further out with more relief and a second range behind ----------
    static double Land(double x, double y) {
      double r = Math.Sqrt(x*x + y*y), h = Meadow.Hill(x, y); if (r < 420) return h; double t = Grain.St(420, 1000, r), a = Math.Atan2(y, x);
      double rough = (Grain.At(0, x/2300 + 0.2, y/2300) - 0.5)*150 + (Grain.At(1, x/1500, y/1500 + 0.4) - 0.5)*60; h = h*(1 - 0.25*t) + rough*t; double back = Grain.St(1500, 2300, r); h = h*(1 - back) + 60*back;
      return h + Grain.St(2700, 4700, r)*(430 + 420*(Grain.At(0, Math.Cos(a)*0.33 + 0.5, Math.Sin(a)*0.33 + 0.5) - 0.35) + 170*(Grain.At(1, x/6000, y/6000) - 0.5)); }
    double Lay(double x, double y) { return town ? TownLand(x, y) : Land(x, y); }
    static double WoodAt(double x, double y) { double r = Math.Sqrt(x*x + y*y), n = Grain.At(0, x/1300 + 0.1, y/1300 + 0.7)*0.75 + Grain.At(1, x/900, y/900)*0.25; return Math.Clamp(0.5 + (n - 0.47 + 0.35*(1 - Grain.St(420, 640, r)) + 0.25*Grain.St(1000, 1500, r))*4, 0, 1); } // above 0.5: wood

    // ---------- pictures ----------
    static byte[] turf; const int TurfN = 1024;
    static void PaintTurf() { // blades lying across each other, the later ones on top and brighter
      const int n = TurfN; var c = new float[n*n*4]; var r = new Random(21); for (int i = 0; i < n*n; i++) { float v = Grain.At(1, i%n/(double)n*2, i/n/(double)n*2); c[i*4] = 0.30f*v + 0.08f; c[i*4 + 1] = 0.27f*v + 0.08f; c[i*4 + 2] = 0.26f*v + 0.06f; c[i*4 + 3] = 0.05f; }
      const int count = 30000; for (int k = 0; k < count; k++) {
        double x = r.NextDouble()*n, y = r.NextDouble()*n, a = r.NextDouble()*6.283, bend = (r.NextDouble() - 0.5)*0.05, len = 20 + 45*r.NextDouble(), w = 0.9 + 1.5*r.NextDouble(); float up = k/(float)count, lum = (0.22f + 0.62f*up)*(0.8f + 0.4f*(float)r.NextDouble()); bool straw = r.NextDouble() < 0.16; float cr = lum*(straw ? 1.45f : 0.92f), cg = lum*(straw ? 1.12f : 1.02f), cb = lum*(straw ? 1.25f : 0.9f);
        for (double s = 0; s < len; s += 0.7) { a += bend*0.7; x += Math.Cos(a)*0.7; y += Math.Sin(a)*0.7; double wide = w*(1 - 0.8*s/len); int x0 = (int)Math.Floor(x - wide), x1 = (int)Math.Ceiling(x + wide), y0 = (int)Math.Floor(y - wide), y1 = (int)Math.Ceiling(y + wide);
          for (int j = y0; j <= y1; j++) for (int i = x0; i <= x1; i++) { double d = Math.Sqrt((i - x)*(i - x) + (j - y)*(j - y)); float q = (float)Math.Clamp(wide - d + 0.5, 0, 1); if (q <= 0) continue; int o = (((j & (n - 1))*n) + (i & (n - 1)))*4; float g = 0.75f + 0.4f*(float)(s/len); c[o] += (cr*g - c[o])*q; c[o + 1] += (cg*g - c[o + 1])*q; c[o + 2] += (cb*g - c[o + 2])*q; c[o + 3] += (up*0.8f + 0.2f*(float)(s/len) - c[o + 3])*q; } } }
      var mean = new double[4]; for (int i = 0; i < c.Length; i++) mean[i & 3] += c[i]; for (int k = 0; k < 4; k++) mean[k] /= n*n; turf = new byte[n*n*4]; for (int i = 0; i < c.Length; i++) turf[i] = Grain.B((float)(c[i]*0.5/mean[i & 3])); // on average exactly 0.5: does not change the colour from afar
    }

    static byte[] sward; // many blades side by side, seen from the side: the grass from a few metres on is made of these
    static void PaintSward() { const int n = 512; var l = new float[n*n*4]; var f = new float[n*n*4]; for (int i = 0; i < n*n; i++) l[i*4] = l[i*4 + 1] = l[i*4 + 2] = 0.42f; var r = new Random(12); const int count = 64;
      for (int k = 0; k < count; k++) { float up = k/(float)count; double x = r.NextDouble()*n, tall = n*(0.42 + 0.56*Math.Pow(r.NextDouble(), 1.3)), lean = (r.NextDouble() - 0.5)*n*0.34, w = 2.6 + 2.6*r.NextDouble(); bool straw = r.NextDouble() < 0.20; float lum = (0.36f + 0.24f*up)*(0.8f + 0.4f*(float)r.NextDouble()), cr = lum*(straw ? 1.5f : 0.95f), cg = lum*(straw ? 1.2f : 1.03f), cb = lum*(straw ? 1.3f : 0.9f);
        for (int j = 0; j < tall; j++) { double t = j/tall, c = x + lean*t*t, h = w*(t < 0.3 ? 0.75 + 0.8*t : 1 - Math.Pow((t - 0.3)/0.7, 1.7)); int y = n - 1 - j; for (int i = (int)Math.Floor(c - h - 1); i <= c + h + 1; i++) { float q = (float)Math.Clamp(h - Math.Abs(i - c) + 0.5, 0, 1); if (q <= 0) continue; int o = (y*n + Mod(i, n))*4; float g = 1.08f - 0.16f*(float)Math.Abs((i - c)/Math.Max(h, 1)); l[o] += (cr*g - l[o])*q; l[o + 1] += (cg*g - l[o + 1])*q; l[o + 2] += (cb*g - l[o + 2])*q; l[o + 3] = Math.Max(l[o + 3], q); } } }
      double cover = 0; for (int i = 0; i < n*n; i++) if (l[i*4 + 3] > 0.5f) cover++; byte[] form; sward = LeafArt.Chain(n, l, f, cover/(n*n), out form, false); }

    float[] heights; byte[] landPic, tintPic, yardPic, farPic, shadePic; const int ShadeN = 2048;
    static readonly V3 Lush = new V3(0.055, 0.090, 0.020), Middle = new V3(0.094, 0.120, 0.033), Straw = new V3(0.180, 0.162, 0.076), Clover = new V3(0.044, 0.082, 0.021); // linear
    static void H(byte[] b, int o, float v) { ushort h = BitConverter.HalfToUInt16Bits((Half)v); b[o] = (byte)h; b[o + 1] = (byte)(h >> 8); }
    static readonly V3[] Track = { new V3(-7, 6, 0), new V3(-12, 17, 0), new V3(-22, 28, 0), new V3(-29, 33, 0), new V3(-42, 37, 0), new V3(-56, 42, 0), new V3(-74, 56, 0), new V3(-96, 64, 0), new V3(-124, 74, 0) };
    static V3 Curve(V3[] p, double t) { int i = Math.Clamp((int)t, 0, p.Length - 2); t -= i; V3 a = p[Math.Max(0, i - 1)], b = p[i], c = p[i + 1], d = p[Math.Min(p.Length - 1, i + 2)]; return (b*2 + (c - a)*t + (a*2 - b*5 + c*4 - d)*(t*t) + (b*3 - a - c*3 + d)*(t*t*t))*0.5; }
    void PaintMaps() {
      heights = new float[FieldN*FieldN]; Parallel.For(0, FieldN, j => { for (int i = 0; i < FieldN; i++) heights[j*FieldN + i] = (float)Meadow.Hill((i + 0.5)/FieldN*FieldM - FieldM/2, -((j + 0.5)/FieldN*FieldM - FieldM/2)); });
      // shade of the crowns: along the sun for the light (fine map), straight down for the sky (coarse map)
      const int n = FieldN, m = ShadeN; const double px = FieldM/n, sp = FieldM/m; var sun = new float[m*m]; var sky = new float[n*n]; V3 s = SunDir; double sx = s.X/s.Z, sy = s.Y/s.Z, k = Math.Sqrt(sx*sx + sy*sy); int threads = Math.Max(2, System.Environment.ProcessorCount/2);
      Parallel.For(0, threads, w => { // every thread takes a band of rows
        int r0 = m*w/threads, r1 = m*(w + 1)/threads, c0 = n*w/threads, c1 = n*(w + 1)/threads; foreach (var t in stands) {
          double cx = t.P.X - sx*t.Tall*0.5, cy = t.P.Y - sy*t.Tall*0.5, far = t.Tall*0.55*(1 + k) + 8; if (-cy + far < (r0 - m/2)*sp || -cy - far > (r1 - m/2)*sp || Math.Abs(cx) > FieldM/2 + far) continue; var tree = Trees.All[t.Kind]; double ca = Math.Cos(t.Yaw), sa = Math.Sin(t.Yaw);
          foreach (var g in tree.Clumps) { V3 c = new V3(ca*g.P.X - sa*g.P.Y, sa*g.P.X + ca*g.P.Y, g.P.Z)*t.Size; double R = g.R*t.Size*1.1, ox = t.P.X + c.X - sx*c.Z, oy = t.P.Y + c.Y - sy*c.Z, ex = R*Math.Sqrt(1 + sx*sx) + sp, ey = R*Math.Sqrt(1 + sy*sy) + sp;
            int i0 = Math.Max(0, (int)((ox - ex)/sp + m/2)), i1 = Math.Min(m - 1, (int)((ox + ex)/sp + m/2)), j0 = Math.Max(r0, (int)((-oy - ey)/sp + m/2)), j1 = Math.Min(r1 - 1, (int)((-oy + ey)/sp + m/2)); float thick = (float)(0.95*g.Thick);
            for (int j = j0; j <= j1; j++) { double dy = -(j + 0.5 - m/2)*sp - oy; for (int i = i0; i <= i1; i++) { double dx = (i + 0.5 - m/2)*sp - ox, b = dx*s.X + dy*s.Y, q = R*R - (dx*dx + dy*dy - b*b); if (q > 0) sun[j*m + i] += MathF.Sqrt((float)q)*thick; } } }
          double wide = t.Wide*1.25 + 1.5; { int i0 = Math.Max(0, (int)((t.P.X - wide)/px + n/2)), i1 = Math.Min(n - 1, (int)((t.P.X + wide)/px + n/2)), j0 = Math.Max(c0, (int)((-t.P.Y - wide)/px + n/2)), j1 = Math.Min(c1 - 1, (int)((-t.P.Y + wide)/px + n/2));
            for (int j = j0; j <= j1; j++) for (int i = i0; i <= i1; i++) { double x = (i + 0.5 - n/2)*px - t.P.X, y = -(j + 0.5 - n/2)*px - t.P.Y, q = Math.Sqrt(x*x + y*y)/wide; if (q < 1) sky[j*n + i] += (float)((1 - q*q)*(1 - q*q)*(t.Kind > 5 ? 0.5 : 1.0)); } } } });
      foreach (var b in M.Beams) { V3 h = b.Half; int nx = (int)Math.Ceiling(h.X/0.12), ny = (int)Math.Ceiling(h.Y/0.12), nz = (int)Math.Ceiling(h.Z/0.12); float each = (float)(5.0/Math.Max(1, (h.X < 0.12 ? 1 : nx)*(h.Y < 0.12 ? 1 : ny)*(h.Z < 0.12 ? 1 : nz)/(double)Math.Max(nx, Math.Max(ny, nz)))); // shadows of what people built, point by point
        for (int ix = 0; ix < nx; ix++) for (int iy = 0; iy < ny; iy++) for (int iz = 0; iz < nz; iz++) { V3 q = b.At*new V3(((ix + 0.5)*2/nx - 1)*h.X, ((iy + 0.5)*2/ny - 1)*h.Y, ((iz + 0.5)*2/nz - 1)*h.Z); double up = q.Z - Meadow.Hill(q.X, q.Y), x = (q.X - sx*up)/sp + m/2 - 0.5, y = -(q.Y - sy*up)/sp + m/2 - 0.5; int i = (int)x, j = (int)y; if (up < 0 || i < 1 || j < 1 || i > m - 3 || j > m - 3) continue; float u = (float)(x - i), v = (float)(y - j), f = Math.Min(0.9f, each*0.25f); sun[j*m + i] += f*(1 - u)*(1 - v); sun[j*m + i + 1] += f*u*(1 - v); sun[j*m + m + i] += f*(1 - u)*v; sun[j*m + m + i + 1] += f*u*v; } }
      shadePic = new byte[m*m]; Parallel.For(0, m, j => { for (int i = 0; i < m; i++) shadePic[j*m + i] = Grain.B(MathF.Exp(-sun[j*m + i])); });
      landPic = new byte[n*n*8]; tintPic = new byte[n*n*4]; Parallel.For(0, n, j => { for (int i = 0; i < n; i++) { double x = (i + 0.5 - n/2)*px, y = -(j + 0.5 - n/2)*px; int o = j*n + i; double r = Math.Sqrt(x*x + y*y), a = Math.Atan2(y, x), rim = 118 + 20*Math.Sin(a*2 + 0.7) + 12*Math.Sin(a*5 + 2), wood = Math.Clamp(Grain.St(rim - 6, rim + 24, r)*0.62 + (1 - Math.Exp(-1.1*sky[o]))*(r > rim - 20 ? 0.7 : 0.45), 0, 1);
        double fine = Grain.At(0, x/13.7, y/13.7), tall = (0.160 + 0.120*Grain.At(0, x/62, y/62) + 0.10*Grain.St(rim - 16, rim - 2, r) - 0.10*Grain.St(0.4, 0.8, wood))*(0.62 + 0.60*fine); int e = o*8; float lit = MathF.Exp(-(sun[2*j*m + 2*i] + sun[2*j*m + 2*i + 1] + sun[2*j*m + m + 2*i] + sun[2*j*m + m + 2*i + 1])*0.25f); H(landPic, e, heights[o]); H(landPic, e + 2, (float)tall); H(landPic, e + 4, lit); H(landPic, e + 6, (float)wood);
        // colour of the meadow at three scales, from lush over dry to straw, and darker clover
        double dry = Math.Clamp(0.34 + 0.04*Math.Clamp(heights[o], -3, 3) + (Grain.At(0, x/190, y/190) - 0.5)*1.1 + (Grain.At(0, (0.8*x + 0.6*y)/47, (0.8*y - 0.6*x)/47) - 0.5)*0.9 + (fine - 0.5)*0.55, 0, 1), clover = Grain.St(0.60, 0.70, Grain.At(1, (0.8*x + 0.6*y)/47, (0.8*y - 0.6*x)/47)*0.65 + Grain.At(1, x/13.7, y/13.7)*0.35);
        V3 v = V3.Lerp(V3.Lerp(Lush, Middle, Grain.St(0, 0.5, dry)), Straw, Grain.St(0.45, 1, dry)*0.85); v = V3.Lerp(v, Clover, clover*0.7); dry *= 1 - 0.6*clover; tintPic[o*4] = Grain.B((float)Math.Sqrt(v.X*2)); tintPic[o*4 + 1] = Grain.B((float)Math.Sqrt(v.Y*2)); tintPic[o*4 + 2] = Grain.B((float)Math.Sqrt(v.Z*2)); tintPic[o*4 + 3] = Grain.B((float)dry); } });
    }
    void PaintYard() {
      yardPic = new byte[YardN*YardN*2]; const double yp = YardM/YardN; Parallel.For(0, YardN, j => { for (int i = 0; i < YardN; i++) { double x = (i + 0.5 - YardN/2)*yp, y = -(j + 0.5 - YardN/2)*yp, r = Math.Sqrt(x*x + y*y); float grass = 1, bare = 0;
          if (r < 20) { double q = r + (Grain.At(0, x/9, y/9) - 0.5)*7; grass = 0.30f + 0.70f*Grain.St(5.5, 13, q); double k2 = r + (Grain.At(1, x/3.5, y/3.5) - 0.5)*2.2; bare = 0.55f*(1 - Grain.St(0.7, 2.6, k2)); grass *= 0.25f + 0.75f*Grain.St(0.9, 3.0, k2); if (r < 0.66) grass = 0; } int o = (j*YardN + i)*2; yardPic[o] = Grain.B(grass); yardPic[o + 1] = Grain.B(bare); } });
      Action<double, double, double, float, float> dab = (x, y, rad, less, bare) => { int i0 = (int)((x - rad)/yp + YardN/2), i1 = (int)((x + rad)/yp + YardN/2) + 1, j0 = (int)((-y - rad)/yp + YardN/2), j1 = (int)((-y + rad)/yp + YardN/2) + 1;
        for (int j = Math.Max(0, j0); j <= Math.Min(YardN - 1, j1); j++) for (int i = Math.Max(0, i0); i <= Math.Min(YardN - 1, i1); i++) { double dx = (i + 0.5 - YardN/2)*yp - x, dy = -(j + 0.5 - YardN/2)*yp - y, q = Math.Sqrt(dx*dx + dy*dy)/rad; if (q >= 1) continue; float e = 1 - Grain.St(0.55, 1, q); int o = (j*YardN + i)*2; yardPic[o] = Math.Min(yardPic[o], Grain.B(1 - e*less)); yardPic[o + 1] = Math.Max(yardPic[o + 1], Grain.B(e*bare)); } };
      for (double t = 0; t < Track.Length - 1; t += 0.006) { V3 p = Curve(Track, t), d = (Curve(Track, t + 0.01) - Curve(Track, t - 0.01 < 0 ? 0 : t - 0.01)).Unit, side = new V3(-d.Y, d.X, 0); float fade = Grain.St(0, 0.8, t), n1 = Grain.At(1, p.X/11, p.Y/11); for (int q = -1; q <= 1; q += 2) { V3 e = p + side*(q*0.78); dab(e.X, e.Y, 0.36, 0.92f*fade, fade*(0.25f + 0.75f*n1)); } dab(p.X, p.Y, 1.5, 0.45f*fade, 0); }
      foreach (var b in F.Bales) for (double q = -0.5; q <= 0.5; q += 0.25) { V3 p = b.P + b.Y*q; dab(p.X, p.Y, 0.5, 1, 0.2f); }
      V3 shed = Meadow.Shed; for (double u = -5.5; u <= 5.5; u += 0.7) for (double v = -3.2; v <= 3.2; v += 0.7) { V3 p = shed + Quat.Axis(V3.UZ, 0.5)*new V3(u, v, 0); dab(p.X, p.Y, 1.1, 1, 0.9f); } // under the roof nothing grows
      for (int i = 0; i < 4; i++) { V3 p = Meadow.Tower + Quat.Axis(V3.UZ, 0.35)*new V3(i%2 == 0 ? 2.6 : -2.6, i < 2 ? 2.6 : -2.6, 0); dab(p.X, p.Y, 0.7, 0.7f, 0.5f); } dab(Meadow.Tower.X, Meadow.Tower.Y, 2.6, 0.5f, 0.35f);
      V3 w0 = M.Watch; dab(w0.X, w0.Y, 1.6, 0.85f, 0.5f); dab(w0.X - 0.3, w0.Y + 1.3, 1.2, 0.8f, 0.35f);
    }
    void PaintDistance() {
      farPic = new byte[FarN*FarN*4]; const double fp = FarM/FarN; double tan = Math.Tan(Math.Asin(SunDir.Z)); double hx = SunDir.X/Math.Sqrt(1 - SunDir.Z*SunDir.Z), hy = SunDir.Y/Math.Sqrt(1 - SunDir.Z*SunDir.Z);
      Parallel.For(0, FarN, j => { for (int i = 0; i < FarN; i++) { double x = (i + 0.5 - FarN/2)*fp, y = -(j + 0.5 - FarN/2)*fp, h = Lay(x, y), lit = 1; for (int q = 1; q <= 7; q++) { double d = q*q*14; lit = Math.Min(lit, 1 - Grain.St(-0.02, 0.05, (Lay(x + hx*d, y + hy*d) - h)/d - tan)); }
        int o = (j*FarN + i)*4; farPic[o] = Grain.B((float)(WoodAt(x, y)*(town ? Grain.St(820, 960, Math.Sqrt(x*x + y*y)) : 1))); farPic[o + 1] = Grain.B(Grain.At(1, Math.Floor(x/170 + Grain.At(0, x/900, y/900)*3)*0.137, Math.Floor(y/240 + Grain.At(1, x/900, y/900)*3)*0.219)); farPic[o + 2] = 128; farPic[o + 3] = Grain.B((float)lit); } });
    }

    // ---------- terrain mesh: squares of 4 m in the middle, rings growing outwards behind them ----------
    class Sheet { public Vector3[] P, N; public int[] I; }
    Sheet inner, outer;
    static Vector3 LandN(double x, double y, double e) { V3 n = new V3(Land(x - e, y) - Land(x + e, y), Land(x, y - e) - Land(x, y + e), 2*e).Unit; return G(n); }
    void ShapeLand() {
      const int half = 76; const double step = 4; int n = 2*half + 1; inner = new Sheet { P = new Vector3[n*n], N = new Vector3[n*n] }; Parallel.For(0, n, j => { for (int i = 0; i < n; i++) { double x = (i - half)*step, y = (j - half)*step; inner.P[j*n + i] = G(new V3(x, y, Land(x, y))); inner.N[j*n + i] = LandN(x, y, 0.5); } });
      var idx = new List<int>(); for (int j = 0; j + 1 < n; j++) for (int i = 0; i + 1 < n; i++) { double x = (i + 0.5 - half)*step, y = (j + 0.5 - half)*step; if (x*x + y*y > 300*300) continue; int a = j*n + i; idx.Add(a); idx.Add(a + n + 1); idx.Add(a + 1); idx.Add(a); idx.Add(a + n); idx.Add(a + n + 1); } inner.I = idx.ToArray();
      const int seg = 448, rings = 74; outer = new Sheet { P = new Vector3[(seg + 1)*(rings + 1)], N = new Vector3[(seg + 1)*(rings + 1)] };
      Parallel.For(0, rings + 1, j => { double r = 292*Math.Pow(6000.0/292, j/(double)rings), low = r < 306 ? 0.15 : 0; for (int i = 0; i <= seg; i++) { double a = i*2*Math.PI/seg, x = r*Math.Cos(a), y = r*Math.Sin(a), z = Land(x, y); if (r > 620) z += 9*Grain.St(620, 900, r)*(WoodAt(x, y) > 0.5 ? 0.6 + 0.8*Grain.At(2, x/310, y/310) : 0); outer.P[j*(seg + 1) + i] = G(new V3(x, y, z - low)); outer.N[j*(seg + 1) + i] = LandN(x, y, Math.Max(1, r*0.012)); } });
      idx.Clear(); for (int j = 0; j < rings; j++) for (int i = 0; i < seg; i++) { int a = j*(seg + 1) + i, b = a + seg + 1; idx.Add(a); idx.Add(b + 1); idx.Add(b); idx.Add(a); idx.Add(a + 1); idx.Add(b + 1); } outer.I = idx.ToArray();
    }
    static ArrayMesh Upload(Sheet s) { var m = new ArrayMesh(); var a = new Godot.Collections.Array(); a.Resize((int)Mesh.ArrayType.Max); a[(int)Mesh.ArrayType.Vertex] = s.P; a[(int)Mesh.ArrayType.Normal] = s.N; a[(int)Mesh.ArrayType.Index] = s.I; m.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, a); return m; }
    static ImageTexture Pic(int n, Image.Format f, byte[] d, bool mips) { var im = Image.CreateFromData(n, n, false, f, d); if (mips) im.GenerateMipmaps(); return ImageTexture.CreateFromImage(im); }

    ImageTexture landTex, tintTex, yardTex, shadeTex; static ImageTexture noiseTex, turfTex, swardTex, bunchTex;
    static void Pictures() { // for both places
      if (noiseTex != null) return; noiseTex = Pic(Grain.N, Image.Format.Rgba8, Grain.Pic, true); turfTex = Pic(TurfN, Image.Format.Rgba8, turf, true); swardTex = ImageTexture.CreateFromImage(Image.CreateFromData(512, 512, true, Image.Format.Rgba8, sward)); bunchTex = ImageTexture.CreateFromImage(Image.CreateFromData(LeafArt.N, LeafArt.N, true, Image.Format.Rgba8, leafArt.Look[1]));
    }
    void BuildLand() {
      landTex = Pic(FieldN, Image.Format.Rgbah, landPic, false); tintTex = Pic(FieldN, Image.Format.Rgba8, tintPic, true); yardTex = Pic(YardN, Image.Format.Rg8, yardPic, true); shadeTex = Pic(ShadeN, Image.Format.R8, shadePic, true);
      Pictures();
      var mat = Shaded("ground"); mat.SetShaderParameter("noise", noiseTex); mat.SetShaderParameter("turf", turfTex); mat.SetShaderParameter("land", landTex); mat.SetShaderParameter("tint", tintTex); mat.SetShaderParameter("yard", yardTex); mat.SetShaderParameter("shade", shadeTex); mat.SetShaderParameter("distant", Pic(FarN, Image.Format.Rgba8, farPic, true));
      AddChild(new MeshInstance3D { Mesh = Upload(inner), MaterialOverride = mat, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off }); AddChild(new MeshInstance3D { Mesh = Upload(outer), MaterialOverride = mat, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
      inner = outer = null; heights = null; shadeKeep = shadePic; landPic = tintPic = yardPic = farPic = shadePic = null; BuildGrass();
    }

    // ---------- grass ----------
    // One plant, drawn in units of its own height (1 = as tall as the grass is at that place); widths in metres.
    class Plot { readonly List<Vector3> p = new List<Vector3>(), n = new List<Vector3>(); readonly List<float> t = new List<float>(); readonly List<Vector2> u = new List<Vector2>(), u2 = new List<Vector2>(); readonly List<Color> c = new List<Color>(); readonly List<int> i = new List<int>(); public readonly Random R = new Random(77); public int Tris { get { return i.Count/3; } }
      int Put(V3 q, V3 nn, V3 side, double s, double half, double h, double own, Color ink) { V3 w = q + side*(s*half); p.Add(G(w)); n.Add(G(nn)); Vector3 g = G(side); t.Add(g.X); t.Add(g.Y); t.Add(g.Z); t.Add(1); u.Add(new Vector2((float)s, (float)h)); u2.Add(new Vector2((float)half, (float)own)); c.Add(ink); return p.Count - 1; }
      public double Any(double a, double b) { return a + (b - a)*R.NextDouble(); }
      // a curved ribbon: root, direction, height reached, how far it leans over, half width; ink.A = 0: takes the colour of the meadow
      public void Blade(V3 at, double az, double tall, double lean, double half, int seg, Color ink, double wideAt = 0.25, double z0 = 0) {
        V3 d = new V3(Math.Cos(az), Math.Sin(az), 0), side = new V3(-d.Y, d.X, 0); double own = R.NextDouble(); int a = 0, b = 0; for (int k = 0; k <= seg; k++) { double s = k/(double)seg, w = half*(s < wideAt ? 0.6 + 0.4*s/wideAt : 1 - Math.Pow((s - wideAt)/(1 - wideAt), 1.6)); V3 q = at + d*(lean*s*s) + V3.UZ*(z0 + tall*s), nn = side.Cross(d*(2*lean*s) + V3.UZ*tall).Unit;
          if (k == seg) { int e = Put(q, nn, side, 0, w, z0 + s*(1 - z0), own, ink); i.Add(a); i.Add(b); i.Add(e); break; } int a2 = Put(q, nn, side, -1, w, z0 + s*(1 - z0), own, ink), b2 = Put(q, nn, side, 1, w, z0 + s*(1 - z0), own, ink); if (k > 0) { i.Add(a); i.Add(b); i.Add(b2); i.Add(a); i.Add(b2); i.Add(a2); } a = a2; b = b2; } }
      public void Leaf(V3 at, double az, double up, double len, double half, Color ink, double h0) { V3 d = new V3(Math.Cos(az)*Math.Cos(up), Math.Sin(az)*Math.Cos(up), Math.Sin(up)), side = new V3(-Math.Sin(az), Math.Cos(az), 0), nn = side.Cross(d).Unit; if (nn.Z < 0) nn = -nn; double own = R.NextDouble(); int a = Put(at, nn, side, 0, 0.001, h0, own, ink), b = Put(at + d*(len*0.45) + V3.UZ*(len*0.08), nn, side, -1, half, h0 + 0.1, own, ink), c2 = Put(at + d*(len*0.45) + V3.UZ*(len*0.08), nn, side, 1, half, h0 + 0.1, own, ink), e = Put(at + d*len, nn, side, 0, 0.001, h0 + 0.2, own, ink); i.Add(a); i.Add(b); i.Add(c2); i.Add(b); i.Add(e); i.Add(c2); }
      // a strip of the sward picture, turned towards the camera by the shader
      public void Strip(double wide, int seg, double tiles, double z0) { var ink = new Color(0, 0, 0, 0); int a = 0, b = 0; for (int k = 0; k <= seg; k++) { double h = k/(double)seg; int a2 = Put(new V3(-wide/2, z0, h), V3.UY, V3.UX, 0, 0, h, 0.5, ink), b2 = Put(new V3(wide/2, z0, h), V3.UY, V3.UX, tiles, 0, h, 0.5, ink); if (k > 0) { i.Add(a); i.Add(b); i.Add(b2); i.Add(a); i.Add(b2); i.Add(a2); } a = a2; b = b2; } }
      // A whole patch as one mesh: far quicker to draw than thousands of small copies. Every corner knows the foot of its plant and four random numbers.
      // Plants are sorted by how far away they are still drawn, so that patches further out can leave out the first ones.
      public ArrayMesh[] Patch(double cell, int count, int seed) {
        var r = new Random(seed); int side = (int)Math.Ceiling(Math.Sqrt(count)), rows = (int)Math.Ceiling(count/(double)side), nv = p.Count; var luck = new float[count]; for (int k = 0; k < count; k++) luck[k] = (float)r.NextDouble(); Array.Sort(luck); var spot = new int[count]; for (int k = 0; k < count; k++) { int j = r.Next(k + 1); spot[k] = spot[j]; spot[j] = k; }
        var res = new ArrayMesh[3]; var pp = new Vector3[count*nv]; var nn = new Vector3[count*nv]; var tt = new float[count*nv*4]; var uu = new Vector2[count*nv]; var vv = new Vector2[count*nv]; var cc = new Color[count*nv]; var foot = new float[count*nv*4]; var ii = new int[count*i.Count];
        for (int k = 0; k < count; k++) { double a = r.NextDouble()*6.283, x = ((spot[k]%side + r.NextDouble())/side - 0.5)*cell, z = ((spot[k]/side + r.NextDouble())/rows - 0.5)*cell; float c = (float)Math.Cos(a), s = (float)Math.Sin(a), h1 = (float)r.NextDouble(), h2 = (float)r.NextDouble(), h3 = (float)r.NextDouble(); Func<Vector3, Vector3> turn = q => new Vector3(c*q.X + s*q.Z, q.Y, c*q.Z - s*q.X);
          for (int v = 0; v < nv; v++) { int o = k*nv + v; pp[o] = turn(p[v]); nn[o] = turn(n[v]); var g = turn(new Vector3(t[v*4], t[v*4 + 1], t[v*4 + 2])); tt[o*4] = g.X; tt[o*4 + 1] = g.Y; tt[o*4 + 2] = g.Z; tt[o*4 + 3] = 1; uu[o] = u[v]; vv[o] = u2[v]; cc[o] = new Color(this.c[v].R, this.c[v].G, this.c[v].B, this.c[v].A); foot[o*4] = (float)x; foot[o*4 + 1] = (float)z; foot[o*4 + 2] = luck[k]; foot[o*4 + 3] = MathF.Floor(h1*63)*64*64 + MathF.Floor(h2*63)*64 + MathF.Floor(h3*63); } for (int v = 0; v < i.Count; v++) ii[k*i.Count + v] = k*nv + i[v]; }
        for (int lev = 0; lev < 3; lev++) { int first = lev == 0 ? 0 : Array.FindIndex(luck, l => l > (lev == 1 ? 0.30f : 0.62f)); if (first < 0) first = count - 1; int m = count - first; var al = new Godot.Collections.Array(); al.Resize((int)Godot.Mesh.ArrayType.Max); var idx = new int[m*i.Count]; for (int k = 0; k < idx.Length; k++) idx[k] = ii[k];
          al[(int)Godot.Mesh.ArrayType.Vertex] = pp[(first*nv)..]; al[(int)Godot.Mesh.ArrayType.Normal] = nn[(first*nv)..]; al[(int)Godot.Mesh.ArrayType.Tangent] = tt[(first*nv*4)..]; al[(int)Godot.Mesh.ArrayType.TexUV] = uu[(first*nv)..]; al[(int)Godot.Mesh.ArrayType.TexUV2] = vv[(first*nv)..]; al[(int)Godot.Mesh.ArrayType.Color] = cc[(first*nv)..]; al[(int)Godot.Mesh.ArrayType.Custom0] = foot[(first*nv*4)..]; al[(int)Godot.Mesh.ArrayType.Index] = idx;
          var w = res[lev] = new ArrayMesh(); w.AddSurfaceFromArrays(Godot.Mesh.PrimitiveType.Triangles, al, null, null, (Godot.Mesh.ArrayFormat)((long)Godot.Mesh.ArrayCustomFormat.RgbaFloat << (int)Godot.Mesh.ArrayFormat.FormatCustom0Shift)); w.CustomAabb = new Aabb(new Vector3((float)-cell*0.55f, -1.5f, (float)-cell*0.55f), new Vector3((float)cell*1.1f, 3.5f, (float)cell*1.1f)); }
        return res; }
    }
    class Layer { public double Cell, Reach, Inner, Density; public Plot Plant; public ShaderMaterial Mat; public string Look; public ArrayMesh[][] Patch; public MeshInstance3D[] Node; public bool[] Bald; public Vector2I[] At; public int[] Lod; public int N, Level; public bool Shown = true; } // Level: lowest quality that has it
    readonly List<Layer> layers = new List<Layer>(); Node3D lawn;
    static readonly Color None = new Color(0, 0, 0, 0);

    void BuildGrass() {
      var fine = new Plot(); for (int k = 0; k < 8; k++) { double a = k*2.4 + fine.Any(0, 1); fine.Blade(new V3(Math.Cos(a), Math.Sin(a), 0)*fine.Any(0.005, 0.085), a + fine.Any(-0.8, 0.8), fine.Any(0.5, 1.0), fine.Any(0.02, 0.13), fine.Any(0.0017, 0.0032), 2, None); }
      var near = new Plot(); near.Strip(0.42, 2, 1, 0); var middle = new Plot(); middle.Strip(0.80, 1, 2, 0); var far = new Plot(); far.Strip(1.3, 1, 3, 0);
      var under = new Plot(); under.Strip(1.15, 1, 1, 0);
      var stalk = new Plot(); for (int k = 0; k < 4; k++) { double a = stalk.Any(0, 6.3), tall = stalk.Any(1.4, 2.7), lean = stalk.Any(0.02, 0.12); V3 at = new V3(stalk.Any(-0.25, 0.25), stalk.Any(-0.25, 0.25), 0); stalk.Blade(at, a, tall, lean, 0.0008, 3, new Color(0.45f, 0.42f, 0.26f, 0.85f), 0.0); V3 top = at + new V3(Math.Cos(a), Math.Sin(a), 0)*(lean*0.80) + V3.UZ*(tall*0.88);
        for (int q = 0; q < 2; q++) stalk.Blade(top - V3.UZ*(0.02*q), a + q*1.6, tall*0.15, 0.012, 0.0024, 2, new Color(0.46f, 0.38f, 0.25f, 0.9f), 0.45, 0.02); }
      var weed = new Plot(); for (int k = 0; k < 9; k++) { double a = k*2.4; weed.Leaf(V3.UZ*0.05, a, weed.Any(0.2, 0.9), weed.Any(0.06, 0.13), weed.Any(0.010, 0.022), new Color(0.30f, 0.37f, 0.15f, 0.75f), 0.35); }
      var flower = new Plot(); for (int k = 0; k < 3; k++) { double a = flower.Any(0, 6.3), tall = flower.Any(1.3, 2.4), lean = flower.Any(0.01, 0.06); V3 at = new V3(flower.Any(-0.12, 0.12), flower.Any(-0.12, 0.12), 0); flower.Blade(at, a, tall, lean, 0.0010, 2, new Color(0.34f, 0.38f, 0.20f, 0.8f), 0.0); V3 top = at + new V3(Math.Cos(a), Math.Sin(a), 0)*lean + V3.UZ*(tall*0.97); for (int q = 0; q < 6; q++) flower.Leaf(top, q*1.05, 0.12, 0.026, 0.012, new Color(0.80f, 0.79f, 0.71f, 0.97f), 0.9); } // yarrow
      var yellow = new Plot(); for (int k = 0; k < 2; k++) { double a = yellow.Any(0, 6.3), tall = yellow.Any(1.0, 1.7), lean = yellow.Any(0.01, 0.05); V3 at = new V3(yellow.Any(-0.1, 0.1), yellow.Any(-0.1, 0.1), 0); yellow.Blade(at, a, tall, lean, 0.0009, 2, new Color(0.34f, 0.38f, 0.20f, 0.8f), 0.0); V3 top = at + new V3(Math.Cos(a), Math.Sin(a), 0)*lean + V3.UZ*(tall*0.97); for (int q = 0; q < 5; q++) yellow.Leaf(top, q*1.26, 0.25, 0.015, 0.007, new Color(0.80f, 0.66f, 0.16f, 0.97f), 0.9); }
      lawn = new Node3D(); AddChild(lawn);
      AddLayer(fine, 2, 6.2, 0, 85, 1); AddLayer(near, 4, 14, 2.9, 12, 0); AddLayer(middle, 8, 42, 11.5, 5.5, 0); AddLayer(far, 14, 95, 32, 1.8, 1); AddLayer(under, 14, 90, 0.5, 0.55, 0, -1); AddLayer(stalk, 6, 26, 0, 1.6, 1, 0.55f, 0.13f, 1.3f); AddLayer(weed, 5, 9, 0, 1.6, 2, 0.6f, 0.47f, 0.4f); AddLayer(flower, 6, 18, 0, 0.8, 2, 0.95f, 0.71f, 1.2f); AddLayer(yellow, 6, 17, 0, 0.7, 2, 0.9f, 0.29f, 1.2f);
    }
    void AddLayer(Plot plot, double cell, double reach, double inner, double density, int level, float patchy = 0, float cut = 0, float stiff = 1) {
      var l = new Layer { Cell = cell, Reach = reach, Inner = inner, Density = density, Level = level, Plant = plot, Look = inner > 9 || patchy < 0 ? "STRIP\n#define FAR" : inner > 0 ? "STRIP" : "" }; l.Mat = Variant("grass", l.Look); if (inner > 0) l.Mat.SetShaderParameter("sward", patchy < 0 ? bunchTex : swardTex); var m = l.Mat; m.SetShaderParameter("noise", noiseTex); m.SetShaderParameter("land", landTex); m.SetShaderParameter("tint", tintTex); m.SetShaderParameter("yard", yardTex); m.SetShaderParameter("inner", (float)inner); m.SetShaderParameter("patchy", patchy); m.SetShaderParameter("cut", new Vector2(cut, cut*1.7f)); m.SetShaderParameter("stiff", stiff); m.SetShaderParameter("wild", Math.Sign(patchy)); layers.Add(l);
    }
    void SowGrass() { // number of plants and reach depend on the quality
      double[] many = { 0.45, 0.75, 1.0 }, far = { 0.62, 0.85, 1.0 }; foreach (var l in layers) {
        if (l.Node != null) foreach (var o in l.Node) o.Free(); l.Node = null; if (quality < l.Level) continue; double reach = l.Reach*far[quality]; l.Mat.SetShaderParameter("reach", (float)reach); int count = (int)(l.Density*l.Cell*l.Cell*many[quality]); l.Patch = new ArrayMesh[2][]; for (int k = 0; k < 2; k++) l.Patch[k] = l.Plant.Patch(l.Cell, count, 31 + layers.IndexOf(l)*3 + k);
        l.N = (int)Math.Ceiling(2*reach/l.Cell) + 2; l.Node = new MeshInstance3D[l.N*l.N]; l.At = new Vector2I[l.N*l.N]; l.Lod = new int[l.N*l.N]; l.Bald = new bool[l.N*l.N]; for (int i = 0; i < l.Node.Length; i++) { l.At[i] = new Vector2I(99999, 0); lawn.AddChild(l.Node[i] = new MeshInstance3D { MaterialOverride = l.Mat, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, Visible = false }); } }
    }
    // Patches form a carpet that is laid again in front and taken up behind. Only those that change places are touched.
    void MoveGrass(V3 eye) {
      double up = eye.Z - M.Ground(eye.X, eye.Y); foreach (var l in layers) { if (l.Node == null) continue; double reach = l.Reach*(quality == 0 ? 0.62 : quality == 1 ? 0.85 : 1); bool any = up < reach; if (!any && !l.Shown) continue; l.Shown = any; double ex = eye.X, ez = -eye.Y; int cx = (int)Math.Floor(ex/l.Cell), cz = (int)Math.Floor(ez/l.Cell), h = l.N/2;
        for (int dz = -h; dz < l.N - h; dz++) for (int dx = -h; dx < l.N - h; dx++) { int ix = cx + dx, iz = cz + dz, k = Mod(iz, l.N)*l.N + Mod(ix, l.N); var node = l.Node[k];
            if (l.At[k].X != ix || l.At[k].Y != iz) { l.At[k] = new Vector2I(ix, iz); int hash = (ix*73856093 ^ iz*19349663) & 0x7fffffff; l.Lod[k] = -1; double x = (ix + 0.5)*l.Cell, z = (iz + 0.5)*l.Cell; l.Bald[k] = town && !Grassy(x, -z, l.Cell/2); node.Transform = new Transform3D(new Basis(Vector3.Up, (hash/2%4)*Mathf.Pi/2), new Vector3((float)x, (float)M.Ground(x, -z), (float)z)); }
            double ax = Math.Abs((ix + 0.5)*l.Cell - ex), az = Math.Abs((iz + 0.5)*l.Cell - ez), nx = Math.Max(0, ax - l.Cell/2), nz = Math.Max(0, az - l.Cell/2), fx = ax + l.Cell/2, fz = az + l.Cell/2; double least = Math.Sqrt(nx*nx + nz*nz + up*up); bool see = any && !l.Bald[k] && least < reach && fx*fx + fz*fz + up*up > l.Inner*l.Inner*0.5; if (node.Visible != see) node.Visible = see; if (!see) continue;
            int lod = least > reach*0.765 ? 2 : least > reach*0.566 ? 1 : 0; if (l.Lod[k] != lod) { l.Lod[k] = lod; int hash = (ix*73856093 ^ iz*19349663) & 0x7fffffff; node.Mesh = l.Patch[hash%2][lod]; } } }
    }
    static int Mod(int a, int n) { a %= n; return a < 0 ? a + n : a; }
  }
}
