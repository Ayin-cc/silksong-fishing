param($pat)
$g='C:\Game\steam\steamapps\common\Hollow Knight Silksong'
[void][Reflection.Assembly]::Load([IO.File]::ReadAllBytes("$g\BepInEx\core\Mono.Cecil.dll"))
foreach($d in Get-ChildItem "$g\Hollow Knight Silksong_Data\Managed" -Filter *.dll | ?{$_.Name -match 'Assembly-CSharp|TeamCherry'}){
$m=[Mono.Cecil.ModuleDefinition]::ReadModule($d.FullName)
foreach($t in $m.GetTypes()){ if($t.FullName -match $pat){"T $($t.FullName) : $($t.BaseType)"}
 foreach($f in $t.Fields){if($f.Name -match $pat){"F $($t.FullName).$($f.Name) : $($f.FieldType.Name)"}}
 foreach($x in $t.Methods){if($x.Name -match $pat){"M $($t.FullName)::$($x.Name)"}}}}
