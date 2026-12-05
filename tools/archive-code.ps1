
param(
    [string]   $ArchiveDir = 'C:\Users\Administrator\Desktop\AmeCode',
    [string]   $SourceDir  = (Join-Path (Split-Path $PSScriptRoot -Parent) 'src'),
    [string[]] $Files,
    [int]      $Hours = 24,
    [switch]   $All,
    [switch]   $List
)

$ErrorActionPreference = 'Stop'

if (-not (Test-Path -LiteralPath $ArchiveDir)) {
    New-Item -ItemType Directory -Path $ArchiveDir -Force | Out-Null
}

if ($List) {
    Get-ChildItem -LiteralPath $ArchiveDir -Filter *.cs |
        Sort-Object LastWriteTime -Descending |
        Select-Object Name, Length, LastWriteTime |
        Format-Table -AutoSize
    return
}

if ($Files) {
    $targets = foreach ($f in $Files) {
        $p = if ([IO.Path]::IsPathRooted($f)) { $f } else { Join-Path (Get-Location) $f }
        if (-not (Test-Path -LiteralPath $p)) { Write-Warning "跳过（不存在）：$f"; continue }
        Get-Item -LiteralPath $p
    }
}
elseif ($All) {
    $targets = Get-ChildItem -LiteralPath $SourceDir -Recurse -Filter *.cs |
        Where-Object { $_.FullName -notmatch '\\(obj|bin)\\' }
}
else {
    $cutoff = (Get-Date).AddHours(-$Hours)
    $targets = Get-ChildItem -LiteralPath $SourceDir -Recurse -Filter *.cs |
        Where-Object { $_.FullName -notmatch '\\(obj|bin)\\' -and $_.LastWriteTime -ge $cutoff }
}

$targets = @($targets)
if ($targets.Count -eq 0) {
    Write-Host "没有需要存档的文件（最近 $Hours 小时内无改动）。用 -All 可全量存档。" -ForegroundColor Yellow
    return
}

$stamp = (Get-Date).ToString('yyyyMMdd_HHmm')

foreach ($t in ($targets | Sort-Object FullName -Unique)) {
    $base = [IO.Path]::GetFileNameWithoutExtension($t.Name)
    $out  = Join-Path $ArchiveDir ("{0}_{1}.cs" -f $base, $stamp)
    Copy-Item -LiteralPath $t.FullName -Destination $out -Force

    $rel = $t.FullName
    if ($rel.StartsWith($SourceDir, [StringComparison]::OrdinalIgnoreCase)) {
        $rel = 'src' + $rel.Substring($SourceDir.Length)
    }
    Add-Content -LiteralPath (Join-Path $ArchiveDir '_index.txt') -Encoding utf8 `
        -Value ("{0}`t{1}`t{2}" -f (Split-Path $out -Leaf), $rel, (Get-Date).ToString('yyyy-MM-dd HH:mm'))

    "{0,-42} -> {1}  ({2} bytes)" -f $t.Name, (Split-Path $out -Leaf), $t.Length
}

Write-Host "`n已存档 $($targets.Count) 个文件到 $ArchiveDir" -ForegroundColor Green
Write-Host "还原：把存档复制回 src 下对应路径即可（_index.txt 里有原始路径记录）。" -ForegroundColor DarkGray
