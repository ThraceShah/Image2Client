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
    & .\scripts\build-windows-msi.ps1 -Rid $Rid -Configuration $Configuration
    if ($LASTEXITCODE -ne 0) { throw "Windows MSI build failed with exit code $LASTEXITCODE." }
}
finally {
    Pop-Location
}
