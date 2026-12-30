. ./Source/check-ui.ps1
$json=New-Object System.Web.Script.Serialization.JavaScriptSerializer
$populate=$t.GetMethod('Populate',$f)
foreach($case in @('{"subtitles":{"danmaku":[{"ext":"xml"}]}}','{"subtitles":{"zh-CN":[{"name":"中文（简体）","ext":"json"}]}}')){
 $t.GetField('subtitleLoginRequired',$f).SetValue($obj,$true)
 $meta=$json.Deserialize($case,[Collections.Generic.Dictionary[string,object]])
 $populate.Invoke($obj,@($meta))
 $hint=$w.FindName('SubHint').Text
 if($case.Contains('danmaku') -and $hint -notlike '*需要登录*'){throw $hint}
 if($case.Contains('zh-CN') -and $hint -notlike '1 种*'){throw $hint}
 $hint
}
