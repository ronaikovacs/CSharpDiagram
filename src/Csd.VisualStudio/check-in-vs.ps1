# Scripted check of the diagram editor in Visual Studio's experimental instance (T-0134; how to run: README.md).
# Installs the built VSIX there, opens a copy of the AbstractFactory example, waits until the canvas has its first
# model, saves a screenshot, closes only the Visual Studio it started and checks that the engine ended.
param(
  [string]$Configuration = 'Release',
  [string]$Out = (Join-Path $env:TEMP 'csd-vs-check'),
  [int]$Seconds = 120
)
$ErrorActionPreference = 'Stop'
$vs = & "${env:ProgramFiles(x86)}\Microsoft Visual Studio\Installer\vswhere.exe" -version '[18.0,19.0)' -latest -property installationPath
$id = & "${env:ProgramFiles(x86)}\Microsoft Visual Studio\Installer\vswhere.exe" -path $vs -property instanceId
$vsix = Join-Path $PSScriptRoot "bin\$Configuration\net48\Csd.VisualStudio.vsix"
New-Item -ItemType Directory -Force $Out | Out-Null
$file = Join-Path $Out 'AbstractFactory.csd'
Copy-Item (Join-Path $PSScriptRoot '..\..\examples\AbstractFactory\AbstractFactory.csd') $file -Force
$log = Join-Path $Out 'csd.log'
Remove-Item $log, (Join-Path $Out 'screenshot.png') -ErrorAction SilentlyContinue

foreach ($a in @('/quiet', '/rootSuffix:Exp', "/instanceIds:$id", '/uninstall:ronaikovacs.csd-visualstudio'), @('/quiet', '/rootSuffix:Exp', "/instanceIds:$id", "`"$vsix`"")) {
  $p = Start-Process "$vs\Common7\IDE\VSIXInstaller.exe" -ArgumentList $a -PassThru -Wait
}
if ($p.ExitCode -ne 0) { throw "VSIXInstaller failed ($($p.ExitCode))" }
# A reinstall goes to a new folder; without this Visual Studio keeps the old one in its registration cache.
Start-Process "$vs\Common7\IDE\devenv.exe" -ArgumentList '/rootSuffix', 'Exp', '/updateconfiguration' -Wait

$env:CSD_LOG_FILE = $log
$sw = [Diagnostics.Stopwatch]::StartNew()
$devenv = Start-Process "$vs\Common7\IDE\devenv.exe" -ArgumentList "`"$file`"", '/rootSuffix', 'Exp' -PassThru
while (-not ((Test-Path $log) -and (Select-String -Path $log -Pattern 'first model shown' -Quiet)) -and -not $devenv.HasExited -and $sw.Elapsed.TotalSeconds -lt $Seconds) {
  Start-Sleep -Milliseconds 250
}
$started = (Test-Path $log) -and (Select-String -Path $log -Pattern 'first model shown' -Quiet)
"first model shown: $started after $([int]$sw.Elapsed.TotalSeconds) s"
$devenv.Refresh()
if ($started -and $devenv.MainWindowHandle -ne [IntPtr]::Zero) {
  # Give the canvas a moment to draw, then capture the window (a locked screen captures the lock screen).
  Start-Sleep -Seconds 2
  Add-Type -AssemblyName System.Drawing
  Add-Type -Namespace Native -Name Win -MemberDefinition '[DllImport("user32.dll")] public static extern bool GetWindowRect(System.IntPtr h, out RECT r); [DllImport("user32.dll")] public static extern bool SetForegroundWindow(System.IntPtr h); public struct RECT { public int Left, Top, Right, Bottom; }'
  $devenv.Refresh()
  $r = New-Object Native.Win+RECT
  [void][Native.Win]::SetForegroundWindow($devenv.MainWindowHandle)
  Start-Sleep -Milliseconds 500
  [void][Native.Win]::GetWindowRect($devenv.MainWindowHandle, [ref]$r)
  $bmp = New-Object System.Drawing.Bitmap ($r.Right - $r.Left), ($r.Bottom - $r.Top)
  [System.Drawing.Graphics]::FromImage($bmp).CopyFromScreen($r.Left, $r.Top, 0, 0, $bmp.Size)
  if ($r.Right -gt $r.Left -and $r.Bottom -gt $r.Top) { $bmp.Save((Join-Path $Out 'screenshot.png')) }
}
$engine = Select-String -Path $log -Pattern 'pid (\d+)' -ErrorAction SilentlyContinue | Select-Object -First 1 | ForEach-Object { [int]$_.Matches[0].Groups[1].Value }
if (-not $devenv.HasExited) { [void]$devenv.CloseMainWindow(); if (-not $devenv.WaitForExit(20000)) { Stop-Process -Id $devenv.Id -Force; 'Visual Studio had to be closed by force' } }
if ($engine) { Start-Sleep -Seconds 1; "engine $engine ended with Visual Studio: $(-not (Get-Process -Id $engine -ErrorAction SilentlyContinue))" }
'--- log'
if (Test-Path $log) { Get-Content $log } else { 'no log' }
"screenshot: $(Join-Path $Out 'screenshot.png')"
