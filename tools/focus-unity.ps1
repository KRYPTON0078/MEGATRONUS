# Brings the Unity Editor window to the foreground so it picks up file changes (auto-refresh on focus).
Add-Type @"
using System; using System.Runtime.InteropServices;
public class FocusWin {
  [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr h);
  [DllImport("user32.dll")] public static extern bool ShowWindow(IntPtr h, int c);
}
"@
$p = Get-Process Unity -ErrorAction SilentlyContinue | Where-Object { $_.MainWindowTitle -like "CYPHER*" } | Select-Object -First 1
if (-not $p) { "Unity CYPHER window not found"; exit 1 }
[FocusWin]::ShowWindow($p.MainWindowHandle, 9) | Out-Null
[FocusWin]::SetForegroundWindow($p.MainWindowHandle) | Out-Null
"focused: $($p.MainWindowTitle)"
