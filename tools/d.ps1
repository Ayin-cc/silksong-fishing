param($rel,$out)
Add-Type -Path "$PSScriptRoot\U.cs"
$aa='C:\Game\steam\steamapps\common\Hollow Knight Silksong\Hollow Knight Silksong_Data\StreamingAssets\aa\StandaloneWindows64'
$r=$rel -split ','; $o=$out -split ','; for($i=0;$i -lt $r.Count;$i++){ [B]::Dump("$aa\$($r[$i])","$PSScriptRoot\out\$($o[$i]).json"); "$($o[$i]) ok" }
