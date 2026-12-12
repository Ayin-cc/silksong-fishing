param($dir)
# 只读：解密存档副本
$g='C:\Game\steam\steamapps\common\Hollow Knight Silksong'
[void][Reflection.Assembly]::Load([IO.File]::ReadAllBytes("$g\BepInEx\core\Mono.Cecil.dll"))
$m=[Mono.Cecil.ModuleDefinition]::ReadModule([IO.MemoryStream]::new([IO.File]::ReadAllBytes("$g\Hollow Knight Silksong_Data\Managed\Assembly-CSharp.dll")))
$k=$null; foreach($t in $m.GetTypes()){ if($t.Name -match 'Encrypt'){foreach($x in $t.Methods){if($x.HasBody){foreach($i in $x.Body.Instructions){if($i.OpCode.Name -eq 'ldstr' -and $i.Operand.Length -eq 32){$k=$i.Operand}}}}}}
"key found: $([bool]$k)"
foreach($f in Get-ChildItem $dir -Filter *.dat){
 $b=[IO.File]::ReadAllBytes($f.FullName); $p=22; $len=0;$sh=0; do{$c=$b[$p++]; $len=$len -bor (($c -band 127) -shl $sh); $sh+=7}while($c -band 128)
 $e=[Convert]::FromBase64String([Text.Encoding]::ASCII.GetString($b,$p,$len))
 $a=[Security.Cryptography.Aes]::Create(); $a.Key=[Text.Encoding]::UTF8.GetBytes($k); $a.Mode='ECB'; $a.Padding='PKCS7'
 $d=$a.CreateDecryptor().TransformFinalBlock($e,0,$e.Length); [IO.File]::WriteAllBytes("$($f.FullName).json",$d); "$($f.Name) -> $($d.Length)"}
