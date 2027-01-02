param([string]$Output="AvatarThumbnailStudio.exe",[switch]$TestBuild)
$ErrorActionPreference='Stop'
Push-Location $PSScriptRoot
try {
    $fx="$env:windir\Microsoft.NET\Framework64\v4.0.30319"
    $refs=Get-ChildItem "$fx\WPF" -Filter '*.dll' | Where-Object BaseName -In WindowsBase,PresentationCore,PresentationFramework | ForEach-Object {"/r:$($_.FullName)"}
    # Only explicitly reviewed official images may be treated as replaceable by the updater.
    $catalog=Get-Content -LiteralPath OfficialLayouts.txt -Encoding UTF8
    foreach($image in Get-ChildItem -LiteralPath LayoutPresets -File -Filter "*.png"){
        if($catalog -notcontains "$((Get-FileHash -LiteralPath $image.FullName -Algorithm SHA256).Hash)  $($image.Name)"){
            throw "Check official preset and update OfficialLayouts.txt before packaging: $($image.Name)"
        }
    }
    $flags=@('/optimize+')
    $sources=@("BackupRetention.cs","ArtStyles.cs","Updates.cs","PairHistory.cs","Pair.cs","Studio.cs","Settings.cs","Preferences.cs","Sessions.cs","History.cs","HistoryLoading.cs","GalleryPanel.cs","FaceLibrary.cs","Sketch.cs","Repair.cs","Images.cs","Prompts.cs","Generation.cs","UnityBridge.cs","Tags.cs","Manual.cs","Engine.cs")
    foreach($png in Get-ChildItem "$PSScriptRoot/PairDrafts/P*.png"){
        $flags+="/resource:$($png.FullName),$($png.Name)"
    }
    if($TestBuild){$sources+="StudioTests.cs";$flags+=@('/define:STUDIO_TEST')}
    & "$fx\csc.exe" /nologo /target:winexe /platform:x64 /win32icon:Studio.ico "/out:$Output" /r:System.IO.Compression.dll /r:System.IO.Compression.FileSystem.dll /r:Microsoft.VisualBasic.dll /r:System.Windows.Forms.dll /r:System.Xaml.dll /r:System.Web.Extensions.dll /r:Microsoft.CSharp.dll @refs @flags /resource:UpdateKey.xml /resource:RecoveryKey.xml /resource:OfficialLayouts.txt /resource:ArtSamples.png /resource:Studio.png /resource:Studio.xaml /resource:Repair.xaml /resource:prompt.txt /resource:tags.json @sources
    if($LASTEXITCODE){throw 'Build failed'}
} finally {Pop-Location}
