param([switch]$Test)
$ErrorActionPreference='Stop'
Push-Location (Split-Path -Parent $PSScriptRoot)
try {
    $fx=Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
    $refs=@("/r:$fx\WPF\UIAutomationClient.dll","/r:$fx\WPF\UIAutomationTypes.dll","/r:$fx\WPF\WindowsBase.dll","/r:System.Drawing.dll","/r:System.Windows.Forms.dll")
    $src=@("windows\Anchor.cs","windows\Layer.cs","windows\Motion.cs","windows\Painter.cs","windows\Snowstar.cs","windows\Portable.cs")
    $out='dist\Snowstar-Pet.exe'
    New-Item -ItemType Directory -Force -Path dist | Out-Null
    $png=[IO.File]::ReadAllBytes((Resolve-Path 'art\star.png').Path)
    # Wrap the original transparent star PNG in a single-entry Windows icon.
    $icon=[IO.BinaryWriter]::new([IO.File]::Create((Join-Path (Get-Location).Path 'dist\Snowstar.ico')))
    try {
        $icon.Write([byte[]](0,0,1,0,1,0,144,144,0,0,1,0,32,0))
        $icon.Write([int]$png.Length);$icon.Write([int]22);$icon.Write($png)
    } finally { $icon.Dispose() }
    $options=@('/nologo','/optimize+','/platform:x64','/define:PET_ONLY','/codepage:65001','/win32icon:dist\Snowstar.ico','/resource:art\cat.png,cat.png','/resource:art\walk.png,walk.png','/resource:art\star.png,star.png')
    & "$fx\csc.exe" @options @refs /target:winexe "/out:$out" @src
    if($LASTEXITCODE -ne 0){throw 'Compilation failed'}
    if($Test){
        $probe=Start-Process -FilePath $out -ArgumentList '--self-test' -PassThru -Wait -WindowStyle Hidden
        if($probe.ExitCode -ne 0){throw "Portable checks failed ($($probe.ExitCode))"}
        Write-Output 'OK Embedded artwork, icon, sizes, jump, nap'
    }
} finally {Pop-Location}
