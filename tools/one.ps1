param([string]$rel,[string]$id,[string]$out); $id=$id.TrimStart("i")
Add-Type -Path "$PSScriptRoot\U.cs" -IgnoreWarnings
$aa='C:\Game\steam\steamapps\common\Hollow Knight Silksong\Hollow Knight Silksong_Data\StreamingAssets\aa\StandaloneWindows64'
foreach($f in [B]::Files("$aa\$rel")){ if($f.by.ContainsKey([long]::Parse($id))){ $s=[Text.StringBuilder]::new(); [B]::J($s,$f.Read($f.by[[long]::Parse($id)])); [IO.File]::WriteAllText("$PSScriptRoot\out\$out.json",$s.ToString()); "ok $($s.Length)"}}
