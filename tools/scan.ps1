Add-Type -TypeDefinition ((Get-Content "$PSScriptRoot\U.cs" -Raw)+"`n"+((Get-Content "$PSScriptRoot\S.cs" -Raw) -replace '(?m)^using .*$',''  )) -IgnoreWarnings -EA Stop
$sw=[Diagnostics.Stopwatch]::StartNew()
[Scan]::Run('C:\Game\steam\steamapps\common\Hollow Knight Silksong\Hollow Knight Silksong_Data\StreamingAssets\aa\StandaloneWindows64',"$PSScriptRoot\out\scan.tsv"); $sw.Elapsed.TotalSeconds
