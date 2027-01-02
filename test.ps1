$ErrorActionPreference='Stop'
Push-Location $PSScriptRoot
try {
    $dir=Join-Path $env:TEMP ("Studio "+[Guid]::NewGuid())
    New-Item -ItemType Directory -Path $dir | Out-Null
    Copy-Item LayoutPresets $dir -Recurse
    & .\build.ps1 -Output "$dir\StudioTest.exe" -TestBuild
    Add-Type -AssemblyName System.Drawing
    foreach($name in '自作 test','result'){
        $b=New-Object Drawing.Bitmap 512,400
        $g=[Drawing.Graphics]::FromImage($b)
        $g.Clear([Drawing.Color]::White)
        $g.FillRectangle([Drawing.Brushes]::Teal,80,60,350,280)
        $g.FillEllipse([Drawing.Brushes]::Gold,120,105,120,120)
        $b.Save("$dir\$name.png",[Drawing.Imaging.ImageFormat]::Png)
        $g.Dispose()
        $b.Dispose()
    }
    $line=& "$dir\StudioTest.exe" --test "$dir\自作 test.png" "$dir\result.png" 2>&1 | Out-String
    if($LASTEXITCODE -or $line -notmatch 'PASS '){throw $line}
    $line -split "`n" | Where-Object {$_ -match '^1000 records'}
    'WPF tests passed'
    $pairLog=& "$dir\StudioTest.exe" --test --pair-test 2>&1 | Out-String
    if($LASTEXITCODE){throw "Pair test failed $pairLog"}
    'Pair tests passed'
    & "$env:windir\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo "/out:$dir\Offline.exe" /r:System.Web.Extensions.dll /r:Microsoft.CSharp.dll Offline.cs Engine.cs
    if($LASTEXITCODE){throw 'Compile failed'}
    & "$dir\Offline.exe"
    if($LASTEXITCODE){throw 'CLI simulation failed'}
} finally { Pop-Location }
