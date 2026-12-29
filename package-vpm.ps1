param([string]$Destination = "$PSScriptRoot/dist")
$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.IO.Compression.FileSystem
$root=Join-Path $PSScriptRoot 'Bridge'
$manifest=Get-Content "$root/package.json" -Raw | ConvertFrom-Json
$id=$manifest.name
$v=$manifest.version
# The VRC SDK requirement is independent of Studio/Bridge release numbers.
# Update this supported range deliberately when dropping SDK compatibility.
$expectedSdkRange='>=3.10.2 <4.0.0'
if($manifest.vpmDependencies.'com.vrchat.avatars' -ne $expectedSdkRange){throw "Invalid VRChat SDK dependency; expected $expectedSdkRange"}
if($env:GITHUB_REF_TYPE -eq 'tag' -and $env:GITHUB_REF_NAME -ne "v$v"){throw 'VPM tag mismatch'}
$repo='https://github.com/gifumaster/avatar-thumbnail-studio/releases'
$out=[IO.Directory]::CreateDirectory($Destination).FullName
$file="$id-$v.zip"
$zip=Join-Path $out $file
$temp=Join-Path $out ([guid]::NewGuid().ToString('N')+'.zip')
Add-Type -AssemblyName System.IO.Compression
$archive=[IO.Compression.ZipFile]::Open($temp,[IO.Compression.ZipArchiveMode]::Create)
try {
    foreach($item in Get-ChildItem $root -File -Recurse){
        $entry=$item.FullName.Substring($root.Length+1).Replace('\','/')
        [void][IO.Compression.ZipFileExtensions]::CreateEntryFromFile($archive,$item.FullName,$entry)
    }
} finally { $archive.Dispose() }
Move-Item -LiteralPath $temp -Destination $zip -Force
$manifest | Add-Member url "$repo/download/v$v/$file"
$manifest | Add-Member zipSHA256 (Get-FileHash $zip -Algorithm SHA256).Hash.ToLowerInvariant()
$listing=@{
  name='Avatar Thumbnail Studio'
  id="$id.repo"
  url="$repo/latest/download/index.json"
  author=@{name='gifumaster'}
  packages=@{$id=@{versions=@{$v=$manifest}}}
}
[IO.File]::WriteAllText("$out/index.json",($listing|ConvertTo-Json -Depth 12))
Write-Output $zip
