. ./Source/check-ui.ps1
$serializer=New-Object System.Web.Script.Serialization.JavaScriptSerializer
$type=[Collections.Generic.Dictionary[string,object]]
$json='{"duration_string":"3:13","requested_formats":[{"height":1080,"ext":"mp4","acodec":"none","filesize":1048576},{"vcodec":"none","acodec":"opus","abr":256,"filesize_approx":1048576}],"subtitles":{"en":[{"name":"English"}],"ja":[{"name":"Japanese"}],"ko":[{"name":"Korean"}]}}'
$metadata=$serializer.Deserialize($json,$type)
$w.FindName('Choices').IsEnabled=$false
$t.GetMethod('Populate',$f).Invoke($obj,@($metadata))
$hint=$w.FindName('SubHint').Text
$detail=$w.FindName('Details').Text
if($hint -notmatch '^3 ' -or $detail -notmatch 'MP4 1080p \+ Opus 256 kbps' -or $detail -notmatch '约 2 MiB' -or $detail -match '3:13'){throw "$hint / $detail"}
$w.FindName('Choices').IsEnabled=$true
$w.FindName('Subs').IsChecked=$true
if(!$w.FindName('Subs').IsEnabled -or $w.FindName('Languages').Children.Count -ne 3){throw 'Subtitle list mismatch'}
"$hint / $detail"
