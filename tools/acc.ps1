param($pairs)
$g='C:\Game\steam\steamapps\common\Hollow Knight Silksong'
[void][Reflection.Assembly]::Load([IO.File]::ReadAllBytes("$g\BepInEx\core\Mono.Cecil.dll"))
$m=[Mono.Cecil.ModuleDefinition]::ReadModule("$g\Hollow Knight Silksong_Data\Managed\Assembly-CSharp.dll")
foreach($p in $pairs -split ','){ $t,$f=$p -split '::'; $ty=$m.GetTypes()|?{$_.FullName -eq $t}; if(!$ty){"NO TYPE $t";continue}
 "type $t public=$($ty.IsPublic -or $ty.IsNestedPublic)"; foreach($x in $ty.Fields|?{$_.Name -match $f}){"  F $($x.FieldType) $($x.Name) pub=$($x.IsPublic) static=$($x.IsStatic)"}; foreach($x in $ty.Methods|?{$_.Name -match $f}){"  M $($x.FullName) pub=$($x.IsPublic) static=$($x.IsStatic)"} }
