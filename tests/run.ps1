# Builds the app and tests it: names and links, then the real windows with settings of their own. Needs internet.
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot
& "$root\app\build.ps1"
$out = Join-Path $env:TEMP 'ytcount-tests'; Remove-Item $out -Recurse -Force -ErrorAction SilentlyContinue
New-Item -ItemType Directory "$out\data" | Out-Null; Copy-Item "$root\app\YTLiveCount.exe" $out
$fw = "$env:SystemRoot\Microsoft.NET\Framework64\v4.0.30319"
$refs = "/r:$fw\WPF\PresentationFramework.dll", "/r:$fw\WPF\PresentationCore.dll", "/r:$fw\WPF\WindowsBase.dll", '/r:System.Xaml.dll', '/r:System.Core.dll', '/r:System.Net.Http.dll'
& "$fw\csc.exe" /nologo "/out:$out\ParseTest.exe" @refs "$PSScriptRoot\ParseTest.cs" "$root\app\Channel.cs"
& "$fw\csc.exe" /nologo /nowarn:4014 "/out:$out\UiTest.exe" @refs "/r:$out\YTLiveCount.exe" "/win32manifest:$root\app\app.manifest" "$PSScriptRoot\UiTest.cs"
Push-Location $out; $env:YTCOUNT_DATA = "$out\data"
try { & .\ParseTest.exe; $a = $LASTEXITCODE; & .\UiTest.exe; $b = $LASTEXITCODE } finally { Pop-Location; Remove-Item Env:\YTCOUNT_DATA }
"pictures of the windows: $out"
exit $a + $b
