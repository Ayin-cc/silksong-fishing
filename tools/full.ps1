param([string]$rel,[string]$root,[string]$out)
Add-Type -TypeDefinition ((Get-Content "$PSScriptRoot\U.cs" -Raw)+"`n"+(Get-Content "$PSScriptRoot\S7.cs" -Raw)) -IgnoreWarnings
[Dmp]::Run('C:\Game\steam\steamapps\common\Hollow Knight Silksong\Hollow Knight Silksong_Data\StreamingAssets\aa\StandaloneWindows64',$rel,$root,"$PSScriptRoot\out\$out.json")
