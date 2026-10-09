# Minimal MCP-over-HTTP client for the MCP for Unity server (http://localhost:8080/mcp).
# Usage: tools/unity-mcp.ps1 -Tool read_console -ArgsJson '{"action":"get","types":["error"]}'
# Images returned by a tool are written next to -ImageOut (png).
param(
  [Parameter(Mandatory = $true)][string]$Tool,
  [string]$ArgsJson = "{}",
  [string]$ArgsFile = "",
  [string]$ImageOut = "",
  [string]$Url = "http://localhost:8080/mcp",
  [int]$TimeoutSec = 600
)
$ErrorActionPreference = "Stop"
if ($ArgsFile) { $ArgsJson = [IO.File]::ReadAllText((Resolve-Path $ArgsFile)) }

function Read-Rpc($resp) {
  $text = $resp.Content
  if ($text -is [byte[]]) { $text = [Text.Encoding]::UTF8.GetString($text) }
  $data = ($text -split "`n" | Where-Object { $_ -like "data:*" } | Select-Object -Last 1)
  if ($data) { return ($data.Substring(5) | ConvertFrom-Json) }
  return ($text | ConvertFrom-Json)
}

$h = @{ "Accept" = "application/json, text/event-stream"; "Content-Type" = "application/json" }
$init = '{"jsonrpc":"2.0","id":1,"method":"initialize","params":{"protocolVersion":"2025-06-18","capabilities":{},"clientInfo":{"name":"unity-mcp.ps1","version":"1"}}}'
$r = Invoke-WebRequest -UseBasicParsing -Uri $Url -Method Post -Headers $h -Body $init -TimeoutSec 30
$h["mcp-session-id"] = $r.Headers["mcp-session-id"]
Invoke-WebRequest -UseBasicParsing -Uri $Url -Method Post -Headers $h -Body '{"jsonrpc":"2.0","method":"notifications/initialized"}' -TimeoutSec 30 | Out-Null

$body = '{"jsonrpc":"2.0","id":2,"method":"tools/call","params":{"name":"' + $Tool + '","arguments":' + $ArgsJson + '}}'
$resp = Invoke-WebRequest -UseBasicParsing -Uri $Url -Method Post -Headers $h -Body ([Text.Encoding]::UTF8.GetBytes($body)) -TimeoutSec $TimeoutSec
$msg = Read-Rpc $resp
if ($msg.error) { "RPC ERROR: " + ($msg.error | ConvertTo-Json -Compress -Depth 8); exit 1 }

$i = 0
foreach ($c in $msg.result.content) {
  if ($c.type -eq "text") { $c.text }
  elseif ($c.type -eq "image" -and $ImageOut) {
    $path = if ($i -eq 0) { $ImageOut } else { $ImageOut -replace '\.png$', "_$i.png" }
    [IO.File]::WriteAllBytes($path, [Convert]::FromBase64String($c.data)); "IMAGE -> $path"; $i++
  }
}
