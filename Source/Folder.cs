using System;
using System.Runtime.InteropServices;
static class Picker {
 [ComImport,Guid("d57c7288-d4ad-4768-be02-9d969532d960"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
 interface Dialog {
  [PreserveSig] int Show(IntPtr owner);
  void SetFileTypes(); void SetIndex(); void GetIndex(); void Advise(); void Unadvise();
  void SetOptions(uint flags); void GetOptions(out uint flags);
  void SetDefaultFolder(); void SetFolder(Item folder); void GetFolder(); void GetSelection();
  void SetName(); void GetName(); void SetTitle([MarshalAs(UnmanagedType.LPWStr)]string title);
  void SetOkButtonLabel([MarshalAs(UnmanagedType.LPWStr)]string text); void SetLabel();
  void GetResult(out Item item);
 }
 [ComImport,Guid("43826D1E-E718-42EE-BC55-A1E261C37BFE"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
 interface Item {
  void Bind(); void Parent(); void GetDisplayName(uint format, [MarshalAs(UnmanagedType.LPWStr)]out string path);
 }
 [DllImport("shell32.dll",CharSet=CharSet.Unicode,ExactSpelling=true)]
 static extern int SHCreateItemFromParsingName(string path,IntPtr ctx,ref Guid id,out Item item);
 public static string Choose(IntPtr hwnd,string current) {
  var d=(Dialog)Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid("DC1C5A9C-E88A-4DDE-A5A1-60F82A20AEF7")));
  try {
   uint flags; d.GetOptions(out flags); d.SetOptions(flags|0x60|0x800);
   d.SetTitle("选择视频、音频和字幕的保存位置"); d.SetOkButtonLabel("选择文件夹");
   Item f; Guid id=typeof(Item).GUID;
   if(System.IO.Directory.Exists(current)&&SHCreateItemFromParsingName(current,IntPtr.Zero,ref id,out f)==0) d.SetFolder(f);
   int hr=d.Show(hwnd); if(hr==unchecked((int)0x800704C7)) return null;
   Marshal.ThrowExceptionForHR(hr); d.GetResult(out f); string path; f.GetDisplayName(0x80058000,out path); return path;
  } finally { Marshal.FinalReleaseComObject(d); }
 }
}
