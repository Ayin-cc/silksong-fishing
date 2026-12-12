param([string]$field)
Add-Type -TypeDefinition ((Get-Content "$PSScriptRoot\U.cs" -Raw)+"`n"+(Get-Content "$PSScriptRoot\S5.cs" -Raw)) -IgnoreWarnings
[FieldFind]::Run('C:\Game\steam\steamapps\common\Hollow Knight Silksong\Hollow Knight Silksong_Data\StreamingAssets\aa\StandaloneWindows64',$field)
