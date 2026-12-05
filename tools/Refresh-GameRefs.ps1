
param(
    [string]$GameDir = "E:\steam\steamapps\common\Among Us"
)

$ErrorActionPreference = 'Stop'
$interop = Join-Path $GameDir 'BepInEx\interop'
$core    = Join-Path $GameDir 'BepInEx\core'
$out     = Join-Path (Split-Path $PSScriptRoot -Parent) '_refs'

foreach ($d in @($interop, $core)) {
    if (-not (Test-Path $d)) { throw "目录不存在：$d`n（interop 需要先启动一次游戏才会生成）" }
}

Write-Host "清空 $out"
New-Item -ItemType Directory -Force -Path $out | Out-Null
Get-ChildItem $out -Filter *.dll -ErrorAction SilentlyContinue | Remove-Item -Force

Write-Host "复制 interop（当前游戏真实 API）..."
Copy-Item (Join-Path $interop '*.dll') $out -Force

$coreNeeded = @(
    '0Harmony.dll'
    'Il2CppInterop.Runtime.dll'
    'Il2CppInterop.Common.dll'
    'Il2CppInterop.HarmonySupport.dll'
    'BepInEx.Core.dll'
    'BepInEx.Unity.Common.dll'
    'BepInEx.Unity.IL2CPP.dll'
)
Write-Host "补 BepInEx core..."
foreach ($n in $coreNeeded) {
    $src = Join-Path $core $n
    if (Test-Path $src) { Copy-Item $src $out -Force }
    else { Write-Warning "  缺失：$n" }
}

Write-Host ("完成：{0} 个程序集 -> {1}" -f (Get-ChildItem $out -Filter *.dll).Count, $out)

$asm = Join-Path $out 'Assembly-CSharp.dll'
if (Test-Path $asm) {
    try {
        $bytes = [System.IO.File]::ReadAllBytes($asm)
        $has = [System.Text.Encoding]::ASCII.GetString($bytes) -match 'SpiritGuideRole'
        Write-Host ("  Assembly-CSharp.dll {0} 字节；含 SpiritGuideRole（网红）: {1}" -f $bytes.Length, $has)
    } catch { }
}
