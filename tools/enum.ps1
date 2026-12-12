$g='C:\Game\steam\steamapps\common\Hollow Knight Silksong'
[void][Reflection.Assembly]::Load([IO.File]::ReadAllBytes("$g\BepInEx\core\Mono.Cecil.dll"))
$m=[Mono.Cecil.ModuleDefinition]::ReadModule([IO.MemoryStream]::new([IO.File]::ReadAllBytes("$g\Hollow Knight Silksong_Data\Managed\Assembly-CSharp.dll")))
foreach($n in 'GlobalEnums.MapZone','Reelbug/LureTypes','Reelbug/CatchDifficulty','Reelbug/ReelbugBehaviour'){ "#$n"; $m.GetType($n).Fields|?{$_.HasConstant}|%{"$($_.Constant)`t$($_.Name)"}}
