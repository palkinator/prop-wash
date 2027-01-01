// The program's own tests open their window on the first virtual desktop of Windows, so that somebody can go on working undisturbed on another one. A window can only be moved by the program it belongs to.
namespace Wash {
  using System; using System.Runtime.InteropServices; using Godot;

  static class Desktop {
    [ComImport, Guid("a5cd92ff-29be-454c-8d04-d82879fb3f1b"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IManager { [PreserveSig] int OnCurrent(IntPtr w, out int yes); [PreserveSig] int IdOf(IntPtr w, out Guid id); [PreserveSig] int Move(IntPtr w, in Guid id); }
    const string Keys = @"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Explorer\VirtualDesktops";
    public static string ToFirst() {
      if (!OperatingSystem.IsWindows()) return "";
      try { var all = Microsoft.Win32.Registry.GetValue(Keys, "VirtualDesktopIDs", null) as byte[]; var w = (IntPtr)DisplayServer.WindowGetNativeHandle(DisplayServer.HandleType.WindowHandle); if (all == null || all.Length < 32) { Show(); return "one desktop"; } var m = (IManager)Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid("aa509086-5ca9-4c25-8f95-589d3c07b48a"))); int r = m.Move(w, new Guid(all.AsSpan(0, 16))); if (r == 0) Show(); return r == 0 ? "on desktop 1" : "not moved: " + r.ToString("X"); } catch (Exception e) { return "not moved: " + e.Message; }
    }
    static void Show() { if (DisplayServer.WindowGetPosition().X < -2000) DisplayServer.WindowSetPosition(new Vector2I(40, 60)); } // the tests start it outside the screen, see override.cfg in work/tools
  }
}
