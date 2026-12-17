using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;

// Use the Explorer picker so the user can paste a path or browse Quick Access.
static class FolderPicker {
    [ComImport,Guid("DC1C5A9C-E88A-4DDE-A5A1-60F82A20AEF7")]
    class OpenDialog {}
    [ComImport,Guid("42F85136-DB7E-439C-85F1-E4075D135FC8"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IFileDialog {
        [PreserveSig] int Show(IntPtr owner);
        void SetFileTypes(uint count,IntPtr specs);
        void SetFileTypeIndex(uint i);
        void GetFileTypeIndex(out uint i);
        void Advise(IntPtr events,out uint cookie);
        void Unadvise(uint cookie);
        void SetOptions(uint options);
        void GetOptions(out uint options);
        void SetDefaultFolder(IShellItem folder);
        void SetFolder(IShellItem folder);
        void GetFolder(out IShellItem folder);
        void GetCurrentSelection(out IShellItem item);
        void SetFileName([MarshalAs(UnmanagedType.LPWStr)]string name);
        void GetFileName(out IntPtr name);
        void SetTitle([MarshalAs(UnmanagedType.LPWStr)]string title);
        void SetOkButtonLabel([MarshalAs(UnmanagedType.LPWStr)]string text);
        void SetFileNameLabel([MarshalAs(UnmanagedType.LPWStr)]string text);
        void GetResult(out IShellItem item);
    }
    [ComImport,Guid("43826D1E-E718-42EE-BC55-A1E261C37BFE"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IShellItem {
        void BindToHandler(IntPtr context,ref Guid handler,ref Guid iid,out IntPtr result);
        void GetParent(out IShellItem parent);
        void GetDisplayName(uint kind,[MarshalAs(UnmanagedType.LPWStr)]out string name);
    }
    [DllImport("shell32.dll",CharSet=CharSet.Unicode,ExactSpelling=true)]
    static extern int SHCreateItemFromParsingName(string path,IntPtr context,ref Guid iid,out IShellItem item);

    public static string Choose(Window owner,string current,bool test=false){
        var dialog=(IFileDialog)new OpenDialog();
        IShellItem initial=null,result=null;
        try{
            uint options;
            dialog.GetOptions(out options);
            dialog.SetOptions(options|0x20u|0x40u|0x800u); // folder, filesystem, existing path
            dialog.SetTitle("Choose a picture folder");
            dialog.SetOkButtonLabel("Open folder");
            var iid=typeof(IShellItem).GUID;
            if(String.IsNullOrEmpty(current))current=Environment.GetFolderPath(Environment.SpecialFolder.MyPictures);
            if(SHCreateItemFromParsingName(current,IntPtr.Zero,ref iid,out initial)==0)dialog.SetFolder(initial);
            if(test)dialog.GetFolder(out result);
            else{
                int code=dialog.Show(new WindowInteropHelper(owner).Handle);
                if(code==unchecked((int)0x800704C7))return null;
                Marshal.ThrowExceptionForHR(code);
                dialog.GetResult(out result);
            }
            string path;
            result.GetDisplayName(0x80058000,out path);
            return path;
        }finally{
            if(result!=null)Marshal.ReleaseComObject(result);
            if(initial!=null)Marshal.ReleaseComObject(initial);
            Marshal.ReleaseComObject(dialog);
        }
    }
}
