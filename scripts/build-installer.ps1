param(
    [Parameter()]
    [ValidatePattern('^\d+\.\d+\.\d+$')]
    [string] $Version = '0.1.0',

    [Parameter()]
    [ValidateSet('win-x64')]
    [string] $Runtime = 'win-x64'
)

$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path -Parent $PSScriptRoot
$publishDirectory = Join-Path $projectRoot "artifacts/publish/$Runtime"
$installerDefinition = Join-Path $projectRoot 'installer/TimeWidget.iss'
$innoCompiler = Join-Path ${env:ProgramFiles(x86)} 'Inno Setup 6/ISCC.exe'

if (-not (Test-Path $innoCompiler)) {
    throw 'Inno Setup 6 is required. Install it from https://jrsoftware.org/isinfo.php.'
}

dotnet publish (Join-Path $projectRoot 'src/TimeWidget.App/TimeWidget.App.csproj') `
    --configuration Release `
    --runtime $Runtime `
    --self-contained true `
    --output $publishDirectory `
    -p:Version=$Version `
    -p:PublishSingleFile=true `
    -p:IncludeNativeLibrariesForSelfExtract=true `
    -p:DebugType=None

if ($LASTEXITCODE -ne 0) {
    throw "dotnet publish failed with exit code $LASTEXITCODE."
}

Copy-Item (Join-Path $projectRoot 'LICENSE') $publishDirectory

& $innoCompiler `
    "/DMyAppVersion=$Version" `
    "/DSourceDir=$publishDirectory" `
    $installerDefinition

if ($LASTEXITCODE -ne 0) {
    throw "Inno Setup failed with exit code $LASTEXITCODE."
}

Write-Host "TimeBeacon installer created under $(Join-Path $projectRoot 'artifacts/installer')."
