using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading.Tasks;

namespace OpenScape;

// Some desktop browsers expose a hashed AUMID to SMTC. Ask the Windows Apps
// folder for the installed target, then compare the exact audio executable.
// Never open a target, run a shortcut, or parse an arbitrary shell namespace.
internal sealed class MediaAppIdentity
{
    private string pendingId="";
    private Task<string?>? pending;
    private long retryAfter;
    private bool consumed;

    internal static bool CanResolve(string? source)=>source is {Length:>=12 and <=64} &&
        MediaPreviewPolicy.OpaqueIdentity(source) && source.All(c=>char.IsAsciiHexDigit(c) || c is '-' or '{' or '}');
    internal static string? VerifiedTarget(string source,string? registeredId,string? target)
    {
        if(!CanResolve(source) || !string.Equals(source,registeredId,StringComparison.OrdinalIgnoreCase) ||
           target is not {Length:>=7 and <=32767} || !char.IsAsciiLetter(target[0]) || target[1]!=':' || target[2]!='\\' ||
           target.AsSpan(2).Contains(':') || !target.EndsWith(".exe",StringComparison.OrdinalIgnoreCase))return null;
        return target;
    }
    // The meter samples synchronously. Never block the UI on shell discovery.
    // Refresh the meter on the first sample after a successful lookup.
    internal bool ReadyFor(string source)=>!consumed && source==pendingId && pending is {IsCompletedSuccessfully:true,Result:not null};
    internal string? Target(string source)
    {
        if(!CanResolve(source) || pending is {IsCompleted:false})return null;
        if(pendingId==source && pending is {IsCompletedSuccessfully:true} &&
           (pending.Result!=null || Environment.TickCount64<retryAfter)){consumed=true;return pending.Result;}
        pendingId=source;consumed=false;retryAfter=Environment.TickCount64+60000;
        pending=Task.Run(()=>Resolve(source));
        return null;
    }
    internal static bool Matches(string? target,Process process)
    {
        if(target==null || !string.Equals(Path.GetFileNameWithoutExtension(target),process.ProcessName,StringComparison.OrdinalIgnoreCase))return false;
        try{return string.Equals(target,process.MainModule?.FileName,StringComparison.OrdinalIgnoreCase);}
        catch(Exception ex) when(ex is System.ComponentModel.Win32Exception or InvalidOperationException or NotSupportedException)
        {return false;}
    }
    private static string? Resolve(string source)
    {
        try
        {
            var iid=typeof(IPropertyStore).GUID;
            if(SHGetPropertyStoreFromParsingName(@"shell:AppsFolder\"+source,IntPtr.Zero,0,ref iid,out var store)<0 || store==null)return null;
            try
            {
                string? id=Value(store,new("9F4C2855-9F79-4B39-A8D0-E1D42DE1D5F3",5)); // System.AppUserModel.ID
                string? path=Value(store,new("B9B4B3FC-2B51-4A42-B5D8-324146AFCF25",2)); // System.Link.TargetParsingPath
                return VerifiedTarget(source,id,path);
            }
            finally{Marshal.ReleaseComObject(store);}
        }
        catch(Exception ex) when(ex is COMException or InvalidComObjectException or EntryPointNotFoundException or UnauthorizedAccessException or ArgumentException)
        {return null;}
    }
    private static string? Value(IPropertyStore store,PropertyKey key)
    {
        int result=store.GetValue(ref key,out var value);
        try{return result>=0 && value.Type==31?Marshal.PtrToStringUni(value.Text):null;}
        finally{PropVariantClear(ref value);}
    }
    [ComImport,Guid("886D8EEB-8CF2-4446-8D02-CDBA1DBDCF99"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IPropertyStore
    {
        [PreserveSig] int GetCount(out uint count);
        [PreserveSig] int GetAt(uint index,out PropertyKey key);
        [PreserveSig] int GetValue(ref PropertyKey key,out PropVariant value);
    }
    [StructLayout(LayoutKind.Sequential,Pack=4)]
    private struct PropertyKey(string format,uint pid)
    {
        public Guid Format=new(format);
        public uint Pid=pid;
    }
    // PROPVARIANT is 24 bytes on both x64 and ARM64. Read only VT_LPWSTR.
    [StructLayout(LayoutKind.Explicit,Size=24)]
    private struct PropVariant
    {
        [FieldOffset(0)] public ushort Type;
        [FieldOffset(8)] public IntPtr Text;
    }
    [DllImport("shell32.dll",CharSet=CharSet.Unicode,ExactSpelling=true)]
    private static extern int SHGetPropertyStoreFromParsingName(string name,IntPtr context,uint flags,ref Guid iid,out IPropertyStore store);
    [DllImport("ole32.dll",ExactSpelling=true)]private static extern int PropVariantClear(ref PropVariant value);
}
