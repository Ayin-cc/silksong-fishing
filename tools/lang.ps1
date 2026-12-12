$g='C:\Game\steam\steamapps\common\Hollow Knight Silksong'
[void][Reflection.Assembly]::Load([IO.File]::ReadAllBytes("$g\BepInEx\core\Mono.Cecil.dll"))
$m=[Mono.Cecil.ModuleDefinition]::ReadModule([IO.MemoryStream]::new([IO.File]::ReadAllBytes("$g\Hollow Knight Silksong_Data\Managed\Assembly-CSharp.dll")))
foreach($t in $m.GetTypes()){ if($t.Name -match 'Encrypt'){foreach($x in $t.Methods){if($x.HasBody){foreach($i in $x.Body.Instructions){if($i.OpCode.Name -eq 'ldstr' -and $i.Operand.Length -eq 32){$k=$i.Operand}}}}}}
$a=[Security.Cryptography.Aes]::Create(); $a.Key=[Text.Encoding]::UTF8.GetBytes($k); $a.Mode='ECB'; $a.Padding='PKCS7'
foreach($f in Get-ChildItem "$PSScriptRoot\lang\*.b64"){try{$e=[Convert]::FromBase64String([IO.File]::ReadAllText($f)); [IO.File]::WriteAllBytes(($f.FullName -replace 'b64$','xml'),$a.CreateDecryptor().TransformFinalBlock($e,0,$e.Length))}catch{"fail $($f.Name) $_"}}
