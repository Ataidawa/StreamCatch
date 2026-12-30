param([Parameter(Mandatory)][ValidatePattern('^\d{4}\.\d{2}\.\d{2}(\.\d+)?$')][string]$Engine,[string]$WebViewSdk)
$ErrorActionPreference='Stop'
$root=(Resolve-Path "$PSScriptRoot/..").Path
$work=Join-Path ([IO.Path]::GetTempPath()) ("StreamCatch-build-"+[guid]::NewGuid())
New-Item -ItemType Directory $work | Out-Null
function Get-Asset([string]$Url,[string]$Name){
 $path=Join-Path $work $Name
 $network=[Net.WebRequest]::GetSystemWebProxy()
 $route=@()
 if(!$network.IsBypassed([uri]$Url)){$route=@("--proxy",$network.GetProxy([uri]$Url).AbsoluteUri)}
 Write-Host "Downloading $Name"
 & curl.exe @route --fail --location --silent --show-error --connect-timeout 15 --max-time 240 --retry 2 --output $path $Url
 if($LASTEXITCODE){Invoke-WebRequest -Uri $Url -OutFile $path -TimeoutSec 120}
 return $path
}
$release="https://github.com/yt-dlp/yt-dlp/releases/download/$Engine"
$engineExe=Get-Asset "$release/yt-dlp.exe" 'yt-dlp.exe'
$sums=Get-Content (Get-Asset "$release/SHA2-256SUMS" 'SHA2-256SUMS')
$sum=$sums | Where-Object {$_ -match '^([a-fA-F0-9]{64})\s+\*?yt-dlp\.exe$'}
if(!$sum -or ($sum -split '\s+')[0] -ne (Get-FileHash $engineExe).Hash){throw 'yt-dlp checksum mismatch'}
if((& $engineExe --version) -ne $Engine){throw 'Unexpected yt-dlp version'}
if($WebViewSdk){Copy-Item -LiteralPath $WebViewSdk "$work/sdk.zip"}else{
$null=Get-Asset "https://api.nuget.org/v3-flatcontainer/microsoft.web.webview2/1.0.2903.40/microsoft.web.webview2.1.0.2903.40.nupkg" 'sdk.zip'
}
if((Get-FileHash "$work/sdk.zip").Hash -ne 'EF128016DD1E51C59178C827ED5B8AA3322C57AFA8675D930F8109505542AD74'){throw 'WebView2 SDK checksum mismatch'}
Expand-Archive "$work/sdk.zip" "$root/Source/webview" -Force
& "$root/Source/build.ps1"
Set-Location $root
$package=Join-Path $work StreamCatch
New-Item -ItemType Directory "$package/yt-dlp","$package/licenses" | Out-Null
Copy-Item "$root/最新版/拾流.exe" $package
Copy-Item "$root/Source/webview/lib/net462/Microsoft.Web.WebView2.Core.dll","$root/Source/webview/lib/net462/Microsoft.Web.WebView2.Wpf.dll","$root/Source/webview/runtimes/win-x64/native/WebView2Loader.dll" $package
Copy-Item "$root/Source/webview/LICENSE.txt" "$package/licenses/WebView2.txt"
Copy-Item $engineExe "$package/yt-dlp"
Copy-Item (Get-Asset "https://raw.githubusercontent.com/yt-dlp/yt-dlp/$Engine/LICENSE" 'unlicense.txt') "$package/licenses/yt-dlp.txt"
Copy-Item (Get-Asset "https://raw.githubusercontent.com/yt-dlp/yt-dlp/$Engine/THIRD_PARTY_LICENSES.txt" 'third-party.txt') "$package/licenses/yt-dlp-third-party.txt"
Copy-Item (Get-Asset 'https://www.gnu.org/licenses/gpl-3.0.txt' 'GPL-3.txt') "$package/licenses/GPL-3.txt"
$deno=Invoke-RestMethod 'https://api.github.com/repos/denoland/deno/releases/latest'
$asset=$deno.assets | Where-Object name -eq 'deno-x86_64-pc-windows-msvc.zip'
$denoZip=Get-Asset $asset.browser_download_url 'deno.zip'
if(("sha256:"+ (Get-FileHash $denoZip).Hash) -ne $asset.digest){throw 'Deno checksum mismatch'}
Expand-Archive $denoZip "$work/deno"
Copy-Item "$work/deno/deno.exe" "$package/yt-dlp"
Copy-Item (Get-Asset "https://raw.githubusercontent.com/denoland/deno/$($deno.tag_name)/LICENSE.md" 'deno-license.md') "$package/licenses/Deno.md"
$ff='https://www.gyan.dev/ffmpeg/builds/ffmpeg-release-essentials.zip'
$ffZip=Get-Asset $ff 'ff.zip'
$ffHash=(Get-Content (Get-Asset "$ff.sha256" 'ff.sha256') -Raw).Trim().Split(' ')[0]
if((Get-FileHash $ffZip).Hash -ne $ffHash){throw 'FFmpeg checksum mismatch'}
Expand-Archive $ffZip "$work/ff"
$ffRoot=(Get-ChildItem "$work/ff" -Directory | Select-Object -First 1).FullName
foreach($n in 'ffmpeg','ffplay','ffprobe'){Copy-Item "$ffRoot/bin/$n.exe" "$package/yt-dlp"}
Copy-Item "$ffRoot/LICENSE" "$package/licenses/FFmpeg.txt"
Copy-Item "$root/README.md" $package
@("yt-dlp $Engine https://github.com/yt-dlp/yt-dlp/tree/$Engine","yt-dlp build dependencies: https://github.com/yt-dlp/yt-dlp/blob/$Engine/pyproject.toml","Deno $($deno.tag_name) https://github.com/denoland/deno/tree/$($deno.tag_name)","FFmpeg $(Split-Path $ffRoot -Leaf) https://www.gyan.dev/ffmpeg/builds/","FFmpeg build scripts and dependencies: https://github.com/m-ab-s/media-autobuild_suite") | Set-Content "$package/licenses/SOURCES.txt"
foreach($test in 'check-summary.ps1','check-bili-subs.ps1'){
 & powershell.exe -NoProfile -ExecutionPolicy Bypass -File "$root/Source/$test"
 if($LASTEXITCODE){throw "Failed $test"}
}
$zip="$root/StreamCatch-v1.9-yt-dlp-$Engine-win-x64.zip"
Compress-Archive $package $zip -Force
(Get-FileHash $zip).Hash | Set-Content "$zip.sha256"




