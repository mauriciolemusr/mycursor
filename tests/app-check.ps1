# Opens two real windows, one in the games list and one not, and checks that the cursor follows
# whichever one is in front. Also checks a window that opens later and one that closes.
$ErrorActionPreference = 'Stop'
$env:TEMP = $env:TMP = Join-Path $env:LOCALAPPDATA 'Temp'
$exe = Join-Path $PSScriptRoot '..\dist\MyCursor.exe' | Resolve-Path | Select-Object -ExpandProperty Path
$tmp = Join-Path $env:TEMP ('mycursor-app-' + [guid]::NewGuid().ToString('N')); New-Item -ItemType Directory $tmp | Out-Null
Add-Type -AssemblyName System.Windows.Forms
Add-Type -TypeDefinition @'
using System; using System.Runtime.InteropServices;
public static class A {
  [DllImport("user32.dll", CharSet=CharSet.Unicode)] public static extern IntPtr FindWindow(string c, string t);
  [DllImport("user32.dll")] public static extern bool IsWindowVisible(IntPtr h);
  [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr h);
  [DllImport("user32.dll")] public static extern void keybd_event(byte vk, byte scan, uint flags, UIntPtr extra);
}
'@
$fail = 0
function Check($name, $ok, $detail) { if ($ok) { "PASS  $name" } else { "FAIL  $name  $detail"; $script:fail++ } }
function Overlay-Visible { $h = [A]::FindWindow([NullString]::Value, 'MyCursor.exe overlay'); return (($h -ne [IntPtr]::Zero) -and [A]::IsWindowVisible($h)) }
function Show-Front($title) {
  $h = [A]::FindWindow([NullString]::Value, $title)
  [A]::keybd_event(0x12, 0, 0, [UIntPtr]::Zero); [void][A]::SetForegroundWindow($h); [A]::keybd_event(0x12, 0, 2, [UIntPtr]::Zero)  # Alt unlocks SetForegroundWindow
  Start-Sleep -Milliseconds 700
}
function Start-TestWindow($title) {
  $code = "Add-Type -AssemblyName System.Windows.Forms; `$f = New-Object System.Windows.Forms.Form; `$f.Text='$title'; `$f.Width=300; `$f.Height=200; `$f.StartPosition='Manual'; `$f.Location='40,40'; [System.Windows.Forms.Application]::Run(`$f)"
  $p = Start-Process powershell.exe -ArgumentList @('-NoProfile','-WindowStyle','Hidden','-Command',$code) -PassThru -WindowStyle Hidden
  for ($i = 0; $i -lt 40; $i++) { Start-Sleep -Milliseconds 250; if ([A]::FindWindow([NullString]::Value, $title) -ne [IntPtr]::Zero) { return $p } }
  throw "test window '$title' did not open"
}
function Rule($title, $on) { "game=$title|||$on".Replace('|||', "||$title|") }

$tagA = 'MyCursorTestGameAAA'; $tagB = 'MyCursorTestAppBBB'
# Only A is in the list. B is not.
$ini = Join-Path $tmp 's.ini'
Set-Content $ini "games_configured=true`ngame=Test game A||$tagA|1`n" -Encoding UTF8
$app = Start-Process $exe -ArgumentList @('--settings', $ini, '--seconds', '60') -PassThru
Start-Sleep -Seconds 2
$a = $null; $b = $null
try {
  Check 'hidden before any listed app opens' (-not (Overlay-Visible)) ''
  $a = Start-TestWindow $tagA
  Show-Front $tagA; Start-Sleep -Milliseconds 500
  Check 'shows when the listed app opens and is in front' (Overlay-Visible) ''
  $b = Start-TestWindow $tagB
  Show-Front $tagB; Start-Sleep -Milliseconds 500
  Check 'hides when an app that is not listed is in front' (-not (Overlay-Visible)) ''
  Show-Front $tagA; Start-Sleep -Milliseconds 500
  Check 'shows again when the listed app comes back to the front' (Overlay-Visible) ''
  Stop-Process -Id $a.Id -Force; $a = $null; Start-Sleep -Milliseconds 1200
  Check 'hides after the listed app closes' (-not (Overlay-Visible)) ''
  $a = Start-TestWindow $tagA; Show-Front $tagA; Start-Sleep -Milliseconds 500
  Check 'shows when the listed app is opened a second time' (Overlay-Visible) ''
} finally {
  foreach ($p in @($a, $b, $app)) { if ($p -and -not $p.HasExited) { Stop-Process -Id $p.Id -Force } }
  Remove-Item $tmp -Recurse -Force -ErrorAction SilentlyContinue
}
if ($fail -eq 0) { 'ALL PASS' } else { "FAILED: $fail"; exit 1 }
