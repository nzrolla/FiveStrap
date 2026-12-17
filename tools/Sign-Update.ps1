param(
 [Parameter(Mandatory)][ValidatePattern('^v[0-9]{1,5}\.[0-9]{1,5}\.[0-9]{1,5}$')][string]$Tag,
 [Parameter(Mandatory)][string]$Directory
)
$ErrorActionPreference='Stop'
$params=[System.Security.Cryptography.CspParameters]::new(24)
$params.KeyContainerName='nzrolla.FiveStrap.Release.1'
$params.Flags=[System.Security.Cryptography.CspProviderFlags]::UseExistingKey

$key=[Security.Cryptography.RSACryptoServiceProvider]::new($params)
try {
 $der=[Convert]::FromBase64String((Get-Content -Raw "$PSScriptRoot/../update-key.txt"))
 if([Convert]::ToBase64String($key.ExportParameters($false).Modulus) -cne [Convert]::ToBase64String($der[9..392])){throw 'Wrong signing key'}
 $files=[ordered]@{win='FiveStrap-1.6.exe';mac='FiveStrap-macOS.zip'}
 foreach($platform in $files.Keys){
  $file=$files[$platform]
  $hash=(Get-FileHash -Algorithm SHA256 -LiteralPath (Join-Path $Directory $file)).Hash.ToLowerInvariant()
  $message=[Text.Encoding]::ASCII.GetBytes("FiveStrap|$Tag|$file|$hash")
  $signature=$key.SignData($message,'SHA256')
  if(!$key.VerifyData($message,'SHA256',$signature)){throw 'Failed to verify signature'}
  "<!-- fivestrap-${platform}:$([Convert]::ToBase64String($signature)) -->"
 }
}finally{$key.Dispose()}
