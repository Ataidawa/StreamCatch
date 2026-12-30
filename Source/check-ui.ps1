$ErrorActionPreference='Stop'
Add-Type -AssemblyName PresentationFramework,System.Web.Extensions
$a=[Reflection.Assembly]::LoadFile((Resolve-Path '最新版/拾流.exe').Path)
$t=$a.GetType('App')
$obj=[Activator]::CreateInstance($t,$true)
$f=[Reflection.BindingFlags]'NonPublic,Instance'
$w=[Windows.Markup.XamlReader]::Load($a.GetManifestResourceStream('ui.xaml'))
$t.GetField('w',$f).SetValue($obj,$w)
$t.GetMethod('Refresh',$f).Invoke($obj,@())
$w.ApplyTemplate()
foreach($n in 'Merge','Mp3','Wav','Log','Network'){ $control=$w.FindName($n); "$n $($control.GetType().Name) $($control.Visibility) $($control.IsChecked)" }
foreach($stage in '视频','音频','MP3','WAV'){
 $par=[object[]]::new(2);$par[0]=$stage;$par[1]=[string[]]@()
 $flags=$t.GetMethod('Options',$f).Invoke($obj,$par); "$stage $($flags -join ' ')"
}

