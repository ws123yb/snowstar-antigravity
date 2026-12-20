param([switch]$Test,[switch]$Live)
$ErrorActionPreference='Stop'
Push-Location (Split-Path -Parent $PSScriptRoot)
try {
    $fx=Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
    $refs=@("/r:$fx\WPF\UIAutomationClient.dll","/r:$fx\WPF\UIAutomationTypes.dll","/r:$fx\WPF\WindowsBase.dll","/r:System.Drawing.dll","/r:System.Windows.Forms.dll")
    $sources=@("windows\Anchor.cs","windows\Layer.cs","windows\Motion.cs","windows\Painter.cs","windows\Snowstar.cs")
    $options=@('/nologo','/optimize+','/platform:x64','/resource:art\cat.png,cat.png','/resource:art\walk.png,walk.png','/resource:art\star.png,star.png')
    $out='sidecars\companion'
    New-Item -ItemType Directory -Path $out -Force | Out-Null
    & "$fx\csc.exe" @options @refs /target:winexe "/out:$out\Snowstar.exe" @sources
    if($LASTEXITCODE -ne 0){throw 'Compilation failed'}
    if($Test) {
        New-Item -ItemType Directory -Path .work/poses -Force | Out-Null
        & "$fx\csc.exe" @options @refs /main:Snowstar.Tests /out:.work\SnowstarTests.exe @sources windows\Tests.cs
        if($LASTEXITCODE -ne 0){throw 'Test compilation failed'}
        $flags=@('.work/poses')
        if($Live){$flags+='--live'}
        & .\.work\SnowstarTests.exe @flags
        if($LASTEXITCODE -ne 0){throw 'Tests failed'}
    }
} finally {Pop-Location}
