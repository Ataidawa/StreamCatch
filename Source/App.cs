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
 async void Analyze(){
  if(busy)return;
  string url=Url.Text.Trim();Uri u;
  if(!Uri.TryCreate(url,UriKind.Absolute,out u)||!(u.Scheme=="http"||u.Scheme=="https")||Regex.IsMatch(url,"[\\s\"]")){Status.Text="请输入一个有效的 HTTP 或 HTTPS 视频链接";return;}
  Reset();Busy(true,"正在解析视频信息…");
  try{
   var m=Json().Deserialize<Map>(await Yt(null,"-J","-f","bv*+ba/b","--flat-playlist","--simulate","--write-subs","--no-write-auto-subs"));
   Populate(m);parsed=true;Busy(false,publicFormats?"已按未登录状态解析。会员画质请到设置中选择「官网扫码登录」。":"已解析，请选择下载内容");
   string pic=Get(m,"thumbnail"),proxy=Proxy();
   if(Uri.TryCreate(pic,UriKind.Absolute,out u)&&(u.Scheme=="http"||u.Scheme=="https")){
    try{
     byte[] bytes=await Task.Run(()=>Fetch(pic,proxy,true));
     if(url!=Url.Text.Trim()||!parsed)return;
     var image=new BitmapImage();image.BeginInit();image.CacheOption=BitmapCacheOption.OnLoad;image.DecodePixelWidth=260;image.StreamSource=new MemoryStream(bytes);image.EndInit();Cover.Source=image;Cover.Visibility=Visibility.Visible;
    }catch{}
   }
  }catch(Exception e){Error(e);}
 }
 static double Positive(Map stream,string field){
  object value;
  if(!stream.TryGetValue(field,out value)||value==null)return 0;
  double number;
  return double.TryParse(Convert.ToString(value,System.Globalization.CultureInfo.InvariantCulture),
   System.Globalization.NumberStyles.Float,System.Globalization.CultureInfo.InvariantCulture,out number)&&number>0?number:0;
 }
 static string FormatSummary(Map metadata){
  var formats=metadata.ContainsKey("requested_formats")?metadata["requested_formats"] as System.Collections.IEnumerable:null;
  var streams=formats==null?new List<Map>():formats.OfType<Map>().ToList();
  if(streams.Count==0)streams.Add(metadata);
  var video=streams.FirstOrDefault(x=>Get(x,"vcodec")!="none" && (Positive(x,"height")>0||Get(x,"vcodec")!=""));
  var audio=streams.FirstOrDefault(x=>Get(x,"acodec")!="" && Get(x,"acodec")!="none");
  var parts=new List<string>();
  if(video!=null){
   string resolution=Positive(video,"height")>0?Positive(video,"height")+"p":Get(video,"resolution");
   parts.Add((Get(video,"ext").ToUpperInvariant()+" "+resolution).Trim());
  }
  if(audio!=null){
   string codec=Get(audio,"acodec");
   if(codec.StartsWith("mp4a.40."))codec="AAC";
   if(codec=="opus")codec="Opus";
   double rate=Positive(audio,"abr");
   if(rate==0 && Get(audio,"vcodec")=="none")rate=Positive(audio,"tbr");
   parts.Add(codec+(rate>0?" "+Math.Round(rate)+" kbps":""));
  }
  bool estimated=false;double total=0;
  foreach(var stream in streams){
   double bytes=Positive(stream,"filesize");
   if(bytes==0){estimated=true;bytes=Positive(stream,"filesize_approx");}
   if(bytes==0){total=0;break;}
   total+=bytes;
  }
  string summary=string.Join(" + ",parts.Where(x=>x.Length>0));
  if(total>0)summary+=(summary.Length>0?"   ·   ":"")+"源流"+(estimated?"约 ":" ")+(total/1048576).ToString("0.##")+" MiB";
  return summary;
 }
 void Populate(Map m){
  if(m.ContainsKey("entries"))throw new Exception("暂不支持列表或频道，请粘贴单个视频链接");
  Title.Text=Get(m,"title");Title.ToolTip=Title.Text;
  Details.Text=string.Join("   ·   ",new[]{Get(m,"extractor_key"),Get(m,"uploader"),FormatSummary(m)}.Where(s=>s!=""));
  Details.ToolTip=Details.Text;
  Info.Visibility=Visibility.Visible;
  Map tracks=m.ContainsKey("subtitles")?m["subtitles"] as Map:null;
  if(tracks!=null)foreach(var entry in tracks.OrderBy(x=>x.Key)){
   string key=entry.Key;
   if(key=="live_chat"||key=="danmaku"||key.StartsWith("ai-")||!Regex.IsMatch(key,@"^[\w.-]+$"))continue;
   var items=entry.Value as System.Collections.IList;
   if(items==null||items.Count==0||items.OfType<Map>().Any(t=>Regex.IsMatch(Get(t,"url"),@"[?&](tlang=|kind=asr)")||Regex.IsMatch(Get(t,"name"),"自动生成|自动翻译|auto-generated|auto-translated",RegexOptions.IgnoreCase)))continue;
   string name=Get((Map)items[0],"name");
   if(name=="")try{name=System.Globalization.CultureInfo.GetCultureInfo(key).DisplayName;}catch{name=key;}
   Languages.Children.Add(new CheckBox{Content=name==key?key:name+" ("+key+")",Tag=key,IsChecked=Regex.IsMatch(key,@"^(zh|en)(-|$)")});
  }
  Subs.IsEnabled=Languages.Children.Count>0;Languages.Visibility=Visibility.Collapsed;
  SubHint.Text=Languages.Children.Count==0 && subtitleLoginRequired?"字幕需要登录 · 请在设置中扫码后重新解析":Languages.Children.Count>0?Languages.Children.Count+" 种人工字幕可选   ·   独立 SRT":"未发现可用的人工字幕";
 }
 string[] Options(string stage,string[] langs){
  var a=new List<string>{"--no-overwrites","--progress","--progress-template","download:P|%(progress._percent_str)s|%(progress._speed_str)s|%(progress._eta_str)s","--progress-delta","0.3","-P",c.Folder,"-o","%(title).110B [%(id).48B]"+(stage=="视频" && Merge.IsChecked!=true?" - Video":stage=="音频"?" - Audio":stage=="MP3"||stage=="WAV"?" - "+stage:"")+".%(ext)s"};
  if(stage=="视频")a.AddRange(new[]{"-f",Merge.IsChecked==true?"bv*+ba/b":"bv/b","--merge-output-format","mp4/mkv","--remux-video","mp4>mp4/mkv"});
  else if(stage!="字幕")a.AddRange(new[]{"-f","ba/b","-x","--audio-format",stage=="音频"?"best":stage.ToLowerInvariant(),"--audio-quality","0"});
  else a.AddRange(new[]{"--skip-download","--write-subs","--no-write-auto-subs","--sub-langs",string.Join(",",langs.Select(Regex.Escape)),"--sub-format","srt/vtt/ass/ttml/best","--convert-subs","srt"});
  return a.ToArray();
 }
 async void Download(){
  var stages=new List<string>();
  if(Video.IsChecked==true)stages.Add("视频");if(Audio.IsChecked==true){stages.Add("音频");if(Mp3.IsChecked==true)stages.Add("MP3");if(Wav.IsChecked==true)stages.Add("WAV");}if(Subs.IsChecked==true)stages.Add("字幕");
  var langs=Languages.Children.OfType<CheckBox>().Where(b=>b.IsChecked==true).Select(b=>(string)b.Tag).ToArray();
  if(stages.Count==0){Status.Text="请至少选择一项内容";return;}
  if(stages.Contains("字幕")&&langs.Length==0){Status.Text="请勾选字幕语言";return;}
  if(!CommitFolder())return;
  Busy(true,"准备下载…");
  try{
   foreach(string stage in stages){
    string label=stage+"  "+(stages.IndexOf(stage)+1)+"/"+stages.Count;
    Bar.IsIndeterminate=true;Status.Text=label+"   正在准备…";await Yt(label,Options(stage,langs));
   }
   Busy(false,"已完成 · "+string.Join("、",stages)+"（已有文件将跳过）");Bar.Value=100;
  }catch(Exception e){Error(e);}
 }
 static byte[] Fetch(string url,string proxy,bool image){
  if(proxy==null){
   Uri uri=new Uri(url);var sys=WebRequest.GetSystemWebProxy();
   proxy=sys.IsBypassed(uri)?"":sys.GetProxy(uri).AbsoluteUri;
  }
  if(proxy.StartsWith("socks5:"))proxy="socks5h:"+proxy.Substring(7);
  var si=Cmd(Path.Combine(Environment.SystemDirectory,"curl.exe"),"-q","-fsSL","--max-time","18","--max-filesize",image?"5242880":"2097152","--proto","=https,http","--proxy",proxy,"--noproxy","","-A","Shiliu/1.0","--",url);
  using(var p=Process.Start(si))using(var buf=new MemoryStream()){
   var err=p.StandardError.ReadToEndAsync();p.StandardOutput.BaseStream.CopyTo(buf);p.WaitForExit();
   if(p.ExitCode!=0)throw new Exception(err.Result.Trim());return buf.ToArray();
  }
 }
 string[] pages={"https://github.com/yt-dlp/yt-dlp/releases","https://github.com/denoland/deno/releases","https://www.gyan.dev/ffmpeg/builds/"};
 string[] feeds={"https://api.github.com/repos/yt-dlp/yt-dlp/releases/latest","https://api.github.com/repos/denoland/deno/releases/latest","https://www.gyan.dev/ffmpeg/builds/release-version"};
 string[] tools={"yt-dlp","deno","ffmpeg","ffplay","ffprobe"};
 bool update;
 static string Number(string s){return Regex.Match(s,@"\d+\.\d+(?:\.\d+){0,2}").Value;}
 static Version V(string s){return new Version(s+string.Concat(Enumerable.Repeat(".0",3-s.Count(x=>x=='.'))));}
 async Task<string> UpdateEngine(string proxy,string version){
  string work=Path.Combine(bin,"update-"+Guid.NewGuid().ToString("N"));
  Directory.CreateDirectory(work);
  string original=Path.Combine(bin,"yt-dlp.exe"),candidate=Path.Combine(work,"yt-dlp.exe");
  try{
   File.Copy(original,candidate);
   var args=new List<string>{"--ignore-config","--socket-timeout","25","--update-to","stable@"+version};
   if(proxy!=null)args.AddRange(new[]{"--proxy",proxy});
   using(var process=Process.Start(Cmd(candidate,args.ToArray()))){
    var output=process.StandardOutput.ReadToEndAsync();var errors=process.StandardError.ReadToEndAsync();
    await Task.WhenAll(output,errors);await Task.Run(()=>process.WaitForExit());
    if(process.ExitCode!=0)throw new IOException("官方更新器未能获取新版");
   }
   using(var probe=Process.Start(Cmd(candidate,"--version"))){
    string actual=(await probe.StandardOutput.ReadToEndAsync()).Trim();probe.WaitForExit();
    if(probe.ExitCode!=0 || actual!=version)throw new IOException("新版版本验证失败");
   }
   while(busy)await Task.Delay(1000);
   File.Replace(candidate,original,null);
   return version;
  }finally{try{Directory.Delete(work,true);}catch(IOException){}}
 }
 async void Updates(bool force,string proxy){
  if(!Check.IsEnabled)return;Check.IsEnabled=false;update=false;
  await Task.WhenAll(Enumerable.Range(0,3).Select(async j=>{
   string error=null;
   if(force||c.Latest[j]==null||(DateTime.UtcNow-c.Checked[j]).TotalDays>=(j==0?1:7)){
    try{
     string raw=Encoding.UTF8.GetString(await Task.Run(()=>Fetch(feeds[j],proxy,false)));
     string n=Number(j==2?raw:Get(Json().Deserialize<Map>(raw),"tag_name"));
     V(n);c.Latest[j]=n;c.Checked[j]=DateTime.UtcNow;
    }catch(Exception ex){error=ex.Message;}
   }
   for(int i=j;i<(j==2?5:j+1);i++){
    var t=(TextBlock)w.FindName("Ver"+i);
    try{
     string local=await Task.Run(()=>Local(i));string remote=c.Latest[j];
     bool newer=remote!=null&&V(remote)>V(local);if(i==0 && newer && error==null){
      t.Text=local+" · 正在准备更新";
      try{local=await UpdateEngine(proxy,remote);newer=false;}
      catch(Exception ex){t.Text=local+" · 自动更新失败";t.ToolTip=ex.Message;update=true;continue;}
     }
     update|=newer;
     t.Text=local+(newer?"   →   "+remote+" 可更新":error!=null?"   ·   检查失败":"   ·   已是最新");
     t.ToolTip=error??"上次检查 "+c.Checked[j].ToLocalTime();
    }catch(Exception ex){t.Text="未能读取本地版本";t.ToolTip=ex.Message;}
   }
  }));
  Persist();Check.IsEnabled=true;if(Home.IsVisible)Settings.Content=update?"设置 · 有更新":"设置";
 }
 string Local(int i){
  using(var p=Process.Start(Cmd(Path.Combine(bin,tools[i]+".exe"),i<2?"--version":"-version"))){
   string line=p.StandardOutput.ReadToEnd().Split('\n')[0];p.WaitForExit();return Number(line);
  }
 }
}


