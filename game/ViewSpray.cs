// What later visitors have sprayed on the walls of the foundry: names written in passing, quick fillings, two larger pieces, and grey patches where somebody has painted over it. The pictures are made by tools/graffiti.py, the shader is spray.gdshader.
namespace Wash {
  using System; using System.Collections.Generic; using Godot;

  public partial class View {
    const double PerM = 200, SprayW = 2048, SprayH = 3840; static readonly Dictionary<string, (int X, int Y, int W, int H)> spots = new Dictionary<string, (int, int, int, int)> { ["pad"] = (4, 4, 600, 600), ["T_kes"] = (612, 4, 795, 573), ["P_kesor"] = (4, 612, 1284, 520), ["P_ozek"] = (4, 1140, 961, 520), ["T_tork"] = (973, 1140, 993, 490), ["T_smek"] = (4, 1668, 831, 480), ["T_oz"] = (843, 1668, 589, 478), ["T_nmd"] = (4, 2156, 739, 438), ["T_ruen"] = (751, 2156, 801, 433), ["T_dazo"] = (4, 2602, 753, 386), ["T_smk2"] = (765, 2602, 556, 383), ["tork"] = (1329, 2602, 334, 321), ["B_grey"] = (4, 2996, 500, 290), ["kesor"] = (512, 2996, 381, 276), ["dazo"] = (901, 2996, 294, 267), ["B_cream"] = (1203, 2996, 380, 240), ["nomad"] = (1591, 2996, 339, 237), ["ruen"] = (4, 3294, 242, 219), ["meta"] = (254, 3294, 274, 218), ["tork2"] = (536, 3294, 289, 212), ["dazo2"] = (833, 3294, 193, 201), ["smek"] = (1034, 3294, 264, 199), ["picus"] = (1306, 3294, 229, 199), ["ozek"] = (1543, 3294, 235, 195), ["heart"] = (1786, 3294, 210, 190), ["smek2"] = (4, 3521, 194, 189), ["kesor2"] = (206, 3521, 236, 185), ["y98"] = (450, 3521, 80, 84) };
    int sprays; const int Brick_ = 0, Plaster_ = 1, Steel_ = 2, Floor_ = 3; static Texture2D sprayTex;
    // the middle of the picture on a wall that looks to n; age 0..1: how much has come off
    void Spray(string pic, double x, double y, double z, V3 n, int on, double size = 1, double age = 0.4, double left = 0.96) {
      var s = spots[pic]; double w = s.W/PerM*size, h = s.H/PerM*size; bool floor = Math.Abs(n.Z) > 0.5; V3 u = floor ? V3.UX : V3.UZ.Cross(n), v = floor ? V3.UY : V3.UZ, o = new V3(x, y, z) + n*0.004 - u*(w/2) - v*(h/2), m = new V3(x, y, z);
      bool upper = on == Plaster_ && x > City.WX0 && x < City.WX1 && z < 8.1 && (y < -177.9 && x > 130 || y > -162.1 && y < City.WY1); double u0 = o.Dot(u), v0 = o.Dot(v);
      faces.Rect("spray", o, u, v, w, h, new V3(on/8.0, age, upper ? 1 : 0), left, new Vector4((float)(s.X/SprayW), (float)(s.Y/SprayH), (float)(s.W/SprayW), (float)(s.H/SprayH)), new Vector4((float)u0, (float)v0, (float)w, (float)h), u0, v0, 0.35);
      if (checkSpray) { sprays++; int air = 0, hid = 0; for (double a = 0.12; a < w; a += 0.12) for (double b = 0.12; b < h; b += 0.12) { V3 p = o + u*a + v*b; if (Town.Clear(p - n*0.03) > 0) air++; if (Town.Clear(p + n*0.05) < 0.03) hid++; } if (air + hid > 0) GD.Print("spray ", pic, " at ", x, " ", y, " ", z, ": ", air, " points without a wall, ", hid, " covered"); }
    }
    static readonly bool checkSpray = Array.IndexOf(OS.GetCmdlineUserArgs(), "--holes") >= 0;

    void Sprayed() {
      V3 w = -V3.UX, e = V3.UX, no = V3.UY, so = -V3.UY; const int b = Brick_, p = Plaster_;
      // towards the street: mostly names, and the owner's paint on what was there before
      Spray("T_smek", 122, -175.2, 1.52, w, b, 0.95, 0.45); Spray("B_grey", 122, -165.3, 1.30, w, b, 1, 0.3); Spray("smek", 122, -165.6, 1.15, w, b, 1, 0.1); Spray("dazo", 122, -163.0, 1.55, w, b, 0.9, 0.5); Spray("meta", 122, -179.3, 1.50, w, b, 0.9, 0.5);
      Spray("ozek", 136.95, -186, 1.55, so, b, 1, 0.4); Spray("ruen", 152.95, -186, 1.60, so, b, 1, 0.5); Spray("B_cream", 169.0, -186, 1.35, so, b, 0.62, 0.35); Spray("picus", 176.95, -186, 1.55, so, b, 1, 0.3);
      Spray("T_ruen", 186, -175.0, 1.45, e, b, 1, 0.5); Spray("tork", 186, -165.7, 1.45, e, b, 1, 0.35); Spray("smek2", 186, -163.9, 1.75, e, b, 1, 0.3);
      // the slabs of the fence, towards the street and a few inside
      Spray("T_tork", 128.6, City.FY0 - 0.07, 1.10, so, p, 0.68, 0.4); Spray("ruen", 134.4, City.FY0 - 0.07, 1.25, so, p, 1, 0.3); Spray("T_kes", 144.6, City.FY0 - 0.07, 1.12, so, p, 0.60, 0.3); Spray("B_grey", 155.4, City.FY0 - 0.07, 1.10, so, p, 0.8, 0.3); Spray("dazo", 155.6, City.FY0 - 0.07, 1.20, so, p, 0.9, 0.2); Spray("T_smek", 168.6, City.FY0 - 0.07, 1.12, so, p, 0.70, 0.45); Spray("picus", 174.2, City.FY0 - 0.07, 1.30, so, p, 1, 0.3); Spray("T_nmd", 187.6, City.FY0 - 0.07, 1.10, so, p, 0.78, 0.35);
      Spray("kesor", 172.1, City.FY0 - 0.01, 1.20, no, p, 0.9, 0.4); Spray("smek2", 178.3, City.FY0 - 0.01, 1.20, no, p, 1, 0.3); Spray("nomad", 138.0, City.FY0 - 0.01, 1.25, no, p, 0.9, 0.35);
      // the alley and the yard
      Spray("P_ozek", 171.45, -146, 1.70, so, b, 1, 0.12); Spray("T_smk2", 162.35, -146, 1.40, so, b, 1, 0.35); Spray("ruen", 152.95, -154, 1.50, no, b, 1, 0.3); Spray("tork2", 145.0, -154, 1.60, no, b, 0.85, 0.3); Spray("kesor2", 169.05, -154, 1.45, no, b, 1, 0.45); Spray("smek", 177.05, -154, 1.55, no, b, 0.9, 0.5);
      Spray("T_tork", 160, -143.25, 1.60, w, b, 0.97, 0.4); Spray("T_kes", 160, -132.9, 1.60, w, b, 0.95, 0.55);
      Spray("T_dazo", 132.2, -151.4, 1.35, w, b, 1, 0.4); Spray("T_nmd", 132.2, -147.4, 1.45, w, b, 1, 0.25); Spray("T_oz", 135.8, -151.9, 1.48, e, b, 1, 0.45); Spray("kesor", 135.8, -149.3, 1.60, e, b, 1, 0.3); Spray("heart", 135.8, -147.1, 1.55, e, b, 0.8, 0.5); Spray("dazo2", 135.8, -145.9, 1.35, e, b, 1, 0.2);
      // boiler house
      Spray("P_kesor", 171, -138.4, 1.75, w, b, 1, 0.10); Spray("nomad", 175.4, -139.8, 1.60, e, b, 1, 0.3); Spray("meta", 179, -136.8, 1.60, w, b, 1, 0.4); Spray("T_kes", 171.5, -145.6, 1.72, no, p, 0.95, 0.35); Spray("T_oz", 160.4, -132.9, 1.55, e, p, 1, 0.5); Spray("kesor", 168.9, -145.6, 8.75, no, p, 0.85, 0.3); Spray("picus", 185.6, -143.2, 1.60, w, p, 1, 0.4); Spray("B_cream", 185.6, -132.8, 1.40, w, p, 1, 0.3);
      // hall, ground floor
      Spray("T_smk2", 122.4, -174.2, 1.55, e, p, 1, 0.35); Spray("ozek", 122.4, -166.9, 1.75, e, p, 0.9, 0.3); Spray("T_tork", 185.6, -175.1, 1.60, w, p, 0.97, 0.45); Spray("dazo", 185.6, -167.0, 1.70, w, p, 1, 0.3);
      Spray("T_dazo", 138.15, -185.6, 1.72, no, p, 0.85, 0.35); Spray("T_nmd", 154.0, -185.6, 1.55, no, p, 0.88, 0.3); Spray("ruen", 163.0, -185.6, 1.60, no, p, 1, 0.5); Spray("tork", 169.3, -185.6, 1.60, no, p, 0.95, 0.3); Spray("kesor", 178.25, -185.6, 1.75, no, p, 1, 0.45);
      Spray("T_ruen", 145.9, -180.2, 1.55, w, p, 0.88, 0.35); Spray("smek", 146.1, -181.2, 1.75, e, p, 1, 0.3); Spray("picus", 146.1, -179.6, 1.45, e, p, 1, 0.2); Spray("T_kes", 161.9, -183.5, 1.62, w, p, 0.90, 0.4); Spray("nomad", 162.1, -183.4, 1.60, e, p, 1, 0.3);
      Spray("T_smek", 154.0, -154.4, 1.70, so, p, 0.80, 0.5); Spray("T_oz", 146.0, -154.4, 1.62, so, p, 1, 0.35); Spray("dazo2", 137.6, -154.4, 1.70, so, p, 1, 0.3); Spray("tork2", 138.6, -154.4, 1.15, so, p, 0.9, 0.2); Spray("T_smk2", 170.0, -154.4, 1.60, so, p, 1, 0.45); Spray("meta", 161.9, -155.35, 1.70, w, p, 1, 0.4); Spray("smek2", 162.1, -160.8, 1.70, e, p, 1, 0.3); Spray("picus", 176.4, -172.52, 1.50, w, Steel_, 0.95, 0.3); Spray("dazo2", 179.2, -167.5, 1.60, e, Steel_, 1, 0.3); Spray("y98", 138, -162.25, 1.62, so, Floor_, 1, 0.4); Spray("y98", 170, -177.75, 1.55, no, Floor_, 1, 0.4);
      // upper floor
      Spray("T_smk2", 138.0, -185.6, 5.85, no, p, 1, 0.4); Spray("dazo", 153.9, -179.25, 5.95, w, p, 1, 0.3); Spray("ozek", 154.1, -184.75, 5.85, e, p, 1, 0.3); Spray("kesor", 145.4, -185.6, 6.00, no, p, 0.8, 0.4); Spray("T_nmd", 162.0, -185.6, 5.85, no, p, 0.90, 0.35); Spray("tork2", 130, -179.5, 5.90, e, b, 1, 0.35); Spray("T_kes", 162.0, -154.4, 5.95, so, p, 0.82, 0.3); Spray("ruen", 154.6, -154.4, 5.90, so, p, 1, 0.4); Spray("nomad", 153.4, -154.4, 6.75, so, p, 0.8, 0.5); Spray("smek", 170.1, -160.6, 5.80, e, p, 1, 0.4);
      // from the roofs of the aisles, to be seen from far away
      Spray("T_tork", 138.0, -161.85, 9.30, no, b, 0.64, 0.4); Spray("T_dazo", 146.2, -161.85, 9.28, no, b, 0.85, 0.3); Spray("T_smk2", 153.6, -161.85, 9.28, no, b, 0.84, 0.5); Spray("T_kes", 162.6, -161.85, 9.30, no, b, 0.58, 0.35); Spray("T_smek", 151.0, -178.15, 9.30, so, b, 0.70, 0.4); Spray("T_ruen", 163.0, -178.15, 9.28, so, b, 0.76, 0.3); Spray("T_nmd", 180.6, -178.15, 9.28, so, b, 0.74, 0.35);
      // where most flights begin: stencilled on the floor
      if (checkSpray) GD.Print(sprays, " sprayed pictures checked");
      Spray("pad", 126, -170, City.Kerb + 0.008, V3.UZ, Floor_, 1, 0.45, 0.9); Spray("pad", 152, -138, City.Kerb + 0.008, V3.UZ, Floor_, 1, 0.35, 0.9);
    }
  }
}
