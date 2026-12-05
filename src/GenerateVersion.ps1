param(
    [string]$Version,
    [string]$ApiVersion,
    [string]$OutFile
)
$content = "namespace Amethyst { internal static class VersionInfo { public const string PluginVersion = `"$Version`"; public const string PluginApiVersion = `"$ApiVersion`"; } }"
Set-Content -LiteralPath $OutFile -Value $content -Encoding UTF8 -NoNewline
