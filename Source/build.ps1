$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
New-Item -ItemType Directory -Force ../最新版 | Out-Null
$fx="$env:windir\Microsoft.NET\Framework64\v4.0.30319"
& "$fx\csc.exe" /nologo /reference:System.IO.Compression.dll /target:winexe /platform:x64 /optimize /codepage:65001 /resource:ui.xaml /reference:System.Web.Extensions.dll /reference:System.Xaml.dll /reference:System.Security.dll /reference:webview/lib/net462/Microsoft.Web.WebView2.Core.dll /reference:webview/lib/net462/Microsoft.Web.WebView2.Wpf.dll "/reference:$fx\WPF\WindowsBase.dll" "/reference:$fx\WPF\PresentationCore.dll" "/reference:$fx\WPF\PresentationFramework.dll" /out:../最新版/拾流.exe OfficialLogin.cs Sites.cs App.cs Bundle.cs Folder.cs Process.cs Window.cs
if ($LASTEXITCODE) { throw 'Build failed' }

