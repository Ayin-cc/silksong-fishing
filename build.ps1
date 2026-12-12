# 编译并核对引用；-Install 同时复制到游戏的 BepInEx\plugins\SilksongFishing；-Game 指定游戏目录
param([switch]$Install,[string]$Game='C:\Game\steam\steamapps\common\Hollow Knight Silksong')
$ErrorActionPreference='Stop'
$g=$Game.TrimEnd('\'); if(!(Test-Path "$g\BepInEx\core")){ throw "没找到装好 BepInEx 的游戏：$g" }
$m="$g\Hollow Knight Silksong_Data\Managed"; $core="$g\BepInEx\core"
$refs=@('mscorlib','netstandard','System','System.Core','UnityEngine','UnityEngine.CoreModule','UnityEngine.InputLegacyModule','UnityEngine.Physics2DModule','UnityEngine.UI','UnityEngine.UIModule','UnityEngine.TextRenderingModule','UnityEngine.AnimationModule','UnityEngine.ScreenCaptureModule','Unity.Addressables','Unity.ResourceManager','Assembly-CSharp','PlayMaker','TeamCherry.SharedUtils','TeamCherry.Localization','TeamCherry.NestedFadeGroup','Unity.TextMeshPro'|%{"$m\$_.dll"})+"$core\BepInEx.dll","$core\0Harmony.dll"
New-Item -ItemType Directory -Force "$PSScriptRoot\bin"|Out-Null
$out="$PSScriptRoot\bin\SilksongFishing.dll"
& C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe /nologo /noconfig /nostdlib /optimize+ /warn:3 /codepage:65001 /utf8output /target:library "/resource:$PSScriptRoot\data\atlas.tsv,atlas.tsv" "/out:$out" ($refs|%{"/r:$_"}) (Get-ChildItem "$PSScriptRoot\src\*.cs").FullName
if($LASTEXITCODE){ throw "编译失败 $LASTEXITCODE" }
[void][Reflection.Assembly]::Load([IO.File]::ReadAllBytes("$core\Mono.Cecil.dll"))
$r=[Mono.Cecil.DefaultAssemblyResolver]::new(); $m,$core|%{$r.AddSearchDirectory($_)}
$p=[Mono.Cecil.ReaderParameters]::new(); $p.AssemblyResolver=$r
$mod=[Mono.Cecil.ModuleDefinition]::ReadModule([IO.MemoryStream]::new([IO.File]::ReadAllBytes($out)),$p)
$asm=$r.Resolve('Assembly-CSharp').MainModule; $priv=0
$bad=0; foreach($x in $mod.GetMemberReferences()){ $d=$null; try{$d=$x.Resolve()}catch{}; if(!$d){$bad++;"未解析 $($x.FullName)"} }
"成员引用 $(@($mod.GetMemberReferences()).Count)，未解析 $bad"
foreach($f in Get-ChildItem "$PSScriptRoot\src\*.cs"){ foreach($x in [regex]::Matches([IO.File]::ReadAllText($f.FullName),'AccessTools\.(Field|Method)\(typeof\((\w+)\), "(\w+)"')){
  $ty=$asm.GetTypes()|?{$_.Name -eq $x.Groups[2].Value}|select -First 1; $n=$x.Groups[3].Value
  if(!(@($ty.Fields.Name)+@($ty.Methods.Name) -contains $n)){$bad++;"未找到 $($x.Groups[2].Value).$n"}else{$priv++} } }
"私有成员 $priv 个已核对"
if($bad){ throw '有成员在当前游戏版本里不存在' }
if($Install){ $d="$g\BepInEx\plugins\SilksongFishing"; New-Item -ItemType Directory -Force $d|Out-Null; $t="$d\SilksongFishing.dll"
 Remove-Item "$t.old" -Force -ErrorAction SilentlyContinue
 # 游戏运行时 DLL 不能覆盖，但可以改名；旧文件下次安装时清掉
 try{ Copy-Item $out $t -Force }catch{ Move-Item $t "$t.old" -Force; Copy-Item $out $t -Force; '游戏正在运行，重启后生效' }
 "已安装到 $d" }
