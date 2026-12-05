
[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)][string]$Source,
    [Parameter(Mandatory = $true)][string]$TargetDir,
    [string]$Version = ''
)

$ErrorActionPreference = 'Stop'

function Write-Info($msg) { Write-Host "[deploy] $msg" }
function Write-Warn($msg) { Write-Host "[deploy][warn] $msg" -ForegroundColor Yellow }

function Get-Sha256($path) {
    $sha = [System.Security.Cryptography.SHA256]::Create()
    try {
        $fs = [System.IO.File]::Open($path, [System.IO.FileMode]::Open, [System.IO.FileAccess]::Read, [System.IO.FileShare]::Read)
        try { return [BitConverter]::ToString($sha.ComputeHash($fs)).Replace('-', '') }
        finally { $fs.Dispose() }
    }
    finally { $sha.Dispose() }
}

try {
    if (-not (Test-Path -LiteralPath $Source -PathType Leaf)) {
        Write-Warn "source not found: $Source (skipping deploy)"
        exit 0
    }

    if (-not (Test-Path -LiteralPath $TargetDir -PathType Container)) {
        Write-Warn "target dir not found: $TargetDir (skipping deploy)"
        exit 0
    }

    $name = [System.IO.Path]::GetFileName($Source)
    $dest = Join-Path $TargetDir $name

    $gameRoot = (Get-Item -LiteralPath $TargetDir).Parent.Parent.FullName
    $proc = Get-Process -Name 'Among Us' -ErrorAction SilentlyContinue | Where-Object {
        $path = $null
        try { $path = $_.Path } catch { }
        if (-not $path) { return $true }
        return $path.StartsWith($gameRoot, [System.StringComparison]::OrdinalIgnoreCase)
    }
    if ($proc) {
        Write-Warn "Among Us is running (PID: $($proc.Id -join ','))."
        Write-Warn "Skipped deploy: the game holds the DLL. Close the game and rebuild to deploy."
        exit 0
    }

    if (Test-Path -LiteralPath $dest -PathType Leaf) {
        try {
            Copy-Item -LiteralPath $dest -Destination "$dest.bak" -Force
        } catch {
            Write-Warn "could not back up old file (continuing): $($_.Exception.Message)"
        }
    }

    Copy-Item -LiteralPath $Source -Destination $dest -Force

    $srcLen  = (Get-Item -LiteralPath $Source).Length
    $dstLen  = (Get-Item -LiteralPath $dest).Length
    $srcHash = Get-Sha256 $Source
    $dstHash = Get-Sha256 $dest

    if ($srcLen -ne $dstLen -or $srcHash -ne $dstHash) {
        Write-Warn "VERIFY FAILED! source $srcLen B / target $dstLen B -- the file may be incomplete."
        Write-Warn "Please check manually: $dest"
        exit 0
    }

    $ver = if ($Version) { " v$Version" } else { '' }
    Write-Info "deployed$ver -> $dest"
    Write-Info "  size $dstLen B  SHA256 $($dstHash.Substring(0,16))..."
    Write-Info "  restart Among Us to apply."
}
catch {
    Write-Warn "deploy error (ignored, build result unaffected): $($_.Exception.Message)"
}

exit 0
