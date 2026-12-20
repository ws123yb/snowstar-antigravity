param([switch]$Test,[switch]$Live)
$ErrorActionPreference='Stop'
Push-Location (Split-Path -Parent $PSScriptRoot)
try {
    & "$PSScriptRoot\portable.ps1" -Test:$Test -Live:$Live
    New-Item -ItemType Directory -Path 'sidecars\companion' -Force | Out-Null
    Copy-Item -LiteralPath 'dist\Snowstar-Pet.exe' -Destination 'sidecars\companion\Snowstar.exe' -Force
} finally {Pop-Location}
