# FIX-RT-303: compile the actual file backup methods separately from Windows Forms.
$ErrorActionPreference = 'Stop'
$source = Get-Content -Raw -LiteralPath "$PSScriptRoot/../loader/ZipUpdater.cs"
function Get-Section([string]$First, [string]$Next) {
    $start = $source.IndexOf($First, [StringComparison]::Ordinal)
    if ($start -lt 0) { throw "Missing $First" }
    $end = $source.IndexOf($Next, $start, [StringComparison]::Ordinal)
    if ($end -lt 0) { throw "Missing $Next" }
    $source.Substring($start, $end - $start)
}
Add-Type -TypeDefinition @"
using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
public static class PlayerBackupTest {
    $(Get-Section 'const string InvalidPackage' 'static readonly JavaScriptSerializer')
    $(Get-Section 'static readonly Regex DeviceName' 'internal static string RestartPath')
    $(Get-Section 'static string Hash' 'static bool ProgramFile')
    $(Get-Section 'static void CopyUserPath' 'static Record VerifyAndUnpack')
    public static void Run(string root, string tx) { BackupUserData(root, tx); }
}
"@
$root = [IO.Directory]::CreateTempSubdirectory('turismo7-backup-').FullName
try {
    $tx = Join-Path $root 'transaction'
    $save = Join-Path $root 'user/savedata/slot [1]/progress.bin'
    $copy = Join-Path $tx 'player-data/user/savedata/slot [1]/progress.bin'
    [void][IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($save))
    [IO.File]::WriteAllBytes($save,[byte[]](0..255))
    [IO.File]::WriteAllText((Join-Path $root 'Turismo7.exe'),'exclude')
    [PlayerBackupTest]::Run($root,$tx)
    $hash = (Get-FileHash -LiteralPath $save).Hash
    if ((Get-FileHash -LiteralPath $copy).Hash -ne $hash) { throw 'Backup differs' }
    if (Test-Path -LiteralPath "$tx/player-data/Turismo7.exe") { throw 'Unexpected file' }
    [IO.File]::WriteAllText($save,'changed')
    $rejected = $false
    try { [PlayerBackupTest]::Run($root,$tx) }
    catch { if ($_.Exception.GetBaseException() -isnot [IO.IOException]) { throw }; $rejected = $true }
    if (!$rejected -or (Get-FileHash -LiteralPath $copy).Hash -ne $hash) { throw 'Backup overwritten' }
    Write-Output 'Player backup: hash, scope and collision checks passed'
} finally {
    [IO.Directory]::Delete($root,$true)
}
