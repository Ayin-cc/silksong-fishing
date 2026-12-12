# 编译并核对引用；-Install 同时复制到游戏的 BepInEx\plugins\SilksongFishing
param([switch]$Install)
$ErrorActionPreference='Stop'
$g='C:\Game\steam\steamapps\common\Hollow Knight Silksong'; $m="$g\Hollow Knight Silksong_Data\Managed"; $core="$g\BepInEx\core"
$refs=@('mscorlib','netstandard','System','System.Core','UnityEngine','UnityEngine.CoreModule','UnityEngine.InputLegacyModule','UnityEngine.Physics2DModule','UnityEngine.UI','Assembly-CSharp','PlayMaker','TeamCherry.SharedUtils','TeamCherry.Localization','TeamCherry.NestedFadeGroup','Unity.TextMeshPro'|%{"$m\$_.dll"})+"$core\BepInEx.dll","$core\0Harmony.dll"
New-Item -ItemType Directory -Force "$PSScriptRoot\bin"|Out-Null
$out="$PSScriptRoot\bin\SilksongFishing.dll"
& C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe /nologo /noconfig /nostdlib /optimize+ /warn:3 /codepage:65001 /utf8output /target:library "/out:$out" ($refs|%{"/r:$_"}) (Get-ChildItem "$PSScriptRoot\src\*.cs").FullName
if($LASTEXITCODE){ throw "编译失败 $LASTEXITCODE" }
[void][Reflection.Assembly]::Load([IO.File]::ReadAllBytes("$core\Mono.Cecil.dll"))
$r=[Mono.Cecil.DefaultAssemblyResolver]::new(); $m,$core|%{$r.AddSearchDirectory($_)}
$p=[Mono.Cecil.ReaderParameters]::new(); $p.AssemblyResolver=$r
$mod=[Mono.Cecil.ModuleDefinition]::ReadModule([IO.MemoryStream]::new([IO.File]::ReadAllBytes($out)),$p)
$bad=0; foreach($x in $mod.GetMemberReferences()){ $d=$null; try{$d=$x.Resolve()}catch{}; if(!$d){$bad++;"未解析 $($x.FullName)"} }
"成员引用 $(@($mod.GetMemberReferences()).Count)，未解析 $bad"
if($bad){ throw '有成员在当前游戏版本里不存在' }
if($Install){ $d="$g\BepInEx\plugins\SilksongFishing"; New-Item -ItemType Directory -Force $d|Out-Null; Copy-Item $out $d -Force; "已安装到 $d" }
