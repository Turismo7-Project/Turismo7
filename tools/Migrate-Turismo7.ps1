# FEAT-RT-301: side-by-side migration from the verified 2.0.1 installation.
[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$Original,
    [Parameter(Mandatory)][string]$Candidate,
    [Parameter(Mandatory)][string]$Backup
)
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
function Assert-PlainPath([string]$Path) {
    while ($Path) {
        if (Test-Path -LiteralPath $Path) {
            $item = Get-Item -Force -LiteralPath $Path
            if ($item.Attributes -band [IO.FileAttributes]::ReparsePoint) { throw "Link: $Path" }
        }
        $Path = [IO.Path]::GetDirectoryName($Path)
    }
}
function Get-PlayerFiles([string]$Path) {
    Assert-PlainPath $Path
    $item = Get-Item -Force -LiteralPath $Path
    if ($item.PSIsContainer) {
        foreach ($child in (Get-ChildItem -LiteralPath $Path -Force)) { Get-PlayerFiles $child.FullName }
    } else { $item }
}
function Copy-Verified([string]$Source, [string]$Destination, [string]$Hash) {
    Assert-PlainPath $Destination
    if (!(Test-Path -LiteralPath $Destination)) {
        # FIX-RT-303: only expose a complete, verified file at the final path.
        $parent = [IO.Path]::GetDirectoryName($Destination)
        [void][IO.Directory]::CreateDirectory($parent)
        Assert-PlainPath $parent
        $temp = Join-Path $parent ('.turismo7-' + [guid]::NewGuid().ToString('N') + '.tmp')
        $owned = $false
        try {
            $inputFile = [IO.File]::OpenRead($Source)
            try {
                $outputFile = [IO.File]::Open($temp, 'CreateNew', 'Write', 'None')
                $owned = $true
                try {
                    $inputFile.CopyTo($outputFile)
                    $outputFile.Flush($true)
                } finally { $outputFile.Dispose() }
            } finally { $inputFile.Dispose() }
            if ((Get-FileHash -LiteralPath $temp -Algorithm SHA256).Hash -ne $Hash) {
                throw "Source changed during migration: $Source"
            }
            [IO.File]::Move($temp, $Destination)
            $owned = $false
        } finally {
            if ($owned) { [IO.File]::Delete($temp) }
        }
    }
    if ((Get-FileHash -LiteralPath $Destination -Algorithm SHA256).Hash -ne $Hash) {
        throw "Checksum mismatch: $Destination"
    }
}
$roots = @($Original,$Candidate,$Backup) | ForEach-Object {
    $p = [IO.Path]::GetFullPath($ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($_))
    if ($p -eq [IO.Path]::GetPathRoot($p)) { throw 'Use dedicated folders' }
    $p = $p.TrimEnd([char[]]@('/','\'))
    Assert-PlainPath $p
    $p + [IO.Path]::DirectorySeparatorChar
}
$Original,$Candidate,$Backup = $roots
for ($i=0; $i -lt 3; $i++) {
    for ($j=0; $j -lt 3; $j++) {
        if ($i -ne $j -and $roots[$i].StartsWith($roots[$j],[StringComparison]::OrdinalIgnoreCase)) {
            throw 'Migration folders must be separate'
        }
    }
}
foreach ($root in @($Original,$Candidate)) {
    $manifest = Join-Path $root 'Turismo7-BuildManifest.json'
    $exe = Join-Path $root 'Turismo7.exe'
    Assert-PlainPath $manifest
    Assert-PlainPath $exe
    $info = Get-Content -Raw -LiteralPath $manifest | ConvertFrom-Json
    $digest = (Get-FileHash -LiteralPath $exe -Algorithm SHA256).Hash
    if ($info.product -cne 'Turismo7' -or $info.platform -cne 'Windows x64' -or
        $info.flavor -cne 'Release' -or $digest -ne $info.launcher_sha256) { throw 'Invalid installation' }
    if ($root -eq $Original) {
        if ($info.version -ne '2.0.1' -or $digest -ne 'd5e00bab0a414dec124798b48c04679aa8b62495f13754357c10d405ed058780') {
            throw 'Expected official Turismo7 2.0.1'
        }
    } elseif ($info.version -ne '1.0.0' -or $info.generation -cne 'turismo7-relaunch') {
        throw 'Expected Turismo7 1.0.0 relaunch'
    }
}
$paths = @('user/accounts','user/savedata','user/custom_configs','user/input_config','user/users.json',
    'launcher/profiles','Turismo7-Launcher.ini','RyGT-Launcher.ini','CUSA24769.Turismo7.ini',
    'CUSA03220.Turismo7.ini','CUSA24769.RyGT.ini','CUSA03220.RyGT.ini','RyGT.ini','RyGT7.ini')
$files = @(foreach ($relative in $paths) {
    $source = Join-Path $Original $relative
    if (!(Test-Path -LiteralPath $source)) { continue }
    foreach ($file in (Get-PlayerFiles $source)) {
        $name = $file.FullName.Substring($Original.Length)
        if ($file.Extension -in '.exe','.dll','.ps1','.cmd','.bat','.prx','.lnk','.com','.vbs','.js') {
            throw "Unexpected program file: $name"
        }
        $hash = (Get-FileHash -LiteralPath $file.FullName -Algorithm SHA256).Hash
        foreach ($folder in @($Backup,$Candidate)) {
            $dest = Join-Path $folder $name
            Assert-PlainPath $dest
            if ((Test-Path -LiteralPath $dest) -and (Get-FileHash -LiteralPath $dest -Algorithm SHA256).Hash -ne $hash) {
                throw "Existing file differs: $dest"
            }
        }
        [pscustomobject]@{Name=$name;Hash=$hash}
    }
})
foreach ($file in $files) { Copy-Verified ($Original+$file.Name) ($Backup+$file.Name) $file.Hash }
foreach ($file in $files) { Copy-Verified ($Backup+$file.Name) ($Candidate+$file.Name) $file.Hash }
Write-Output "Verified player files: $($files.Count)"
