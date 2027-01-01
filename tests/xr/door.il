// The one function a native program can find by name: it loads fakexr.dll, which lies beside it, and passes the call on.
.assembly extern mscorlib { .publickeytoken = (B7 7A 5C 56 19 34 E0 89) .ver 4:0:0:0 }
.assembly door {}
.module door.dll
.corflags 0x00000000
.vtfixup [1] int64 fromunmanaged at VT_01
.data VT_01 = int64(0)
.class public auto ansi abstract sealed Door extends [mscorlib]System.Object {
  .method public static int32 modopt([mscorlib]System.Runtime.CompilerServices.CallConvCdecl) Negotiate(native int a, native int b) cil managed {
    .vtentry 1 : 1
    .export [1] as xrNegotiateLoaderRuntimeInterface
    .maxstack 8
    .locals init (object[] p)
    ldc.i4.2
    newarr [mscorlib]System.Object
    stloc.0
    ldloc.0
    ldc.i4.0
    ldarg.0
    box [mscorlib]System.IntPtr
    stelem.ref
    ldloc.0
    ldc.i4.1
    ldarg.1
    box [mscorlib]System.IntPtr
    stelem.ref
    ldstr "FAKEXR_DLL"
    call string [mscorlib]System.Environment::GetEnvironmentVariable(string)
    call class [mscorlib]System.Reflection.Assembly [mscorlib]System.Reflection.Assembly::LoadFrom(string)
    ldstr "FakeXr"
    callvirt instance class [mscorlib]System.Type [mscorlib]System.Reflection.Assembly::GetType(string)
    ldstr "Negotiate"
    callvirt instance class [mscorlib]System.Reflection.MethodInfo [mscorlib]System.Type::GetMethod(string)
    ldnull
    ldloc.0
    callvirt instance object [mscorlib]System.Reflection.MethodBase::Invoke(object, object[])
    unbox.any [mscorlib]System.Int32
    ret
  }
}
