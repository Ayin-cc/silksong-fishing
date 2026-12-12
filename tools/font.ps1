Add-Type -TypeDefinition ((Get-Content "$PSScriptRoot\U.cs" -Raw)+"`n"+(Get-Content "$PSScriptRoot\S8.cs" -Raw)) -IgnoreWarnings
[Fnt]::Run('C:\Game\steam\steamapps\common\Hollow Knight Silksong\Hollow Knight Silksong_Data',"$PSScriptRoot\out\fonts.tsv")
