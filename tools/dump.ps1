param($dll,$types,$out)
$g='C:\Game\steam\steamapps\common\Hollow Knight Silksong'
[void][Reflection.Assembly]::Load([IO.File]::ReadAllBytes("$g\BepInEx\core\Mono.Cecil.dll"))
$m=[Mono.Cecil.ModuleDefinition]::ReadModule([IO.MemoryStream]::new([IO.File]::ReadAllBytes($dll)))
$sb=[Text.StringBuilder]::new()
foreach($t in $m.GetTypes()){ if($types -and ($types -split ',') -notcontains $t.Name){continue}
 [void]$sb.AppendLine("=== $($t.FullName) : $($t.BaseType)")
 foreach($a in $t.CustomAttributes){[void]$sb.AppendLine("  [$($a.AttributeType.Name) $(($a.ConstructorArguments|%{$_.Value}) -join ', ')]")}
 foreach($f in $t.Fields){[void]$sb.AppendLine("  F $($f.FieldType.Name) $($f.Name)")}
 foreach($x in $t.Methods){[void]$sb.AppendLine("  M $($x.FullName)")
  foreach($a in $x.CustomAttributes){[void]$sb.AppendLine("    [$($a.AttributeType.Name) $(($a.ConstructorArguments|%{$_.Value}) -join ', ')]")}
  if($x.HasBody){foreach($i in $x.Body.Instructions){[void]$sb.AppendLine("    $i")}}}}
[IO.File]::WriteAllText($out,$sb.ToString())
