using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Interop;
using System.Windows.Markup;
using System.Web.Script.Serialization;
using Microsoft.Win32;
using Map=System.Collections.Generic.Dictionary<string,object>;
partial class App {

 void Prepare(){
#if BUNDLE
  bin=Path.Combine(Path.GetDirectoryName(config),"tools-v1");
  Directory.CreateDirectory(bin);
  if(tools.All(n=>File.Exists(Path.Combine(bin,n+".exe"))))return;
  using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream("tools.zip"))
  using(var zip=new System.IO.Compression.ZipArchive(stream)){
   foreach(var n in tools){
    string file=Path.Combine(bin,n+".exe");
    if(File.Exists(file))continue;
    string tmp=file+"."+Guid.NewGuid()+".tmp";
    try{
     var entry=zip.GetEntry(n+".exe");
     using(var input=entry.Open())using(var output=File.Create(tmp)){
      input.CopyTo(output);if(output.Length!=entry.Length)throw new IOException("组件解压失败");
     }
     try{File.Move(tmp,file);}catch(IOException){if(!File.Exists(file))throw;}
    }finally{if(File.Exists(tmp))File.Delete(tmp);}
   }
  }
#endif
 }
}
