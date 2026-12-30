# Install -> first start -> update -> uninstall, on the real PC. Keeps an existing log and settings.
$setup = Join-Path (Split-Path $PSScriptRoot) 'dist\YTLiveCountSetup.exe'
$folder = Join-Path $env:LOCALAPPDATA 'Programs\YT Live Count'; $data = Join-Path $env:LOCALAPPDATA 'YT Live Count'
$key = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Uninstall\YTLiveCount'
$out = Join-Path $PSScriptRoot 'test-install.log'
if (Test-Path $key) { 'already installed: not testing over it' | Out-File $out; return }
$keep = Join-Path $env:TEMP 'ytcount-keep'; Remove-Item $keep -Recurse -Force -ea 0
if (Test-Path $data) { Copy-Item $data $keep -Recurse }
Remove-Item "$data\settings.txt","$data\position.txt" -ea 0
Add-Type 'using System;using System.Text;using System.Collections.Generic;using System.Runtime.InteropServices;public static class W{delegate bool E(IntPtr h,IntPtr l);[DllImport("user32")]static extern bool EnumWindows(E e,IntPtr l);[DllImport("user32")]static extern bool IsWindowVisible(IntPtr h);[DllImport("user32",CharSet=CharSet.Unicode)]static extern int GetWindowText(IntPtr h,StringBuilder s,int n);[DllImport("user32")]static extern int GetWindowThreadProcessId(IntPtr h,out int p);public static string Titles(int pid){var r=new List<string>();EnumWindows((h,l)=>{int p;GetWindowThreadProcessId(h,out p);if(p==pid&&IsWindowVisible(h)){var s=new StringBuilder(200);GetWindowText(h,s,200);if(s.Length>0)r.Add(s.ToString());}return true;},IntPtr.Zero);return string.Join(", ",r);}}'
function Report($label) {
    $p = Get-Process 'YT Live Count' -ea 0
    "--- $label"; "  files: " + ((Get-ChildItem $folder -ea 0).Name -join ', '); "  version: " + (Get-ItemProperty $key -ea 0).DisplayVersion + "  publisher: " + (Get-ItemProperty $key -ea 0).Publisher
    "  starts with Windows: " + (Get-ItemProperty 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Run' -ea 0).'YT Live Count'
    "  start menu: " + (Test-Path (Join-Path ([Environment]::GetFolderPath('Programs')) 'YT Live Count.lnk')) + "  desktop: " + (Test-Path (Join-Path ([Environment]::GetFolderPath('DesktopDirectory')) 'YT Live Count.lnk'))
    "  window: " + $(if ($p) { [W]::Titles($p.Id) }); "  settings: " + ((Get-Content "$data\settings.txt" -ea 0) -join ' ')
}
function Setup($exe, $a) { $q = Start-Process $exe -ArgumentList $a -PassThru; if (-not $q.WaitForExit(20000)) { '  setup did not end' } }
& {
    Setup $setup '/silent'; Start-Sleep 3; Report 'installed, first start'
    Get-Process 'YT Live Count' -ea 0 | Stop-Process; New-Item -ItemType Directory -Force $data | Out-Null; 'channel=@xCinzel' | Set-Content "$data\settings.txt" -Encoding ascii
    Setup $setup '/silent'; Start-Sleep 7; Report 'updated over it, channel chosen'; "  log: " + ((Get-Content "$data\log.txt" -Tail 3) -join ' | ')
    Setup (Join-Path $folder 'Uninstall.exe') '/uninstall /silent'; Start-Sleep 5; Report 'uninstalled'; "  left behind: folder $(Test-Path $folder), data $(Test-Path $data)"
    if (Test-Path $keep) { Remove-Item $data -Recurse -Force -ea 0; Copy-Item $keep $data -Recurse; "  old log put back: " + (Test-Path "$data\log.txt") }
    'finished'
} *>&1 | Out-File $out -Encoding utf8
