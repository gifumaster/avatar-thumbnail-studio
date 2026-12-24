param([string]$Output="AvatarThumbnailStudio.exe",[switch]$TestBuild)
$ErrorActionPreference='Stop'
Push-Location $PSScriptRoot
try {
    $fx="$env:windir\Microsoft.NET\Framework64\v4.0.30319"
    $refs=Get-ChildItem "$fx\WPF" -Filter '*.dll' | Where-Object BaseName -In WindowsBase,PresentationCore,PresentationFramework | ForEach-Object {"/r:$($_.FullName)"}
    $flags=@('/optimize+')
    if($TestBuild){$flags+=@('/define:STUDIO_TEST')}
    & "$fx\csc.exe" /nologo /target:winexe /platform:x64 /win32icon:Studio.ico "/out:$Output" /r:Microsoft.VisualBasic.dll /r:System.Windows.Forms.dll /r:System.Xaml.dll /r:System.Web.Extensions.dll /r:Microsoft.CSharp.dll @refs @flags /resource:Studio.png /resource:Studio.xaml /resource:prompt.txt Studio.cs Manual.cs Engine.cs
    if($LASTEXITCODE){throw 'Build failed'}
} finally {Pop-Location}
