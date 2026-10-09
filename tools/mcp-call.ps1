# Runs a C# snippet file inside the Unity Editor through MCP execute_code.
# Usage: tools/mcp-call.ps1 -CodeFile tools/mcp-args/diag_cesium.cs
param([Parameter(Mandatory = $true)][string]$CodeFile)
$code = [IO.File]::ReadAllText((Resolve-Path $CodeFile))
$args = @{ action = "execute"; code = $code; safety_checks = $true } | ConvertTo-Json -Compress
$tmp = [IO.Path]::GetTempFileName()
[IO.File]::WriteAllText($tmp, $args)
& "$PSScriptRoot\unity-mcp.ps1" -Tool execute_code -ArgsFile $tmp
Remove-Item $tmp -ErrorAction SilentlyContinue
