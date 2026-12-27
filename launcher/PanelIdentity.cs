using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Interop;
using System.Windows;

// A desktop link may have its own icon. Give the panel a separate taskbar
// identity before it is shown so the shell can group it by the portrait.
internal static class PanelIdentity {
    [StructLayout(LayoutKind.Sequential, Pack=4)]
    struct Key {
        public Guid fmtid;
        public uint pid;
        public Key(uint id) { fmtid=new Guid("9F4C2855-9F79-4B39-A8D0-E1D42DE1D5F3");pid=id; }
    }
    [StructLayout(LayoutKind.Explicit, Size=24)]
    struct Value {
        [FieldOffset(0)] public ushort vt;
        [FieldOffset(8)] public IntPtr data;
    }
    [ComImport, Guid("886D8EEB-8CF2-4446-8D02-CDBA1DBDCF99"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IPropertyStore {
        void GetCount(out uint count);
        void GetAt(uint i,out Key key);
        void GetValue(ref Key key,out Value value);
        void SetValue(ref Key key,ref Value value);
        void Commit();
    }
    [DllImport("shell32.dll", PreserveSig=false)]
    static extern void SHGetPropertyStoreForWindow(IntPtr hwnd,ref Guid iid,[MarshalAs(UnmanagedType.Interface)]out IPropertyStore store);
    static void Set(IPropertyStore store,uint id,string text) {
        var key=new Key(id);
        var value=new Value();
        if(text!=null){
            value.vt=31; // VT_LPWSTR
            value.data=Marshal.StringToCoTaskMemUni(text);
        }
        try { store.SetValue(ref key,ref value); }
        finally { if(value.data!=IntPtr.Zero)Marshal.FreeCoTaskMem(value.data); }
    }
    internal static void Attach(Window window,string root){
        window.SourceInitialized+=delegate{
            var handle=new WindowInteropHelper(window).Handle;
            var iid=typeof(IPropertyStore).GUID;
            IPropertyStore store;
            try {
                SHGetPropertyStoreForWindow(handle,ref iid,out store);
            } catch(COMException){return;}
            try{
                Set(store,2,"\""+System.Reflection.Assembly.GetExecutingAssembly().Location+"\"");
                Set(store,3,Path.Combine(root,@"assets\icons\Twinkle-Knot.ico")+",0");
                Set(store,4,"Astra Wallpaper");
                Set(store,5,"AstraWallpaper.Twinkle.Panel");
            }catch(COMException){ /* WPF Window.Icon remains available. */ }
            finally{ Marshal.ReleaseComObject(store); }
            window.Closing+=delegate(object sender,System.ComponentModel.CancelEventArgs e){
                if(e.Cancel)return;
                IPropertyStore props;
                try{
                    SHGetPropertyStoreForWindow(handle,ref iid,out props);
                    try{ foreach(uint id in new uint[]{5,4,3,2})Set(props,id,null); }
                    finally{Marshal.ReleaseComObject(props);}
                }catch(COMException){}
            };
        };
    }
}
