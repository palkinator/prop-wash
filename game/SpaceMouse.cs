// Reads a 3Dconnexion mouse straight from Windows (HID), read-only and shared, so 3DxWare may run at the same time.
namespace Wash {
  using System; using System.IO; using System.Runtime.InteropServices; using System.Threading; using Microsoft.Win32.SafeHandles;

  public class SpaceMouse {
    // device axes: X right, Y towards the user, Z down, then rotation about the same three axes (right-handed). About -350..350, scaled to -1..1
    public const double Full = 350;
    readonly object gate = new object(); readonly int[] raw = new int[6]; uint buttons, pressed; long lastMotion; volatile bool stop, connected; volatile string name = ""; FileStream open;
    public bool Connected { get { return connected; } } public string Name { get { return name; } }

    // Button bits of the SpaceMouse Pro (report 3)
    public const uint Menu = 1u << 0, Fit = 1u << 1, Top = 1u << 2, Right = 1u << 4, Front = 1u << 5, Roll = 1u << 8, B1 = 1u << 12, B2 = 1u << 13, B3 = 1u << 14, B4 = 1u << 15, Esc = 1u << 22, Alt = 1u << 23, Shift = 1u << 24, Ctrl = 1u << 25, Rot = 1u << 26;

    public void Start() { var t = new Thread(Run) { IsBackground = true, Priority = ThreadPriority.AboveNormal, Name = "SpaceMouse" }; t.Start(); }
    public void Stop() { stop = true; var f = open; if (f != null) try { f.Dispose(); } catch { } }
    public void Read(double[] axes) { lock (gate) {
      if (Environment.TickCount64 - lastMotion > 400) Array.Clear(raw, 0, 6); // the mouse reports all the time while it is deflected; silence means a lost "zero" report
      for (int i = 0; i < 6; i++) axes[i] = Math.Max(-1, Math.Min(1, raw[i]/Full)); } }
    public uint Buttons { get { lock (gate) return buttons; } }
    // Is a window of this program in front? Asked from Windows itself: Godot's own HasFocus stayed true in two windows at once.
    [System.Runtime.InteropServices.DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [System.Runtime.InteropServices.DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr window, out uint process);
    public static uint Owner(IntPtr window) { uint p; GetWindowThreadProcessId(window, out p); return p; }
    public static uint FrontOwner() { return Owner(GetForegroundWindow()); }
    public static bool InFront() { return FrontOwner() == (uint)Environment.ProcessId; }
    public uint TakePressed() { lock (gate) { uint p = pressed; pressed = 0; return p; } } // buttons pressed since the last call

    void Run() {
      while (!stop) {
        int len; string who; SafeFileHandle h = Open(out len, out who);
        if (h == null) { Thread.Sleep(700); continue; }
        try {
          using (var fs = open = new FileStream(h, FileAccess.Read, 1, true)) {
            name = who; connected = true; var b = new byte[Math.Max(len, 7)];
            while (!stop) { int n = fs.Read(b, 0, b.Length); if (n > 0) Report(b, n); }
          }
        } catch { } // unplugged, or closed by Stop
        connected = false; lock (gate) { Array.Clear(raw, 0, 6); buttons = 0; }
        if (!stop) Thread.Sleep(300);
      }
    }
    void Report(byte[] b, int n) { lock (gate) {
      if (b[0] == 1 && n >= 7) { for (int i = 0; i < 3; i++) raw[i] = BitConverter.ToInt16(b, 1 + 2*i); if (n >= 13) for (int i = 3; i < 6; i++) raw[i] = BitConverter.ToInt16(b, 1 + 2*i); lastMotion = Environment.TickCount64; }
      else if (b[0] == 2 && n >= 7) { for (int i = 0; i < 3; i++) raw[3 + i] = BitConverter.ToInt16(b, 1 + 2*i); lastMotion = Environment.TickCount64; }
      else if (b[0] == 3) { uint v = 0; for (int i = 1; i < n && i < 5; i++) v |= (uint)b[i] << (8*(i - 1)); pressed |= v & ~buttons; buttons = v; } } }

    // ---------- finding the device ----------
    static SafeFileHandle Open(out int reportLen, out string who) {
      reportLen = 7; who = ""; Guid g; HidD_GetHidGuid(out g); int len;
      if (CM_Get_Device_Interface_List_SizeW(out len, ref g, null, 0) != 0 || len < 2) return null;
      var buf = new char[len]; if (CM_Get_Device_Interface_ListW(ref g, null, buf, len, 0) != 0) return null;
      foreach (string path in new string(buf).Split('\0')) {
        string p = path.ToLowerInvariant(); if (!p.Contains("vid_256f") && !p.Contains("vid_046d&pid_c6")) continue; // 3Dconnexion, and its older models sold under Logitech's number
        var h = CreateFile(path, 0x80000000, 3, IntPtr.Zero, 3, 0x40000000, IntPtr.Zero); if (h.IsInvalid) { h.Dispose(); continue; }
        IntPtr pre; bool ok = false;
        if (HidD_GetPreparsedData(h, out pre)) { Caps c; ok = HidP_GetCaps(pre, out c) == 0x110000 && c.UsagePage == 1 && c.Usage == 8; reportLen = c.InputLen; HidD_FreePreparsedData(pre); } // usage 8 = multi-axis controller
        if (!ok) { h.Dispose(); continue; }
        var s = new byte[254]; who = HidD_GetProductString(h, s, s.Length) ? System.Text.Encoding.Unicode.GetString(s).Split('\0')[0].Trim() : "3D mouse"; if (who == "") who = "3D mouse"; return h;
      }
      return null;
    }
    [StructLayout(LayoutKind.Sequential)] struct Caps { public ushort Usage, UsagePage, InputLen, OutputLen, FeatureLen; [MarshalAs(UnmanagedType.ByValArray, SizeConst = 17)] public ushort[] R; public ushort N1, N2, N3, N4, N5, N6, N7, N8, N9, N10; }
    [DllImport("hid.dll")] static extern void HidD_GetHidGuid(out Guid g);
    [DllImport("hid.dll")] [return: MarshalAs(UnmanagedType.U1)] static extern bool HidD_GetPreparsedData(SafeFileHandle h, out IntPtr p);
    [DllImport("hid.dll")] [return: MarshalAs(UnmanagedType.U1)] static extern bool HidD_FreePreparsedData(IntPtr p);
    [DllImport("hid.dll")] [return: MarshalAs(UnmanagedType.U1)] static extern bool HidD_GetProductString(SafeFileHandle h, byte[] b, int n);
    [DllImport("hid.dll")] static extern int HidP_GetCaps(IntPtr p, out Caps c);
    [DllImport("cfgmgr32.dll", CharSet = CharSet.Unicode)] static extern int CM_Get_Device_Interface_List_SizeW(out int len, ref Guid g, string id, int flags);
    [DllImport("cfgmgr32.dll", CharSet = CharSet.Unicode)] static extern int CM_Get_Device_Interface_ListW(ref Guid g, string id, char[] buf, int len, int flags);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)] static extern SafeFileHandle CreateFile(string n, uint acc, uint share, IntPtr sec, uint disp, uint flags, IntPtr t);
  }
}
