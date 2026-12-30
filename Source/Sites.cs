using System;
using System.Diagnostics;
using System.Globalization;
using System.Net;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Threading.Tasks;
using System.Linq;

partial class App {
 sealed class SiteResult {
  public string Label;
  public int Milliseconds;
  public bool Success;
  public bool Proxied;
 }
 static SiteResult Probe(string url,string configured){
  var result=new SiteResult();
  try {
   var target=new Uri(url);
   if(configured==null){
    var system=WebRequest.GetSystemWebProxy();
    configured=system.IsBypassed(target)?"":system.GetProxy(target).AbsoluteUri;
   }
   result.Proxied=configured.Length>0;
   if(configured.StartsWith("socks5:"))configured="socks5h:"+configured.Substring(7);
   var args=Cmd(System.IO.Path.Combine(Environment.SystemDirectory,"curl.exe"),"-q","-sSL","--max-redirs","5","--max-time","15","--proxy",configured,"--noproxy","","-A","Mozilla/5.0","-o","NUL","-w","%{http_code} %{time_starttransfer}","--",url);
   using(var p=Process.Start(args)){
    var errors=p.StandardError.ReadToEndAsync();
    var fields=p.StandardOutput.ReadToEnd().Trim().Split(' ');
    p.WaitForExit();
    int status; double seconds;
    if(fields.Length!=2||!int.TryParse(fields[0],out status)||!double.TryParse(fields[1],NumberStyles.Float,CultureInfo.InvariantCulture,out seconds))throw new Exception("无法读取响应");
    result.Milliseconds=(int)Math.Round(seconds*1000);
    result.Success=p.ExitCode==0 && status>=200 && status<400;
    result.Label=p.ExitCode!=0?"连接失败 · curl "+p.ExitCode:result.Success?"正常":"访问受限或异常";
    if(status!=0)result.Label+=" · HTTP "+status+" · "+result.Milliseconds+" ms";
   }
  }catch(Exception e){result.Label=e.Message;}
  result.Label=(result.Proxied?"代理":"直连")+" · "+result.Label;
  return result;
 }
 const string BiliHome="https://www.bilibili.com/";
 static string ResolveRoute(string configured,string url){
  if(configured!=null)return configured;
  var target=new Uri(url);var system=WebRequest.GetSystemWebProxy();
  return system.IsBypassed(target)?"":system.GetProxy(target).AbsoluteUri;
 }
 string RememberRoute(string route,SiteResult normal,SiteResult direct){
  if(!normal.Success && !direct.Success){c.RouteKey=null;Persist();return null;}
  c.BiliProxy=direct.Success && (!normal.Success || direct.Milliseconds<=normal.Milliseconds)?"":route;
  c.RouteKey=route;c.RouteTime=DateTime.UtcNow;Persist();return c.BiliProxy;
 }
 async Task<string> MediaProxy(){
  var configured=Proxy();
  string host=new Uri(Url.Text.Trim()).Host;
  if(!(host=="bilibili.com" || host.EndsWith(".bilibili.com") || host=="b23.tv" || host.EndsWith(".b23.tv")))return configured;
  string route=await Task.Run(()=>ResolveRoute(configured,BiliHome));
  if(route!=""){
   if(c.RouteKey!=route || (DateTime.UtcNow-c.RouteTime).TotalMinutes>=30){
    Status.Text="正在比较哔哩哔哩直连与代理…";
    var times=await Task.WhenAll(Task.Run(()=>Probe(BiliHome,route)),Task.Run(()=>Probe(BiliHome,"")));
    RememberRoute(route,times[0],times[1]);
   }
   if(c.RouteKey==route)route=c.BiliProxy;
  }
  Log.AppendText("哔哩哔哩 · "+(route==""?"直连":"代理")+"\n");return route;
 }
 Grid SiteRow(StackPanel panel,params string[] labels){
  var row=new Grid{Margin=new Thickness(4,4,4,4)};
  foreach(double width in new[]{1.6,1,1,1})row.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(width,GridUnitType.Star)});
  for(int i=0;i<labels.Length;i++){
   var cell=new TextBlock{Text=labels[i],VerticalAlignment=VerticalAlignment.Center};
   Grid.SetColumn(cell,i);row.Children.Add(cell);
  }
  panel.Children.Add(row);return row;
 }
 async Task TestSites(){
  string proxy;
  try{proxy=Proxy();}catch(Exception e){Result.Text=e.Message;return;}
  Test.IsEnabled=false;
  string[] names={"YouTube","哔哩哔哩","哔哩哔哩","Vimeo","TikTok","Dailymotion"};
  string[] hosts={"www.youtube.com","www.bilibili.com","www.bilibili.com","vimeo.com","www.tiktok.com","www.dailymotion.com"};
  var panel=(StackPanel)w.FindName("SiteRows");panel.Children.Clear();
  var header=SiteRow(panel,"网站","线路","连接状态","首字节耗时");
  foreach(TextBlock cell in header.Children)cell.FontWeight=FontWeights.Bold;
  var rows=names.Select(n=>SiteRow(panel,n,"…","检测中","—")).ToArray();
  Result.Text="";var results=new SiteResult[rows.Length];
  try{
   var route=await Task.Run(()=>ResolveRoute(proxy,BiliHome));
   await Task.WhenAll(Enumerable.Range(0,rows.Length).Select(async i=>{
    var r=await Task.Run(()=>Probe("https://"+hosts[i]+"/",i==2?"":i==1?route:proxy));
    results[i]=r;var cells=rows[i].Children;
    ((TextBlock)cells[1]).Text=r.Proxied?"代理":"直连";
    var state=(TextBlock)cells[2];state.Text=r.Success?"✓ 正常":"× 失败";state.FontWeight=FontWeights.Bold;
    state.Foreground=r.Success?Brushes.SeaGreen:Brushes.IndianRed;
    rows[i].ToolTip=r.Label;
    var latency=(TextBlock)cells[3];
    cells.Remove(latency);
    bool slow=r.Milliseconds>=400;
    var color=!r.Success?Color.FromRgb(194,45,60):slow?Color.FromRgb(255,165,26):
      r.Milliseconds>=250?Color.FromRgb(21,102,198):Color.FromRgb(0,130,66);
    latency.Text=r.Success?r.Milliseconds+" ms":"失败";
    latency.Foreground=r.Success && slow?Brushes.Black:Brushes.White;
    latency.TextAlignment=TextAlignment.Center;
    var badge=new Border{CornerRadius=new CornerRadius(11),Background=new SolidColorBrush(color),
      Child=latency,MinWidth=72,Padding=new Thickness(8,2,8,2),HorizontalAlignment=HorizontalAlignment.Left};
    Grid.SetColumn(badge,3);cells.Add(badge);
   }));
   var selected=RememberRoute(route,results[1],results[2]);
   Result.Text=selected==null?"哔哩哔哩两条线路均失败，下次解析时重测。":"哔哩哔哩解析和下载将使用"+(selected==""?"直连":"代理");
  }catch(Exception e){Result.Text=e.Message;}finally{Test.IsEnabled=true;}
 }
}
