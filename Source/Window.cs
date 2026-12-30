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
Button Settings {get{return (Button)w.FindName("Settings");}}
TextBlock Heading {get{return (TextBlock)w.FindName("Heading");}}
StackPanel Home {get{return (StackPanel)w.FindName("Home");}}
StackPanel Input {get{return (StackPanel)w.FindName("Input");}}
TextBlock ProxyHint {get{return (TextBlock)w.FindName("ProxyHint");}}
TextBox Url {get{return (TextBox)w.FindName("Url");}}
DockPanel Info {get{return (DockPanel)w.FindName("Info");}}
Image Cover {get{return (Image)w.FindName("Cover");}}
TextBlock Title {get{return (TextBlock)w.FindName("Title");}}
TextBlock Details {get{return (TextBlock)w.FindName("Details");}}
StackPanel Choices {get{return (StackPanel)w.FindName("Choices");}}
CheckBox Video {get{return (CheckBox)w.FindName("Video");}}
CheckBox Audio {get{return (CheckBox)w.FindName("Audio");}}
CheckBox Merge {get{return (CheckBox)w.FindName("Merge");}}
CheckBox Mp3 {get{return (CheckBox)w.FindName("Mp3");}}
CheckBox Wav {get{return (CheckBox)w.FindName("Wav");}}
CheckBox Subs {get{return (CheckBox)w.FindName("Subs");}}
TextBlock SubHint {get{return (TextBlock)w.FindName("SubHint");}}
WrapPanel Languages {get{return (WrapPanel)w.FindName("Languages");}}
TextBox Folder {get{return (TextBox)w.FindName("Folder");}}
TextBlock Status {get{return (TextBlock)w.FindName("Status");}}
ProgressBar Bar {get{return (ProgressBar)w.FindName("Bar");}}
Button Start {get{return (Button)w.FindName("Start");}}
TextBox Log {get{return (TextBox)w.FindName("Log");}}
StackPanel Prefs {get{return (StackPanel)w.FindName("Prefs");}}
RadioButton Auto {get{return (RadioButton)w.FindName("Auto");}}
RadioButton Custom {get{return (RadioButton)w.FindName("Custom");}}
StackPanel Network {get{return (StackPanel)w.FindName("Network");}}
RadioButton Socks {get{return (RadioButton)w.FindName("Socks");}}
RadioButton Http {get{return (RadioButton)w.FindName("Http");}}
RadioButton Https {get{return (RadioButton)w.FindName("Https");}}
TextBox Host {get{return (TextBox)w.FindName("Host");}}
Button Test {get{return (Button)w.FindName("Test");}}
TextBlock Result {get{return (TextBlock)w.FindName("Result");}}
RadioButton SystemTheme {get{return (RadioButton)w.FindName("SystemTheme");}}
RadioButton Light {get{return (RadioButton)w.FindName("Light");}}
RadioButton Dark {get{return (RadioButton)w.FindName("Dark");}}
Button Check {get{return (Button)w.FindName("Check");}}
Button Link0 {get{return (Button)w.FindName("Link0");}}
TextBlock Ver0 {get{return (TextBlock)w.FindName("Ver0");}}
Button Link1 {get{return (Button)w.FindName("Link1");}}
TextBlock Ver1 {get{return (TextBlock)w.FindName("Ver1");}}
Button Link2 {get{return (Button)w.FindName("Link2");}}
TextBlock Ver2 {get{return (TextBlock)w.FindName("Ver2");}}
Button Link3 {get{return (Button)w.FindName("Link3");}}
TextBlock Ver3 {get{return (TextBlock)w.FindName("Ver3");}}
Button Link4 {get{return (Button)w.FindName("Link4");}}
TextBlock Ver4 {get{return (TextBlock)w.FindName("Ver4");}}
Button Save {get{return (Button)w.FindName("Save");}}
 class Config {
  public string CookiePath="", CookieBrowser="";
  public string RouteKey, BiliProxy;
  public DateTime RouteTime;
  public string Folder="",Host="127.0.0.1",Port="1080",Protocol="socks5",Theme="System";
  public bool Custom;
  public string[] Latest=new string[3];
  public DateTime[] Checked=new DateTime[3];
 }
Button Browse {get{return (Button)w.FindName("Browse");}}
Button Open {get{return (Button)w.FindName("Open");}}
Button Paste {get{return (Button)w.FindName("Paste");}}
Button Parse {get{return (Button)w.FindName("Parse");}}
TextBox Port {get{return (TextBox)w.FindName("Port");}}
 Window w;
 static string root=AppDomain.CurrentDomain.BaseDirectory,bin=Path.Combine(root,"yt-dlp"),config=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Shiliu","settings.json");
 Config c=new Config();
 static JavaScriptSerializer Json(){return new JavaScriptSerializer{MaxJsonLength=int.MaxValue};}
 [STAThread] static void Main(string[] args){
  try{new App().Run(args);}catch(Exception e){if(args.Contains("--smoke"))File.WriteAllText(root+"error.log",e.ToString());else MessageBox.Show(e.ToString());}
 }
 void Run(string[] args){
  Prepare();
  try{c=Json().Deserialize<Config>(File.ReadAllText(config))??new Config();}catch{}
  w=(Window)XamlReader.Load(Assembly.GetExecutingAssembly().GetManifestResourceStream("ui.xaml"));
  w.MaxHeight=SystemParameters.WorkArea.Height;
  Host.Text=c.Host;Port.Text=c.Port;Custom.IsChecked=c.Custom;
  if(c.Protocol=="http")Http.IsChecked=true;if(c.Protocol=="https")Https.IsChecked=true;
  if(c.Theme=="Dark")Dark.IsChecked=true;if(c.Theme=="Light")Light.IsChecked=true;
  var cookieBox=(TextBox)w.FindName("CookieFile");cookieBox.Text=string.IsNullOrEmpty(c.CookieBrowser)?c.CookiePath:"浏览器 · "+c.CookieBrowser;
  cookieBox.Tag=c.CookieBrowser;
  if(c.CookieBrowser=="official")cookieBox.Text="已连接 · 哔哩哔哩官网";
  ((Button)w.FindName("Official")).Click+=delegate{try{OfficialLogin();}catch(Exception ex){MessageBox.Show(w,ex.Message);}};
  foreach(var name in new[]{"Firefox","Edge","Chrome"}){
   string browser=name.ToLowerInvariant();
   ((Button)w.FindName("Use"+name)).Click+=delegate{
    cookieBox.Tag=browser;cookieBox.Text="浏览器 · "+browser;SavePrefs();
   };
  }
  ((Button)w.FindName("PickCookie")).Click+=delegate{
   var dialog=new Microsoft.Win32.OpenFileDialog{Title="选择哔哩哔哩 Cookie 文件",Filter="Cookie 文件 (*.txt)|*.txt|所有文件|*.*"};
   if(dialog.ShowDialog(w)==true){cookieBox.Tag="";cookieBox.Text=dialog.FileName;}
  };
  ((Button)w.FindName("ClearCookie")).Click+=delegate{cookieBox.Tag="";cookieBox.Clear();};
  Theme();Refresh();
  Auto.Checked+=delegate{Network.Visibility=Visibility.Collapsed;};Custom.Checked+=delegate{Network.Visibility=Visibility.Visible;};
  foreach(var r in new[]{Dark,Light,SystemTheme})r.Checked+=delegate{Theme();};
  w.Activated+=delegate{Theme();};
  Settings.Click+=delegate{if(Home.IsVisible)Switch(true);else SavePrefs();};
  Save.Click+=delegate{SavePrefs();};
  Folder.KeyDown+=(sender,key)=>{if(key.Key==System.Windows.Input.Key.Enter){key.Handled=true;CommitFolder();}};
  Browse.Click+=delegate{Choose();};
  Open.Click+=delegate{if(CommitFolder())Process.Start("explorer.exe",Quote(c.Folder));};
  Paste.Click+=delegate{try{Url.Text=Clipboard.GetText().Trim();}catch{Status.Text="无法读取剪贴板";}};
  Url.TextChanged+=delegate{Reset();};
  Url.KeyDown+=(s,e)=>{if(e.Key==System.Windows.Input.Key.Enter)Analyze();};
  Parse.Click+=delegate{Analyze();};
  Start.Click+=delegate{if(busy)Cancel();else if(!parsed)Analyze();else Download();};
  Subs.Checked+=delegate{Languages.Visibility=Visibility.Visible;};
  Subs.Unchecked+=delegate{Languages.Visibility=Visibility.Collapsed;};
  Test.Click+=async delegate{await TestSites();};
  for(int i=0;i<5;i++){int j=i;((Button)w.FindName("Link"+i)).Click+=delegate{Process.Start(pages[Math.Min(j,2)]);};}
  ((Button)w.FindName("ToolsFolder")).Click+=delegate{Process.Start("explorer.exe",Quote(bin));};
  Check.Click+=delegate{try{Updates(true,Proxy());}catch(Exception e){Result.Text=e.Message;}};
  w.Closing+=delegate{if(busy)Cancel();};
  Reset();
#if TEST
  if(args.Contains("--smoke")){Smoke();return;}
#endif
  w.ContentRendered+=delegate{if(!Directory.Exists(c.Folder))Choose();Updates(false,Proxy());};
  new Application().Run(w);
 }
 void Switch(bool prefs){
  Prefs.Visibility=prefs?Visibility.Visible:Visibility.Collapsed;Home.Visibility=prefs?Visibility.Collapsed:Visibility.Visible;
  Heading.Text=prefs?"设置":"视频下载";Settings.Content=prefs?"完成":update?"设置 · 有更新":"设置";
 }
 void Theme(){
  bool d=Dark.IsChecked==true||(SystemTheme.IsChecked==true&&Convert.ToInt32(Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize","AppsUseLightTheme",1)??1)==0);
  var keys=new[]{"bg","ink","card","line","muted","violet"};
  var colors=(d?"151622 F1F2FA 222432 414358 B4B9CE B69CFF":"F4F6FB 191B32 FFFFFF DCE1EE 59647D 7044EA").Split(' ');
  for(int i=0;i<keys.Length;i++)w.Resources[keys[i]]=new SolidColorBrush((Color)ColorConverter.ConvertFromString("#"+colors[i]));
 }
 void Persist(){
  try{Directory.CreateDirectory(Path.GetDirectoryName(config));File.WriteAllText(config,Json().Serialize(c));}catch(Exception e){MessageBox.Show(w,e.Message);}
 }
 static string ExistingParent(string path){
  while(!string.IsNullOrWhiteSpace(path) && !Directory.Exists(path))path=Path.GetDirectoryName(path);
  return path;
 }
 bool CommitFolder(){
  try{
   string path=Environment.ExpandEnvironmentVariables(Folder.Text.Trim().Trim('"'));
   if(path.Length==0)return Choose();
   if(!System.Text.RegularExpressions.Regex.IsMatch(path,@"^(?:[A-Za-z]:[\\/]|\\\\)"))throw new IOException("请输入完整的文件夹路径");
   path=Path.GetFullPath(path);
   if(!Directory.Exists(path)){
    if(MessageBox.Show(w,"创建此文件夹？\n"+path,"保存位置",MessageBoxButton.YesNo)==MessageBoxResult.No)return Choose();
    Directory.CreateDirectory(path);
   }
   c.Folder=Folder.Text=path;Persist();return true;
  }catch(Exception e){MessageBox.Show(w,e.Message);return false;}
 }
 bool Choose(){
  try{string path=Picker.Choose(new WindowInteropHelper(w).Handle,ExistingParent(Environment.ExpandEnvironmentVariables(Folder.Text.Trim().Trim((char)34))) ?? ExistingParent(c.Folder));if(path!=null){c.Folder=Folder.Text=path;Persist();return true;}}
  catch(Exception e){MessageBox.Show(w,e.Message);}return false;
 }
 void Refresh(){
  Network.Visibility=c.Custom?Visibility.Visible:Visibility.Collapsed;if(Folder.Text.Length==0)Folder.Text=c.Folder;Folder.ToolTip=c.Folder;
  ProxyHint.Text=c.Custom?c.Protocol.ToUpper()+" · "+c.Host+":"+c.Port:"系统代理";
 }
 string Proxy(){
  if(Custom.IsChecked!=true)return null;
  int p;string h=Host.Text.Trim().Trim('[',']');
  if(Uri.CheckHostName(h)==UriHostNameType.Unknown||!int.TryParse(Port.Text,out p)||p<1||p>65535)throw new Exception("请检查服务器地址和端口（1–65535）");
  return (Http.IsChecked==true?"http":Https.IsChecked==true?"https":"socks5")+"://"+(h.Contains(":")?"["+h+"]":h)+":"+p;
 }
 void SavePrefs(){
  try{string p=Proxy();c.Custom=p!=null;c.Protocol=Http.IsChecked==true?"http":Https.IsChecked==true?"https":"socks5";
   if(c.Custom){c.Host=Host.Text.Trim();c.Port=Port.Text.Trim();}
   var box=(TextBox)w.FindName("CookieFile");string browser=box.Tag as string??"";
   if(c.CookieBrowser=="official" && browser!="official" && File.Exists(SessionPath))File.Delete(SessionPath);
   if(c.CookieBrowser!=browser){c.CookieBrowser=browser;Reset();}
   string cookiePath=browser==""?box.Text:"";
   if(cookiePath!=c.CookiePath){c.CookiePath=cookiePath;Reset();}
   c.Theme=Dark.IsChecked==true?"Dark":Light.IsChecked==true?"Light":"System";Refresh();Persist();Switch(false);
  }catch(Exception e){Result.Text=e.Message;}
 }
}


