param(
    [string]$Rid = "win-x64",
    [string]$Configuration = "Release",
    [string]$Workspace = "$env:USERPROFILE\Image2Client-build"
)

$ErrorActionPreference = "Stop"

if (-not [System.IO.Path]::IsPathRooted($Workspace)) {
    $Workspace = Join-Path $env:USERPROFILE $Workspace
}

Write-Host "Windows: $([System.Runtime.InteropServices.RuntimeInformation]::OSDescription)"
Write-Host "Architecture: $([System.Runtime.InteropServices.RuntimeInformation]::OSArchitecture)"

$UserDotnet = Join-Path $env:USERPROFILE "dotnet10\dotnet.exe"
$Dotnet = "dotnet"
if (-not (Get-Command dotnet -ErrorAction SilentlyContinue)) {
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

& $Dotnet --info

Push-Location $Workspace
try {
    & $Dotnet restore Image2Client.slnx
    if ($LASTEXITCODE -ne 0) { throw "dotnet restore failed with exit code $LASTEXITCODE." }
    & $Dotnet test Image2Client.slnx -c $Configuration --no-restore
    if ($LASTEXITCODE -ne 0) { throw "dotnet test failed with exit code $LASTEXITCODE." }

    $publishDir = Join-Path $Workspace "artifacts\publish\$Rid"
    & $Dotnet publish src\Image2Client.App\Image2Client.App.csproj `
        -c $Configuration `
        -r $Rid `
        --self-contained true `
        -p:PublishAot=true `
        -o $publishDir
    if ($LASTEXITCODE -ne 0) { throw "dotnet publish failed with exit code $LASTEXITCODE." }

    if (Get-Command wix -ErrorAction SilentlyContinue) {
        $msiDir = Join-Path $Workspace "artifacts\msi"
        New-Item -ItemType Directory -Force -Path $msiDir | Out-Null
        wix build packaging\windows\Image2Client.wxs `
            -d PublishDir=$publishDir `
            -o (Join-Path $msiDir "Image2Client-$Rid.msi")
    } else {
        Write-Warning "WiX CLI was not found on PATH; MSI generation skipped."
    }
}
finally {
    Pop-Location
}
