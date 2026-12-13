# Runtime check for MyCursor.exe. Windows PowerShell 5.1 or later. Run: powershell -File tests\runtime-check.ps1
# Starts the exe twice with a temporary settings file and checks the overlay window.
$ErrorActionPreference = 'Stop'
# Add-Type writes a temp source file and the compiler reads it back. Some sessions have TEMP pointing at
# C:\Windows\TEMP, where that read fails. Always use the user's own temp folder.
$userTemp = Join-Path $env:LOCALAPPDATA 'Temp'
New-Item -ItemType Directory -Force -Path $userTemp | Out-Null
$env:TEMP = $userTemp; $env:TMP = $userTemp
$exe = Join-Path $PSScriptRoot '..\dist\MyCursor.exe' | Resolve-Path | Select-Object -ExpandProperty Path
$tmp = Join-Path $env:TEMP ('mycursor-test-' + [guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $tmp | Out-Null

Add-Type -TypeDefinition @'
using System; using System.Runtime.InteropServices; using System.Text;
public static class W {
  [StructLayout(LayoutKind.Sequential)] public struct RECT { public int L, T, R, B; }
  [StructLayout(LayoutKind.Sequential)] public struct PT { public int X, Y; }
  [DllImport("user32.dll", CharSet=CharSet.Unicode)] public static extern IntPtr FindWindow(string c, string t);
  [DllImport("user32.dll")] public static extern bool IsWindowVisible(IntPtr h);
  [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr h, out RECT r);
  [DllImport("user32.dll")] public static extern int GetWindowLong(IntPtr h, int i);
  [DllImport("user32.dll")] public static extern bool GetCursorPos(out PT p);
  [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
  [DllImport("user32.dll", CharSet=CharSet.Unicode)] public static extern int GetWindowText(IntPtr h, StringBuilder s, int n);
}
'@

function Find-Overlay { [W]::FindWindow([NullString]::Value, 'MyCursor.exe overlay') }
$fail = 0
function Check($name, $ok, $detail) {
  if ($ok) { Write-Output ("PASS  " + $name + "  " + $detail) } else { Write-Output ("FAIL  " + $name + "  " + $detail); $script:fail++ }
}

# 1. Gated mode: visible only while the foreground window is the Albion client.
$ini1 = Join-Path $tmp 'a.ini'
$p = Start-Process $exe -ArgumentList @('--settings', $ini1, '--seconds', '7') -PassThru
Start-Sleep -Seconds 3
$h = Find-Overlay
# Sample several times. A person using the PC can switch windows between two reads, so one sample can disagree.
$agree = 0; $total = 6; $last = ''
for ($k = 0; $k -lt $total; $k++) {
  $fg = New-Object System.Text.StringBuilder 256
  [void][W]::GetWindowText([W]::GetForegroundWindow(), $fg, 256)
  $front = $fg.ToString() -match 'Albion Online'
  $h = Find-Overlay
  $v = ($h -ne [IntPtr]::Zero) -and [W]::IsWindowVisible($h)
  if ($v -eq $front) { $agree++ }
  $last = "foreground='" + $fg.ToString() + "' albionFront=$front visible=$v"
  Start-Sleep -Milliseconds 300
}
$albionFront = $front
Check 'overlay window exists' ($h -ne [IntPtr]::Zero) ''
Check 'gated mode follows the foreground window (at least 5 of 6 samples)' ($agree -ge 5) ("agree=$agree/$total, last: $last")
Check 'settings file written on first run' (Test-Path $ini1) ''
$null = $p.WaitForExit(15000)
Check 'exits by itself after --seconds' $p.HasExited ''
Check 'overlay window gone after exit' ((Find-Overlay) -eq [IntPtr]::Zero) ''

# 1b. The on/off switch and the games list decide what shows. These two use a settings file, so they
# work with or without a game in front: with the switch off, or with no matching game, it must stay hidden.
function Run-Case($name, $iniText) {
  $ini = Join-Path $tmp ($name + '.ini'); Set-Content -Path $ini -Value $iniText -Encoding UTF8
  $p = Start-Process $exe -ArgumentList @('--settings', $ini, '--seconds', '5') -PassThru
  Start-Sleep -Seconds 2.5
  $h = Find-Overlay; $v = ($h -ne [IntPtr]::Zero) -and [W]::IsWindowVisible($h)
  $null = $p.WaitForExit(12000)
  return $v
}
$v = Run-Case 'off' "enabled=false`n"
Check 'switch off keeps the cursor hidden' (-not $v) "visible=$v"
$v = Run-Case 'othergame' "games_configured=true`ngame=Some Other Game|NoSuchClass|zzz-not-open`n"
Check 'a game that is not in front keeps it hidden' (-not $v) "visible=$v"
$v = Run-Case 'nogames' "games_configured=true`n"
Check 'an empty games list keeps it hidden' (-not $v) "visible=$v"
if ($albionFront) {
  $v = Run-Case 'albion' "games_configured=true`ngame=Albion Online|UnityWndClass|Albion Online|1`n"
  Check 'a listed game in front shows it' $v "visible=$v"
  $v = Run-Case 'albionoff' "games_configured=true`ngame=Albion Online|UnityWndClass|Albion Online|0`n"
  Check 'a listed game that is unticked stays hidden' (-not $v) "visible=$v"
}

# 2. --everywhere: visible, click-through, never activated, centred on the pointer.
$ini2 = Join-Path $tmp 'b.ini'
$p = Start-Process $exe -ArgumentList @('--settings', $ini2, '--everywhere', '--seconds', '7') -PassThru
Start-Sleep -Seconds 3
$h = Find-Overlay
$vis = ($h -ne [IntPtr]::Zero) -and [W]::IsWindowVisible($h)
Check 'visible with --everywhere' $vis ''
if ($vis) {
  $ex = [W]::GetWindowLong($h, -20)
  Check 'extended styles: layered, transparent, toolwindow, noactivate' (($ex -band 0x08080A20) -eq 0x08080A20 -or ((($ex -band 0x00080000) -ne 0) -and (($ex -band 0x20) -ne 0) -and (($ex -band 0x80) -ne 0) -and (($ex -band 0x08000000) -ne 0))) ('0x{0:X}' -f $ex)
  # The test reads the real pointer, so it cannot control it. A moving pointer is always a few pixels
  # ahead of the overlay (8 ms poll). Try up to 3 rounds of 12 samples. Pass when any sample is within 3 px.
  $best = 9999; $detail = ''
  for ($round = 0; $round -lt 3 -and $best -gt 3; $round++) {
    for ($k = 0; $k -lt 12; $k++) {
      $r = New-Object W+RECT; [void][W]::GetWindowRect($h, [ref]$r)
      $c = New-Object W+PT; [void][W]::GetCursorPos([ref]$c)
      $cx = ($r.L + $r.R) / 2; $cy = ($r.T + $r.B) / 2
      $d = [math]::Max([math]::Abs($cx - $c.X), [math]::Abs($cy - $c.Y))
      if ($d -lt $best) { $best = $d; $detail = "window centre=($cx,$cy) pointer=($($c.X),$($c.Y)) size=$($r.R-$r.L)x$($r.B-$r.T)" }
      Start-Sleep -Milliseconds 100
    }
  }
  Check 'centred on the pointer (best sample within 3 px; keep the mouse still for a moment)' ($best -le 3) ("best=$best px; $detail")
}
$proc = Get-Process -Id $p.Id -ErrorAction SilentlyContinue
if ($proc) { Check 'memory under 120 MB' (($proc.WorkingSet64 / 1MB) -lt 120) ('{0:N0} MB' -f ($proc.WorkingSet64 / 1MB)) }
$null = $p.WaitForExit(15000)
Check 'exits by itself after --seconds' $p.HasExited ''

Remove-Item -Recurse -Force $tmp
if ($fail -eq 0) { Write-Output 'ALL PASS' } else { Write-Output ("FAILED: $fail") }
exit $fail
