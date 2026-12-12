param([string]$rel,[string]$root='',[int]$maxd=12,[switch]$roots)
$aa='C:\Game\steam\steamapps\common\Hollow Knight Silksong\Hollow Knight Silksong_Data\StreamingAssets\aa\StandaloneWindows64'
$mono=(Get-ChildItem $aa -Recurse -Filter *monoscript*.bundle|select -First 1).FullName.Substring($aa.Length+1)
Add-Type -TypeDefinition ((Get-Content "$PSScriptRoot\U.cs" -Raw)+"`n"+(Get-Content "$PSScriptRoot\S6.cs" -Raw)) -IgnoreWarnings
[Tree]::Run($aa,$rel,$root,$maxd,$mono,$roots.IsPresent)
