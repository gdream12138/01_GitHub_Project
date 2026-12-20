param(
  [string]$Key = 'R',
  [int]$Ctrl = 1,
  [string]$ProcName = 'Unity'
)
$src = @'
using System;
using System.Runtime.InteropServices;
public class WinFocus {
  [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr h);
  [DllImport("user32.dll")] public static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int cx, int cy, uint flags);
  [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
  [DllImport("user32.dll")] public static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
  [DllImport("user32.dll")] public static extern bool AttachThreadInput(uint idAttach, uint idAttachTo, bool fAttach);
  [DllImport("kernel32.dll")] public static extern uint GetCurrentThreadId();
  [DllImport("user32.dll")] public static extern void keybd_event(byte vk, byte scan, uint flags, UIntPtr extra);
  [DllImport("user32.dll")] public static extern bool ShowWindow(IntPtr h, int cmd);
}
'@
Add-Type -TypeDefinition $src

$p = Get-Process $ProcName -ErrorAction SilentlyContinue | Where-Object { $_.MainWindowHandle -ne 0 } | Select-Object -First 1
if (-not $p) { Write-Output 'NO_WINDOW'; exit 1 }
$h = $p.MainWindowHandle
$fg = [WinFocus]::GetForegroundWindow()
$fgPid = 0
$fgThread = [WinFocus]::GetWindowThreadProcessId($fg, [ref]$fgPid)
$tgtPid = 0
$tgtThread = [WinFocus]::GetWindowThreadProcessId($h, [ref]$tgtPid)
$my = [WinFocus]::GetCurrentThreadId()

[void][WinFocus]::AttachThreadInput($my, $fgThread, $true)
[void][WinFocus]::AttachThreadInput($my, $tgtThread, $true)
[void][WinFocus]::ShowWindow($h, 9)
[void][WinFocus]::SetWindowPos($h, [IntPtr](-1), 0, 0, 0, 0, 0x0003)
[void][WinFocus]::SetForegroundWindow($h)
[void][WinFocus]::SetWindowPos($h, [IntPtr](-2), 0, 0, 0, 0, 0x0003)
[void][WinFocus]::AttachThreadInput($my, $fgThread, $false)
[void][WinFocus]::AttachThreadInput($my, $tgtThread, $false)

Start-Sleep -Milliseconds 350
$vkCtrl = 0x11
$vkKey = [int][char]$Key.ToUpper()
if ($Ctrl -eq 1) { [WinFocus]::keybd_event($vkCtrl, 0, 0, [UIntPtr]::Zero); Start-Sleep -Milliseconds 60 }
[WinFocus]::keybd_event($vkKey, 0, 0, [UIntPtr]::Zero)
Start-Sleep -Milliseconds 70
[WinFocus]::keybd_event($vkKey, 0, 2, [UIntPtr]::Zero)
if ($Ctrl -eq 1) { Start-Sleep -Milliseconds 60; [WinFocus]::keybd_event($vkCtrl, 0, 2, [UIntPtr]::Zero) }
Write-Output "SENT pid=$($p.Id) fg=$($p.MainWindowTitle)"
