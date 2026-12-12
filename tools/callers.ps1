param([string]$pat)
$m='C:\Game\steam\steamapps\common\Hollow Knight Silksong\Hollow Knight Silksong_Data\Managed'
Add-Type -Path 'C:\Game\steam\steamapps\common\Hollow Knight Silksong\BepInEx\core\Mono.Cecil.dll'
$a=[Mono.Cecil.ModuleDefinition]::ReadModule("$m\Assembly-CSharp.dll")
foreach($t in $a.GetTypes()){foreach($x in $t.Methods){if($x.HasBody){foreach($i in $x.Body.Instructions){if($i.Operand -is [Mono.Cecil.MemberReference] -and $i.Operand.FullName -match $pat){"$($t.FullName)::$($x.Name) -> $($i.Operand.Name)";break}}}}}
