# Launch the Krypton MetaHuman UE project with a Python script; waits for the editor to exit.
# Usage: tools\ue\run_ue.ps1 -Script tools\ue\preview_presets.py [-Env @{KRYPTON_PRESETS='Bo,Kelvin'}] [-NoWait]
param(
    [Parameter(Mandatory)] [string] $Script,
    [hashtable] $Env = @{},
    [switch] $NoWait
)
$root = Resolve-Path (Join-Path $PSScriptRoot "..\..")
$editor = "C:\Program Files\Epic Games\UE_5.8\Engine\Binaries\Win64\UnrealEditor.exe"
$project = Join-Path $root "tools\ue\KryptonMH\KryptonMH.uproject"
$scriptPath = (Resolve-Path (Join-Path $root $Script)).Path
foreach ($k in $Env.Keys) { [Environment]::SetEnvironmentVariable($k, [string]$Env[$k], "Process") }
Remove-Item (Join-Path $root "tools\_cache\ue_krypton.log") -ErrorAction SilentlyContinue
$ueArgs = @("`"$project`"", "-ExecutePythonScript=`"$scriptPath`"", "-nosplash", "-nop4", "-NoLiveCoding")
$p = Start-Process $editor -ArgumentList $ueArgs -PassThru
"UnrealEditor pid $($p.Id)"
if (-not $NoWait) { $p.WaitForExit(); "exit $($p.ExitCode)" }
