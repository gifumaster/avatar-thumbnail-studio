param([switch]$Initialize,[string]$Zip,[string]$RecoveryPem,[switch]$VerifyOnly)
$ErrorActionPreference='Stop'
if($RecoveryPem){
    if($Initialize -or $PSVersionTable.PSVersion -lt [version]"7.5"){throw "Use PowerShell 7.5+ without -Initialize"}
    $pub=Join-Path $PSScriptRoot "RecoveryKey.xml"
    $key=[Security.Cryptography.RSA]::Create()
    $secret=Read-Host "Recovery password" -AsSecureString
    $password=[Net.NetworkCredential]::new("",$secret).Password
    try{$key.ImportFromEncryptedPem([char[]][IO.File]::ReadAllText((Resolve-Path -LiteralPath $RecoveryPem).Path),[char[]]$password)}
    finally{$password=$null;$secret.Dispose()}
}else{
$params=New-Object Security.Cryptography.CspParameters 24
$params.KeyContainerName='AvatarThumbnailStudio.Release.1'
$params.Flags=[Security.Cryptography.CspProviderFlags]::UseNonExportableKey
$pub=Join-Path $PSScriptRoot 'UpdateKey.xml'
if($Initialize){
    if(Test-Path $pub){throw 'Public key already exists'}
}else{
    $params.Flags=[Security.Cryptography.CspProviderFlags]::UseExistingKey
}
$key=[Security.Cryptography.RSACryptoServiceProvider]::new(3072,$params)
}
try {
    if($Initialize){
        [IO.File]::WriteAllText($pub,$key.ToXmlString($false))
        return
    }
    if($key.ToXmlString($false) -cne [IO.File]::ReadAllText($pub)){throw 'Wrong key'}
    if($VerifyOnly){Write-Output "Key matches";return}
    $file=Get-Item -LiteralPath $Zip
    if($file.Name -cnotmatch '^AvatarThumbnailStudio-(v[0-9]+\.[0-9]+\.[0-9]+)-win-x64\.zip$'){throw 'Unexpected filename'}
    $tag=$Matches[1]
    $hash=(Get-FileHash -LiteralPath $file.FullName -Algorithm SHA256).Hash
    $expiry=[DateTime]::UtcNow.AddYears(1).ToString('yyyy-MM-dd',[Globalization.CultureInfo]::InvariantCulture)
    $bytes=[Text.Encoding]::ASCII.GetBytes("AvatarThumbnailStudio|$tag|win-x64|$($file.Name)|$($file.Length)|$hash|$expiry")
    if($RecoveryPem){
        $signature=$key.SignData($bytes,[Security.Cryptography.HashAlgorithmName]::SHA256,[Security.Cryptography.RSASignaturePadding]::Pkcs1)
    }else{$signature=$key.SignData($bytes,'SHA256')}
    [IO.File]::WriteAllBytes($file.FullName+'.manifest',$bytes)
    [IO.File]::WriteAllBytes($file.FullName+'.manifest.sig',$signature)
}finally{$key.Dispose()}
