// Vectors, matrices, rotations. Taken over from Orbital Rigger.
// Units: metres, kilograms, seconds, radians. Right-handed. World: Z up. Drone: X forward, Y left, Z up.
// Everything in sim/ is plain C# without any Godot types, so it can be tested from the command line.
namespace Wash {
  using System; using System.Collections.Generic;

  // ---------- math ----------
  public struct V3 {
    public double X, Y, Z;
    public V3(double x, double y, double z) { X = x; Y = y; Z = z; }
    public static readonly V3 Zero = new V3(0, 0, 0), UX = new V3(1, 0, 0), UY = new V3(0, 1, 0), UZ = new V3(0, 0, 1);
    public static V3 operator +(V3 a, V3 b) { return new V3(a.X + b.X, a.Y + b.Y, a.Z + b.Z); }
    public static V3 operator -(V3 a, V3 b) { return new V3(a.X - b.X, a.Y - b.Y, a.Z - b.Z); }
    public static V3 operator -(V3 a) { return new V3(-a.X, -a.Y, -a.Z); }
    public static V3 operator *(V3 a, double s) { return new V3(a.X*s, a.Y*s, a.Z*s); }
    public static V3 operator *(double s, V3 a) { return new V3(a.X*s, a.Y*s, a.Z*s); }
    public static V3 operator /(V3 a, double s) { return new V3(a.X/s, a.Y/s, a.Z/s); }
    public double this[int i] { get { return i == 0 ? X : i == 1 ? Y : Z; } set { if (i == 0) X = value; else if (i == 1) Y = value; else Z = value; } }
    public double Dot(V3 b) { return X*b.X + Y*b.Y + Z*b.Z; }
    public V3 Cross(V3 b) { return new V3(Y*b.Z - Z*b.Y, Z*b.X - X*b.Z, X*b.Y - Y*b.X); }
    public double Len2 { get { return X*X + Y*Y + Z*Z; } }
    public double Len { get { return Math.Sqrt(X*X + Y*Y + Z*Z); } }
    public V3 Unit { get { double l = Len; return l < 1e-12 ? Zero : this/l; } }
    // any unit vector at right angles to this one
    public V3 Perp { get { V3 u = Math.Abs(X) < 0.6 ? UX : Math.Abs(Y) < 0.6 ? UY : UZ; return Cross(u).Unit; } }
    public static V3 Lerp(V3 a, V3 b, double t) { return a + (b - a)*t; }
    public static V3 Min(V3 a, V3 b) { return new V3(Math.Min(a.X, b.X), Math.Min(a.Y, b.Y), Math.Min(a.Z, b.Z)); }
    public static V3 Max(V3 a, V3 b) { return new V3(Math.Max(a.X, b.X), Math.Max(a.Y, b.Y), Math.Max(a.Z, b.Z)); }
    public override string ToString() { return string.Format(System.Globalization.CultureInfo.InvariantCulture, "({0:F4}, {1:F4}, {2:F4})", X, Y, Z); }
  }

  // 3x3 matrix, M[row, column]
  public struct M3 {
    public double A00, A01, A02, A10, A11, A12, A20, A21, A22;
    public M3(double a00, double a01, double a02, double a10, double a11, double a12, double a20, double a21, double a22) { A00 = a00; A01 = a01; A02 = a02; A10 = a10; A11 = a11; A12 = a12; A20 = a20; A21 = a21; A22 = a22; }
    public static readonly M3 Identity = Diag(1, 1, 1), Zero = Diag(0, 0, 0);
    public static M3 Diag(double x, double y, double z) { return new M3(x, 0, 0, 0, y, 0, 0, 0, z); }
    public static M3 Cols(V3 a, V3 b, V3 c) { return new M3(a.X, b.X, c.X, a.Y, b.Y, c.Y, a.Z, b.Z, c.Z); }
    public static M3 Skew(V3 v) { return new M3(0, -v.Z, v.Y, v.Z, 0, -v.X, -v.Y, v.X, 0); } // Skew(v)*x = v cross x
    public V3 Col(int i) { return i == 0 ? new V3(A00, A10, A20) : i == 1 ? new V3(A01, A11, A21) : new V3(A02, A12, A22); }
    public M3 T { get { return new M3(A00, A10, A20, A01, A11, A21, A02, A12, A22); } }
    public static V3 operator *(M3 m, V3 v) { return new V3(m.A00*v.X + m.A01*v.Y + m.A02*v.Z, m.A10*v.X + m.A11*v.Y + m.A12*v.Z, m.A20*v.X + m.A21*v.Y + m.A22*v.Z); }
    public static M3 operator *(M3 a, M3 b) { return Cols(a*b.Col(0), a*b.Col(1), a*b.Col(2)); }
    public static M3 operator +(M3 a, M3 b) { return new M3(a.A00 + b.A00, a.A01 + b.A01, a.A02 + b.A02, a.A10 + b.A10, a.A11 + b.A11, a.A12 + b.A12, a.A20 + b.A20, a.A21 + b.A21, a.A22 + b.A22); }
    public static M3 operator *(M3 a, double s) { return new M3(a.A00*s, a.A01*s, a.A02*s, a.A10*s, a.A11*s, a.A12*s, a.A20*s, a.A21*s, a.A22*s); }
    public double Det { get { return A00*(A11*A22 - A12*A21) - A01*(A10*A22 - A12*A20) + A02*(A10*A21 - A11*A20); } }
    public M3 Inverse { get { double d = 1/Det; return new M3((A11*A22 - A12*A21)*d, (A02*A21 - A01*A22)*d, (A01*A12 - A02*A11)*d, (A12*A20 - A10*A22)*d, (A00*A22 - A02*A20)*d, (A02*A10 - A00*A12)*d, (A10*A21 - A11*A20)*d, (A01*A20 - A00*A21)*d, (A00*A11 - A01*A10)*d); } }
    // inertia of a point mass m at r, about the origin (parallel-axis term)
    public static M3 PointInertia(double m, V3 r) { double d = r.Len2; return new M3(m*(d - r.X*r.X), -m*r.X*r.Y, -m*r.X*r.Z, -m*r.X*r.Y, m*(d - r.Y*r.Y), -m*r.Y*r.Z, -m*r.X*r.Z, -m*r.Y*r.Z, m*(d - r.Z*r.Z)); }
  }

  public struct Quat {
    public double W, X, Y, Z;
    public Quat(double w, double x, double y, double z) { W = w; X = x; Y = y; Z = z; }
    public static readonly Quat Identity = new Quat(1, 0, 0, 0);
    public static Quat Axis(V3 axis, double angle) { V3 u = axis.Unit; double s = Math.Sin(angle/2); return new Quat(Math.Cos(angle/2), u.X*s, u.Y*s, u.Z*s); }
    // rotation vector (axis times angle) to quaternion and back
    public static Quat Exp(V3 r) { double a = r.Len; if (a < 1e-9) return new Quat(1, r.X/2, r.Y/2, r.Z/2).Unit; return Axis(r, a); }
    public V3 Log { get { Quat q = W < 0 ? new Quat(-W, -X, -Y, -Z) : this; V3 v = new V3(q.X, q.Y, q.Z); double s = v.Len; if (s < 1e-9) return v*2; return v*(2*Math.Atan2(s, q.W)/s); } }
    // roll about X, then pitch about Y, then yaw about Z, all about the fixed axes, in degrees
    public static Quat Rpy(double roll, double pitch, double yaw) { double k = Math.PI/180; return Axis(V3.UZ, yaw*k)*Axis(V3.UY, pitch*k)*Axis(V3.UX, roll*k); }
    // orientation whose Z axis is z and whose X axis is as close as possible to xHint
    public static Quat LookZ(V3 z, V3 xHint) { z = z.Unit; V3 x = xHint - z*xHint.Dot(z); x = x.Len < 1e-6 ? z.Perp : x.Unit; return FromM(M3.Cols(x, z.Cross(x), z)); }
    public static Quat operator *(Quat a, Quat b) { return new Quat(a.W*b.W - a.X*b.X - a.Y*b.Y - a.Z*b.Z, a.W*b.X + a.X*b.W + a.Y*b.Z - a.Z*b.Y, a.W*b.Y - a.X*b.Z + a.Y*b.W + a.Z*b.X, a.W*b.Z + a.X*b.Y - a.Y*b.X + a.Z*b.W); }
    public static V3 operator *(Quat q, V3 v) { V3 u = new V3(q.X, q.Y, q.Z), t = u.Cross(v)*2; return v + t*q.W + u.Cross(t); }
    public Quat Inv { get { return new Quat(W, -X, -Y, -Z); } }
    public Quat Unit { get { double l = Math.Sqrt(W*W + X*X + Y*Y + Z*Z); return l < 1e-12 ? Identity : new Quat(W/l, X/l, Y/l, Z/l); } }
    public M3 M { get { return M3.Cols(this*V3.UX, this*V3.UY, this*V3.UZ); } }
    public static Quat FromM(M3 m) {
      double t = m.A00 + m.A11 + m.A22; Quat q;
      if (t > 0) { double s = Math.Sqrt(t + 1)*2; q = new Quat(s/4, (m.A21 - m.A12)/s, (m.A02 - m.A20)/s, (m.A10 - m.A01)/s); }
      else if (m.A00 > m.A11 && m.A00 > m.A22) { double s = Math.Sqrt(1 + m.A00 - m.A11 - m.A22)*2; q = new Quat((m.A21 - m.A12)/s, s/4, (m.A01 + m.A10)/s, (m.A02 + m.A20)/s); }
      else if (m.A11 > m.A22) { double s = Math.Sqrt(1 + m.A11 - m.A00 - m.A22)*2; q = new Quat((m.A02 - m.A20)/s, (m.A01 + m.A10)/s, s/4, (m.A12 + m.A21)/s); }
      else { double s = Math.Sqrt(1 + m.A22 - m.A00 - m.A11)*2; q = new Quat((m.A10 - m.A01)/s, (m.A02 + m.A20)/s, (m.A12 + m.A21)/s, s/4); }
      return q.Unit;
    }
    public static double Angle(Quat a, Quat b) { return (a.Inv*b).Log.Len; }
    public static Quat Slerp(Quat a, Quat b, double t) { return (a*Exp((a.Inv*b).Log*t)).Unit; }
  }

  // rigid transform. (a*b) applies b first: a*b maps b's local coordinates into a's parent.
  public struct Pose {
    public V3 P; public Quat R;
    public Pose(V3 p, Quat r) { P = p; R = r; }
    public Pose(double x, double y, double z) { P = new V3(x, y, z); R = Quat.Identity; }
    public static readonly Pose Identity = new Pose(V3.Zero, Quat.Identity);
    public static V3 operator *(Pose a, V3 p) { return a.P + a.R*p; }
    public static Pose operator *(Pose a, Pose b) { return new Pose(a.P + a.R*b.P, (a.R*b.R).Unit); }
    public Pose Inv { get { Quat i = R.Inv; return new Pose(-(i*P), i); } }
    public V3 X { get { return R*V3.UX; } } public V3 Y { get { return R*V3.UY; } } public V3 Z { get { return R*V3.UZ; } }
    public static Pose Lerp(Pose a, Pose b, double t) { return new Pose(V3.Lerp(a.P, b.P, t), Quat.Slerp(a.R, b.R, t)); }
  }
}
