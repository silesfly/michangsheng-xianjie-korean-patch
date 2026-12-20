# Run inside the interactive Windows session before launching a test. Keep titles local.
[CmdletBinding()]
param([switch]$IncludeTitle)
$ErrorActionPreference = 'Stop'
if (![Environment]::UserInteractive -or (Get-Process -Id $PID).SessionId -eq 0) {
    throw 'Run in the target interactive session, not SSH session 0.'
}
if (-not ('XJInput' -as [type])) {
Add-Type -TypeDefinition @"
using System;
using System.Runtime.InteropServices;
using System.Text;
public static class XJInput {
 [DllImport("kernel32.dll")] public static extern uint GetTickCount();
 [StructLayout(LayoutKind.Sequential)] public struct Input {public uint size, tick;}
 [DllImport("user32.dll")] public static extern bool GetLastInputInfo(ref Input data);
 [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
 [DllImport("user32.dll")] public static extern uint GetWindowThreadProcessId(IntPtr h,out uint id);
 [DllImport("user32.dll",CharSet=CharSet.Unicode)] public static extern int GetWindowText(IntPtr h,StringBuilder s,int n);
 [DllImport("user32.dll",CharSet=CharSet.Unicode)] public static extern int GetClassName(IntPtr h,StringBuilder s,int n);
}
"@
}
$li=[XJInput+Input]::new()
$li.size=8
if(![XJInput]::GetLastInputInfo([ref]$li)){throw "Input time unavailable"}
# LASTINPUTINFO.dwTime uses the Win32 tick clock, not .NET's sleep-adjusted clock.
$now = [long][XJInput]::GetTickCount()
$ms = ($now - [long]$li.tick) -band 4294967295L
if ($ms -gt 2147483647) { throw 'Ambiguous or out-of-order input clock' }
$hw=[XJInput]::GetForegroundWindow()
[uint32]$fg=0
$null=[XJInput]::GetWindowThreadProcessId($hw,[ref]$fg)
$title=[Text.StringBuilder]::new(256)
$class=[Text.StringBuilder]::new(256)
if ($IncludeTitle) { $null=[XJInput]::GetWindowText($hw,$title,256) }
$null=[XJInput]::GetClassName($hw,$class,256)
[pscustomobject]@{
    Session = (Get-Process -Id $PID).SessionId
    Process = if ($fg) { (Get-Process -Id $fg -ErrorAction SilentlyContinue).ProcessName }
    Title = "$title"
    Class = "$class"
    IdleMs = $ms
    LastInputTick = $li.tick
    Ready = ($ms -ge 300000)
    Time = (Get-Date -Format o)
}
