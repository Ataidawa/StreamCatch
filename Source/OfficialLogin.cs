using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Security.Cryptography;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.Wpf;

partial class App {
 static string SessionPath {get{return Path.Combine(Path.GetDirectoryName(config),"bili-session.dat");}}
 void OfficialLogin(){
  var web=new WebView2();
  var done=new Button{Content="已完成登录，连接账号",Margin=new Thickness(8),IsEnabled=false};
  var layout=new DockPanel();DockPanel.SetDock(done,Dock.Bottom);layout.Children.Add(done);layout.Children.Add(web);
  var dialog=new Window{Owner=w,Title="哔哩哔哩官网登录",Width=850,Height=660,WindowStartupLocation=WindowStartupLocation.CenterOwner,Content=layout};
  dialog.Loaded+=async delegate{
   try{
    var env=await CoreWebView2Environment.CreateAsync(null,Path.Combine(Path.GetDirectoryName(config),"BiliWebView"));
    if(!dialog.IsVisible)return;
    await web.EnsureCoreWebView2Async(env);
    if(!dialog.IsVisible)return;
    web.CoreWebView2.Navigate("https://passport.bilibili.com/login");
    done.IsEnabled=true;
   }catch(Exception ex){if(dialog.IsVisible){MessageBox.Show(dialog,"官网登录需要 Microsoft Edge WebView2 Runtime。\n"+ex.Message);dialog.Close();}}
  };
  done.Click+=async delegate{
   done.IsEnabled=false;
   try{
    var cookies=await web.CoreWebView2.CookieManager.GetCookiesAsync("https://www.bilibili.com/");
    if(!dialog.IsVisible)return;
    var session=cookies.FirstOrDefault(k=>k.Name=="SESSDATA" && k.Domain.TrimStart('.')=="bilibili.com");
    if(session==null || string.IsNullOrEmpty(session.Value)){MessageBox.Show(dialog,"请先在官网完成扫码或账号登录。");return;}
    File.WriteAllBytes(SessionPath,ProtectedData.Protect(Encoding.UTF8.GetBytes(session.Value),null,DataProtectionScope.CurrentUser));
    var box=(TextBox)w.FindName("CookieFile");box.Tag="official";box.Text="已连接 · 哔哩哔哩官网";Reset();SavePrefs();dialog.Close();
   }catch(Exception ex){if(dialog.IsVisible)MessageBox.Show(dialog,ex.Message);}
   finally{done.IsEnabled=true;}
  };
  dialog.Closed+=delegate{web.Dispose();};dialog.ShowDialog();
 }
}
