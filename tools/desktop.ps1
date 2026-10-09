# Minimal desktop driver for apps without a CLI (Epic Games Launcher).
#   tools/desktop.ps1 -Shot out.png                 full-screen capture (physical pixels)
#   tools/desktop.ps1 -Click 1200,640               left click at physical pixel coordinates
#   tools/desktop.ps1 -Focus EpicGamesLauncher      bring a process' main window to front
param(
  [string]$Shot = "",
  [int[]]$Click = @(),
  [string]$Focus = ""
)
$ErrorActionPreference = "Stop"
Add-Type -AssemblyName System.Drawing
Add-Type @"
using System;
using System.Runtime.InteropServices;
public static class Desk {
  [DllImport("user32.dll")] public static extern bool SetProcessDPIAware();
  [DllImport("user32.dll")] public static extern int GetSystemMetrics(int i);
  [DllImport("user32.dll")] public static extern bool SetCursorPos(int x, int y);
  [DllImport("user32.dll")] public static extern void mouse_event(uint f, uint x, uint y, uint d, UIntPtr e);
  [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr h);
  [DllImport("user32.dll")] public static extern bool ShowWindow(IntPtr h, int c);
}
"@
[Desk]::SetProcessDPIAware() | Out-Null

if ($Focus) {
  $p = Get-Process -Name $Focus -ErrorAction SilentlyContinue | Where-Object { $_.MainWindowHandle -ne 0 } | Select-Object -First 1
  if ($p) { [Desk]::ShowWindow($p.MainWindowHandle, 9) | Out-Null; [Desk]::SetForegroundWindow($p.MainWindowHandle) | Out-Null; "focused $Focus" }
  else { "no window for $Focus" }
  Start-Sleep -Milliseconds 600
}
if ($Click.Count -eq 2) {
  [Desk]::SetCursorPos($Click[0], $Click[1]) | Out-Null
  Start-Sleep -Milliseconds 120
  [Desk]::mouse_event(0x0002, 0, 0, 0, [UIntPtr]::Zero)
  Start-Sleep -Milliseconds 60
  [Desk]::mouse_event(0x0004, 0, 0, 0, [UIntPtr]::Zero)
  "clicked $($Click[0]),$($Click[1])"
  Start-Sleep -Milliseconds 800
}
if ($Shot) {
  $w = [Desk]::GetSystemMetrics(0); $h = [Desk]::GetSystemMetrics(1)
  $bmp = New-Object System.Drawing.Bitmap $w, $h
  $g = [System.Drawing.Graphics]::FromImage($bmp)
  $g.CopyFromScreen(0, 0, 0, 0, $bmp.Size)
  $bmp.Save($Shot, [System.Drawing.Imaging.ImageFormat]::Png)
  $g.Dispose(); $bmp.Dispose()
  "shot ${w}x${h} -> $Shot"
}
