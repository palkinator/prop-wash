// Writes an MP4 file (H.264 and AAC) with what Windows brings along, Media Foundation; nothing has to be installed. No Godot in this file.
// All calls come from one thread. The interfaces are called straight through their tables of functions; the numbers are places in these tables.
namespace Wash {
  using System; using System.IO; using System.Runtime.InteropServices; using System.Threading.Tasks;

  public sealed unsafe class Movie : IDisposable {
    [DllImport("mfplat.dll")] static extern int MFStartup(uint version, uint flags); [DllImport("mfplat.dll")] static extern int MFShutdown(); [DllImport("mfplat.dll")] static extern int MFCreateAttributes(out void* a, uint n); [DllImport("mfplat.dll")] static extern int MFCreateMediaType(out void* t);
    [DllImport("mfplat.dll")] static extern int MFCreateMemoryBuffer(uint n, out void* b); [DllImport("mfplat.dll")] static extern int MFCreateSample(out void* s); [DllImport("mfreadwrite.dll", CharSet = CharSet.Unicode)] static extern int MFCreateSinkWriterFromURL(string url, void* stream, void* a, out void* w);
    static readonly Guid Major = new Guid("48eba18e-f8c9-4687-bf11-0a74c9f96a8f"), Sub = new Guid("f7e34c9a-42e8-4714-b74b-cb29d72c35e5"), Rate = new Guid("20332624-fb0d-4d9e-bd0d-cbf6786c102e"), Lace = new Guid("e2724bb8-e676-4806-b4b2-a8d6efb44ccd"), Frame = new Guid("1652c33d-d6b2-4012-b834-72030849a37d"), Pace = new Guid("c459a2e8-3d2c-4e44-b132-fee5156c7bb0"), Square = new Guid("c6376a1e-8d0a-4027-be45-6d9a0ad39bb6"), Profile = new Guid("ad76a80b-2d5c-4e0b-b375-64e520137036"), Stride = new Guid("644b4e48-1e02-4516-b0eb-c01ca9d49ac6");
    static readonly Guid Matrix = new Guid("3e23d450-2c75-4d25-a00e-b91670d12327"), Primaries = new Guid("dbfbe4d7-0740-4ee0-8192-850ab0e21935"), Transfer = new Guid("5fb0fce9-be5c-4935-a811-ec838f8eed93"), Range = new Guid("c21b8ee5-b956-4071-8daf-325edf5cab11"), Channels = new Guid("37e48bf5-645e-4c5b-89de-ada9e29b696a"), Hertz = new Guid("5faeeae7-0290-4c31-9e8a-c534f68d9dba"), Bytes = new Guid("1aab75c8-cfef-451c-ab95-ac034b8e1731"), Align = new Guid("322de230-9eeb-43bd-ab7a-ff412251541d"), Bits = new Guid("f2deb57f-40fa-4764-aa33-ed4f2d1ff669"), Hardware = new Guid("a634a91c-822b-41b9-a494-4de4643612b0");
    static Guid Kind(uint first) { return new Guid(first, 0, 0x10, 0x80, 0, 0, 0xaa, 0, 0x38, 0x9b, 0x71); } static readonly Guid Video = Kind(0x73646976), Audio = Kind(0x73647561), H264 = Kind(0x34363248), Nv12 = Kind(0x3231564e), Aac = Kind(0x1610), Pcm = Kind(1);
    static void** T(void* o) { return *(void***)o; } static void Drop(ref void* o) { if (o != null) ((delegate* unmanaged[Stdcall]<void*, uint>)T(o)[2])(o); o = null; } static void Ok(int hr, string what) { if (hr < 0) throw new IOException(what + ", 0x" + hr.ToString("X8")); }
    static void Set(void* o, Guid k, uint v) { Ok(((delegate* unmanaged[Stdcall]<void*, Guid*, uint, int>)T(o)[21])(o, &k, v), "number"); } static void Set(void* o, Guid k, uint a, uint b) { Ok(((delegate* unmanaged[Stdcall]<void*, Guid*, ulong, int>)T(o)[22])(o, &k, (ulong)a << 32 | b), "pair"); } static void Set(void* o, Guid k, Guid v) { Ok(((delegate* unmanaged[Stdcall]<void*, Guid*, Guid*, int>)T(o)[24])(o, &k, &v), "kind"); }

    readonly int w, h, fps, hz; void* sink; uint picture, sound; long frames, samples; bool open; public readonly bool Fast; public readonly string File_; // Fast: the graphics card does the packing
    public Movie(string file, int wide, int high, int perSecond, int hertz, int bitrate) {
      w = wide & ~1; h = high & ~1; fps = perSecond; hz = hertz; File_ = file; Ok(MFStartup(0x20070, 0), "Media Foundation is missing"); open = true;
      try { foreach (bool fast in new[] { true, false }) try { Begin(file, fast, (uint)bitrate); Fast = fast; return; } catch (IOException) when (fast) { Drop(ref sink); } } catch (Exception) { Dispose(); throw; } // not every graphics card can do it; Windows always can
    }
    void Begin(string file, bool fast, uint bitrate) {
      void* a = null, t = null; try {
        Ok(MFCreateAttributes(out a, 1), "attributes"); Set(a, Hardware, fast ? 1u : 0u); Ok(MFCreateSinkWriterFromURL(file, null, a, out sink), "The file can't be made");
        Ok(MFCreateMediaType(out t), "type"); Set(t, Major, Video); Set(t, Sub, H264); Set(t, Rate, bitrate); Set(t, Lace, 2); Set(t, Frame, (uint)w, (uint)h); Set(t, Pace, (uint)fps, 1); Set(t, Square, 1, 1); Set(t, Profile, 100); Colours(t); uint k; Ok(((delegate* unmanaged[Stdcall]<void*, void*, uint*, int>)T(sink)[3])(sink, t, &k), "video stream"); picture = k; Drop(ref t);
        Ok(MFCreateMediaType(out t), "type"); Set(t, Major, Video); Set(t, Sub, Nv12); Set(t, Lace, 2); Set(t, Frame, (uint)w, (uint)h); Set(t, Pace, (uint)fps, 1); Set(t, Square, 1, 1); Set(t, Stride, (uint)w); Colours(t); Ok(((delegate* unmanaged[Stdcall]<void*, uint, void*, void*, int>)T(sink)[4])(sink, picture, t, null), "The picture can't be packed"); Drop(ref t);
        Ok(MFCreateMediaType(out t), "type"); Set(t, Major, Audio); Set(t, Sub, Aac); Set(t, Channels, 2); Set(t, Hertz, (uint)hz); Set(t, Bits, 16); Set(t, Bytes, 24000); Ok(((delegate* unmanaged[Stdcall]<void*, void*, uint*, int>)T(sink)[3])(sink, t, &k), "audio stream"); sound = k; Drop(ref t);
        Ok(MFCreateMediaType(out t), "type"); Set(t, Major, Audio); Set(t, Sub, Pcm); Set(t, Channels, 2); Set(t, Hertz, (uint)hz); Set(t, Bits, 16); Set(t, Align, 4); Set(t, Bytes, (uint)hz*4); Ok(((delegate* unmanaged[Stdcall]<void*, uint, void*, void*, int>)T(sink)[4])(sink, sound, t, null), "The sound can't be packed"); Drop(ref t);
        Ok(((delegate* unmanaged[Stdcall]<void*, int>)T(sink)[5])(sink), "start");
      } finally { Drop(ref t); Drop(ref a); }
    }
    static void Colours(void* t) { Set(t, Matrix, 1); Set(t, Primaries, 2); Set(t, Transfer, 5); Set(t, Range, 2); } // BT.709, 16 to 235, as television has it

    void Put(uint stream, long at, long length, int bytes, Action<IntPtr> fill) {
      void* b = null, s = null; try {
        Ok(MFCreateMemoryBuffer((uint)bytes, out b), "memory"); byte* p; uint most, now; Ok(((delegate* unmanaged[Stdcall]<void*, byte**, uint*, uint*, int>)T(b)[3])(b, &p, &most, &now), "lock"); try { fill((IntPtr)p); } finally { ((delegate* unmanaged[Stdcall]<void*, int>)T(b)[4])(b); } Ok(((delegate* unmanaged[Stdcall]<void*, uint, int>)T(b)[6])(b, (uint)bytes), "length");
        Ok(MFCreateSample(out s), "sample"); Ok(((delegate* unmanaged[Stdcall]<void*, void*, int>)T(s)[42])(s, b), "buffer"); Ok(((delegate* unmanaged[Stdcall]<void*, long, int>)T(s)[36])(s, at), "time"); Ok(((delegate* unmanaged[Stdcall]<void*, long, int>)T(s)[38])(s, length), "duration"); Ok(((delegate* unmanaged[Stdcall]<void*, uint, void*, int>)T(sink)[6])(sink, stream, s), "Writing failed");
      } finally { Drop(ref s); Drop(ref b); }
    }
    // rgb: rows from the top, step bytes per pixel (3 or 4), red first
    public void Picture(byte[] rgb, int step) {
      if (rgb.Length < w*h*step) throw new ArgumentException("picture"); long a = frames*10000000/fps, b = ++frames*10000000/fps; Put(picture, a, b - a, w*h*3/2, to => { Parallel.For(0, h/2, y2 => { fixed (byte* src = rgb) { byte* dst = (byte*)to, uv = dst + w*h + y2*w; for (int x = 0; x < w; x += 2) { int r = 0, g = 0, c = 0; for (int k = 0; k < 4; k++) { int y = y2*2 + (k >> 1), xx = x + (k & 1); byte* q = src + (y*w + xx)*step; r += q[0]; g += q[1]; c += q[2]; dst[y*w + xx] = (byte)((11966*q[0] + 40254*q[1] + 4064*q[2] + (16 << 16) + 32768) >> 16); } uv[x] = (byte)((-6596*r - 22189*g + 28784*c + (128 << 18) + 131072) >> 18); uv[x + 1] = (byte)((28784*r - 26145*g - 2639*c + (128 << 18) + 131072) >> 18); } } }); }); }
    // left and right by turns, -1..1
    public void Sound(float[] lr, int n) { long a = samples*10000000/hz; samples += n; long b = samples*10000000/hz; Put(sound, a, b - a, n*4, to => { short* d = (short*)to; for (int i = 0; i < 2*n; i++) d[i] = (short)Math.Clamp(lr[i]*32767, -32767, 32767); }); }
    public void Finish() { Ok(((delegate* unmanaged[Stdcall]<void*, int>)T(sink)[11])(sink), "The file could not be finished"); }
    public void Dispose() { Drop(ref sink); if (open) { open = false; MFShutdown(); } }
  }
}
