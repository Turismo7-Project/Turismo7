# FIX-RT-298: only sign with a supplied identity. Keep the password out of argv.
param([Parameter(Mandatory=$true)][string[]]$Path)
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
if (!$env:CODESIGN_PFX_BASE64 -or !$env:CODESIGN_PFX_PASSWORD) {
    throw 'Signing requires both PFX secrets'
}
$bytes = [Convert]::FromBase64String($env:CODESIGN_PFX_BASE64)
$cert = $null
try {
    $cert = [Security.Cryptography.X509Certificates.X509Certificate2]::new(
        $bytes, $env:CODESIGN_PFX_PASSWORD,
        [Security.Cryptography.X509Certificates.X509KeyStorageFlags]::EphemeralKeySet)
    if (!$cert.HasPrivateKey) { throw 'Missing signing key' }
    foreach ($file in $Path) {
        $null = Set-AuthenticodeSignature -LiteralPath $file -Certificate $cert -HashAlgorithm SHA256 -TimestampServer 'http://timestamp.digicert.com'
        $signature = Get-AuthenticodeSignature -LiteralPath $file
        if ($signature.Status -ne 'Valid' -or !$signature.TimeStamperCertificate -or
            $signature.SignerCertificate.Thumbprint -ne $cert.Thumbprint) {
            throw "Failed to verify Authenticode signature and timestamp for $file"
        }
    }
} finally {
    if ($cert) { $cert.Dispose() }
    [Array]::Clear($bytes, 0, $bytes.Length)
}
