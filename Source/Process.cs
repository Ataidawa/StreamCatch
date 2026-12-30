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

 static string Quote(string s){return "\""+Regex.Replace(s,@"(\\+)$","$1$1").Replace("\"","\\\"")+"\"";}
 static string Get(Map m,string key){object o;return m.TryGetValue(key,out o)?Convert.ToString(o):"";}
 bool busy,parsed,stopped,publicFormats,subtitleLoginRequired;
 Process current;
 void Cancel(){
  stopped=true;Status.Text="正在取消…";
  try{if(current!=null&&!current.HasExited)Process.Start(new ProcessStartInfo(Path.Combine(Environment.SystemDirectory,"taskkill.exe"),"/T /F /PID "+current.Id){UseShellExecute=false,CreateNoWindow=true});}catch{}
 }
 void Reset(){
  subtitleLoginRequired=false;publicFormats=false;parsed=false;Info.Visibility=Cover.Visibility=Visibility.Collapsed;Languages.Children.Clear();Subs.IsChecked=false;Subs.IsEnabled=false;
  SubHint.Text="解析后可多选人工字幕   ·   独立 SRT";Status.Text="输入单个视频链接后点击解析";Start.Content="解析链接";Bar.Value=0;
 }
 void Busy(bool b,string message){
  busy=b;Folder.IsEnabled=Open.IsEnabled=!b;Input.IsEnabled=Choices.IsEnabled=Browse.IsEnabled=Settings.IsEnabled=!b;
  Start.Content=b?"取消":parsed?"开始下载":"解析链接";Status.Text=message;Bar.IsIndeterminate=b;
  if(b){stopped=false;Bar.Value=0;Log.Clear();}
 }
 void Error(Exception e){
  Busy(false,stopped?"已取消":e.Message);Log.AppendText("\n"+e.Message+"\n");
 }
 static ProcessStartInfo Cmd(string file,params string[] args){
  return new ProcessStartInfo(file,string.Join(" ",args.Select(Quote))){WorkingDirectory=bin,UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true,RedirectStandardError=true,StandardOutputEncoding=Encoding.UTF8,StandardErrorEncoding=Encoding.UTF8};
 }
 async Task<string> Yt(string stage,params string[] options){
  var a=new List<string>{"--ignore-config","--encoding","utf-8","--no-playlist","--playlist-items","1","--no-color","--newline","--windows-filenames","--ffmpeg-location",bin,"--js-runtimes","deno:"+Path.Combine(bin,"deno.exe"),"--socket-timeout","20"};
  var proxy=await MediaProxy();if(stopped)throw new OperationCanceledException();if(proxy!=null)a.AddRange(new[]{"--proxy",proxy});
  string host=new Uri(Url.Text.Trim()).Host;
  bool bili=host=="bilibili.com" || host.EndsWith(".bilibili.com") || host=="b23.tv";
  string sessionFile=null;
  try{
   if(bili && c.CookieBrowser=="official"){
    if(!File.Exists(SessionPath))throw new IOException("请在设置中重新扫码登录。");
    string session=Encoding.UTF8.GetString(System.Security.Cryptography.ProtectedData.Unprotect(File.ReadAllBytes(SessionPath),null,System.Security.Cryptography.DataProtectionScope.CurrentUser));
    sessionFile=Path.GetTempFileName();
    File.WriteAllLines(sessionFile,new[]{"# Netscape HTTP Cookie File",".bilibili.com\tTRUE\t/\tTRUE\t0\tSESSDATA\t"+session},new UTF8Encoding(false));
    a.AddRange(new[]{"--cookies",sessionFile});
   }else if(bili && !publicFormats && new[]{"chrome","edge","firefox"}.Contains(c.CookieBrowser)){
    a.AddRange(new[]{"--cookies-from-browser",c.CookieBrowser});
   }else if(bili && !string.IsNullOrEmpty(c.CookiePath)){
    if(!File.Exists(c.CookiePath))throw new IOException("找不到已选的 Cookie 文件，请在设置中重新选择。");
    var lines=File.ReadLines(c.CookiePath).Where(line=>{
     string[] fields=line.Replace("#HttpOnly_","").Split('\t');
     return fields.Length==7 && fields[0].TrimStart('.').Equals("bilibili.com",StringComparison.OrdinalIgnoreCase) && fields[5]=="SESSDATA" && fields[6].Length>0;
    }).ToArray();
    if(lines.Length==0)throw new IOException("文件中没有哔哩哔哩的 SESSDATA，请选择已登录账号的 Netscape 格式 Cookie 文件。");
    sessionFile=Path.GetTempFileName();
    File.WriteAllLines(sessionFile,new[]{"# Netscape HTTP Cookie File"}.Concat(lines),new UTF8Encoding(false));
    a.AddRange(new[]{"--cookies",sessionFile});
   }
  a.AddRange(options);a.Add("--");a.Add(Url.Text.Trim());
  var si=Cmd(Path.Combine(bin,"yt-dlp.exe"),a.ToArray());
  foreach(string k in new[]{"HTTP_PROXY","HTTPS_PROXY","ALL_PROXY","NO_PROXY"})si.EnvironmentVariables.Remove(k);
  if(stopped)throw new OperationCanceledException();
  using(var p=Process.Start(si)){
   current=p;
   try{
    var err=p.StandardError.ReadToEndAsync();string data="";
    if(stage==null)data=await p.StandardOutput.ReadToEndAsync();
    else{
     string line;while((line=await p.StandardOutput.ReadLineAsync())!=null){
      if(line.StartsWith("P|")){
       string[] parts=line.Split('|');double percent;
       if(parts.Length>=4&&double.TryParse(parts[1].Trim().TrimEnd('%'),System.Globalization.NumberStyles.Float,System.Globalization.CultureInfo.InvariantCulture,out percent)){
        Bar.IsIndeterminate=false;Bar.Value=percent;Status.Text=stage+"   "+parts[1]+"    "+parts[2]+"    剩余 "+parts[3];
       }
      }else{Log.AppendText(line+"\n");Log.ScrollToEnd();}
     }
    }
    string msg=(await err).Trim();await Task.Run(()=>p.WaitForExit());
    if(stage==null && bili)subtitleLoginRequired=msg.IndexOf("Subtitles are only available when logged in",StringComparison.OrdinalIgnoreCase)>=0;
    if(msg!="")Log.AppendText(msg+"\n");
    if(stopped)throw new OperationCanceledException();
    if(p.ExitCode!=0 && bili && !string.IsNullOrEmpty(c.CookieBrowser) &&
       Regex.IsMatch(msg,"cookie database|decrypt|DPAPI|cookies database|could not find.*profile",RegexOptions.IgnoreCase))
     {
     if(stage==null && !publicFormats){
      publicFormats=true;Log.AppendText("浏览器登录态不可用，正在查询公开画质。\n");
      return await Yt(null,options);
     }
     throw new Exception("浏览器登录态不可用。请到设置中选择「官网扫码登录」，然后重新解析。");
    }
    if(p.ExitCode!=0)throw new Exception(msg==""?"操作失败，请查看日志":msg.Split('\n').Last().Substring(0,Math.Min(220,msg.Split('\n').Last().Length)));
    return data;
   }finally{current=null;}
  }
  }finally{if(sessionFile!=null)File.Delete(sessionFile);}
 }
}
