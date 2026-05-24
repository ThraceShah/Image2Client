param(
    [string]$Rid = "win-x64",
    [string]$Configuration = "Release",
    [string]$OutputDirectory = "",
    [switch]$SkipTests
)

$ErrorActionPreference = "Stop"

$Root = Resolve-Path (Join-Path $PSScriptRoot "..")
$Dotnet = "dotnet"

if (-not (Get-Command $Dotnet -ErrorAction SilentlyContinue)) {
    $UserDotnet = Join-Path $env:USERPROFILE "dotnet10\dotnet.exe"
    if (Test-Path $UserDotnet) {
        $Dotnet = $UserDotnet
        $env:DOTNET_ROOT = Split-Path $UserDotnet -Parent
        $env:DOTNET_ROOT_ARM64 = $env:DOTNET_ROOT
        $env:PATH = "$env:DOTNET_ROOT;$env:USERPROFILE\.dotnet\tools;$env:PATH"
    } else {
        throw "dotnet was not found on PATH. Install .NET SDK 10 or add it to PATH."
    }
} else {
    $env:PATH = "$env:USERPROFILE\.dotnet\tools;$env:PATH"
}

if (-not (Get-Command wix -ErrorAction SilentlyContinue)) {
    throw "WiX CLI was not found on PATH. Install it with: dotnet tool install --global wix"
}

$publishDir = Join-Path $Root "artifacts\publish\$Rid"
$msiDir = if ($OutputDirectory) { $OutputDirectory } else { Join-Path $Root "artifacts\msi" }
$msiPath = Join-Path $msiDir "Image2Client-$Rid.msi"
$wixPdbPath = [System.IO.Path]::ChangeExtension($msiPath, ".wixpdb")

New-Item -ItemType Directory -Force -Path $publishDir, $msiDir | Out-Null

Push-Location $Root
try {
    & $Dotnet restore Image2Client.slnx
    if ($LASTEXITCODE -ne 0) { throw "dotnet restore failed with exit code $LASTEXITCODE." }

    if (-not $SkipTests) {
        & $Dotnet test Image2Client.slnx -c $Configuration --no-restore
        if ($LASTEXITCODE -ne 0) { throw "dotnet test failed with exit code $LASTEXITCODE." }
    }

    & $Dotnet publish src\Image2Client.App\Image2Client.App.csproj `
        -c $Configuration `
        -r $Rid `
        --self-contained true `
        -p:PublishAot=true `
        -p:DebugType=none `
        -p:DebugSymbols=false `
        -o $publishDir
    if ($LASTEXITCODE -ne 0) { throw "dotnet publish failed with exit code $LASTEXITCODE." }

    Get-ChildItem -Path $publishDir -Recurse -Filter *.pdb | Remove-Item -Force

    wix extension add --global WixToolset.UI.wixext/6.0.2 | Out-Null
    wix build packaging\windows\Image2Client.wxs `
        -ext WixToolset.UI.wixext `
        -d PublishDir=$publishDir `
        -pdbtype none `
        -o $msiPath
    if ($LASTEXITCODE -ne 0) { throw "wix build failed with exit code $LASTEXITCODE." }

    if (Test-Path $wixPdbPath) {
        Remove-Item $wixPdbPath -Force
    }

    Write-Host "Created $msiPath"
}
finally {
    Pop-Location
}
