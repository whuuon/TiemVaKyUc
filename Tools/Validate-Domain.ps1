param()
$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path -Parent $PSScriptRoot
Push-Location $projectRoot
try {
    $sdkLine = (& dotnet --list-sdks | Select-Object -Last 1)
    if (-not $sdkLine) { throw 'Cần .NET SDK để chạy domain checks. Trong Unity có thể dùng Memory Shop / Run Validation.' }
    $sdkVersion = $sdkLine.Split(' ')[0]
    $sdkBase = $sdkLine.Substring($sdkLine.IndexOf('[')+1).TrimEnd(']')
    $dotnetRoot = Split-Path -Parent $sdkBase
    $refVersion = Get-ChildItem (Join-Path $dotnetRoot 'packs/Microsoft.NETCore.App.Ref') -Directory | Sort-Object { [version]$_.Name } | Select-Object -Last 1
    $framework = Get-ChildItem (Join-Path $refVersion.FullName 'ref') -Directory | Select-Object -First 1
    $runtimeVersion = $refVersion.Name
    New-Item -ItemType Directory -Force '.validation' | Out-Null
    $compilerArgs = @('/nostdlib+','/target:exe','/out:.validation/DomainChecks.dll')
    Get-ChildItem $framework.FullName -Filter '*.dll' | ForEach-Object { $compilerArgs += '/r:"'+$_.FullName+'"' }
    $compilerArgs += @('/main:DomainChecks','Tools/Validation/UnityStubs.cs','Tools/Validation/DomainChecks.cs','Tools/Validation/FlowChecks.cs','Assets/Scripts/Services/SaveService.cs','Assets/Scripts/Data/LevelDefinition.cs','Assets/Scripts/Data/BuiltinLevels.cs','Assets/Scripts/Core/BoardModel.cs','Assets/Scripts/Core/PuzzleSolver.cs')
    [IO.File]::WriteAllLines((Join-Path $projectRoot '.validation/domain.rsp'),$compilerArgs)
    & dotnet (Join-Path $sdkBase "$sdkVersion/Roslyn/bincore/csc.dll") '@.validation/domain.rsp'
    if ($LASTEXITCODE -ne 0) { throw 'Biên dịch domain checks thất bại.' }
    $config = @{ runtimeOptions = @{ tfm = $framework.Name; framework = @{ name='Microsoft.NETCore.App'; version=$runtimeVersion } } } | ConvertTo-Json -Depth 6
    [IO.File]::WriteAllText((Join-Path $projectRoot '.validation/DomainChecks.runtimeconfig.json'),$config)
    & dotnet .validation/DomainChecks.dll
    if ($LASTEXITCODE -ne 0) { throw 'Domain checks thất bại.' }
    $flowArgs = $compilerArgs | ForEach-Object { $_.Replace('/main:DomainChecks','/main:FlowChecks').Replace('/out:.validation/DomainChecks.dll','/out:.validation/FlowChecks.dll') }
    [IO.File]::WriteAllLines((Join-Path $projectRoot '.validation/flow.rsp'),$flowArgs)
    & dotnet (Join-Path $sdkBase "$sdkVersion/Roslyn/bincore/csc.dll") '@.validation/flow.rsp'
    if ($LASTEXITCODE -ne 0) { throw 'Biên dịch core-loop checks thất bại.' }
    [IO.File]::WriteAllText((Join-Path $projectRoot '.validation/FlowChecks.runtimeconfig.json'),$config)
    & dotnet .validation/FlowChecks.dll
    if ($LASTEXITCODE -ne 0) { throw 'Core-loop checks thất bại.' }
} finally { Pop-Location }
