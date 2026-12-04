# server-smoke.ps1 [seconds] : headless dedicated-server smoke test for BlightedHeart on WINDOWS (1.2.3; server-smoke.sh is the
# Linux original). Ported from Let It Grow's autotest-letitgrow\run.ps1 (isolated server copy, winhttp doorstop pointed at a
# throwaway profile, never the Steam install).
#
# ALWAYS through the machine's gate, from the mod folder:
#   powershell -NoProfile -ExecutionPolicy Bypass -File $env:USERPROFILE\valheim-testbed\heavy.ps1 6G bh-server powershell.exe -NoProfile -ExecutionPolicy Bypass -File tools\server-smoke.ps1
#
# Boots the server with BepInEx 5.4.2360 + Jotunn + the built DLL in a fresh profile, waits for the world, lets zones settle
# 30 s and stops it (a hidden Windows server cannot be sent Ctrl+C, so it is killed: the shutdown save is not checked).
# 9L: the profile also carries a Swedish translation override and a broken French file: the log must show the override
# loaded and the broken file skipped with a warning, never an error.
# The registry (HKCU\Software\IronGate) is exported before and compared after; a change is put back and FAILS the run.
# Exit 0 PASS, 1 FAIL, 4 NOT ASSESSED, 2/3 could not run.
#
# -Baseline: the same server and profile WITHOUT BlightedHeart (Jotunn only), to show which error lines are the game's own.
# Error lines that name BlightedHeart fail the run; any other error line is listed (compare with a -Baseline run).
param([int]$Wait = 300, [switch]$Baseline)
$ErrorActionPreference = 'Stop'
$Mod = (Resolve-Path "$PSScriptRoot\..").Path
$LT = (Resolve-Path "$Mod\..\libs-Tools").Path
$Steam = 'C:\Program Files (x86)\Steam\steamapps\common\Valheim dedicated server'
$Base = "$env:USERPROFILE\valheim-testbed\autotest-blightedheart"
$Game = "$Base\server-game"
$Pack = "$Base\pack\BepInExPack_Valheim"
$Dll = "$Mod\bin\Release\net48\BlightedHeart.dll"
$Out = "$Base\server-" + (Get-Date -Format 'yyyyMMdd-HHmmss') + $(if ($Baseline) { '-baseline' } else { '' })

foreach ($f in @($Dll, "$LT\Jotunn.dll", "$LT\denikson-BepInExPack_Valheim-5.4.2360.zip", "$Steam\valheim_server.exe")) { if (-not (Test-Path $f)) { Write-Output "smoke: missing $f"; exit 2 } }
if (@(Get-Process valheim_server -ErrorAction SilentlyContinue).Count -gt 0) { Write-Output 'smoke: a valheim_server is already running: not starting'; exit 3 }
$newer = @(Get-ChildItem $Mod -Filter *.cs -File) + @(Get-ChildItem "$Mod\Translations" -Recurse -Filter *.json -File) | Where-Object { $_.LastWriteTime -gt (Get-Item $Dll).LastWriteTime }

New-Item -ItemType Directory -Force $Out, "$Out\saves" | Out-Null
robocopy $Steam $Game /MIR /XD BepInEx /XF winhttp.dll doorstop_config.ini /R:2 /W:5 /NFL /NDL /NJH /NJS /NP | Out-Null
if ($LASTEXITCODE -ge 8) { Write-Output "smoke: copying the server failed (robocopy $LASTEXITCODE)"; exit 2 }
if (-not (Test-Path $Pack)) { Expand-Archive "$LT\denikson-BepInExPack_Valheim-5.4.2360.zip" (Split-Path $Pack) -Force }
Copy-Item "$Pack\winhttp.dll", "$Pack\doorstop_config.ini" $Game -Force

$Prof = "$Out\profile"
$tr = "$Prof\BepInEx\config\BlightedHeart\Translations"
foreach ($d in 'BepInEx\plugins\Wubarrk-BlightedWorldHeart', 'BepInEx\plugins\ValheimModding-Jotunn', 'BepInEx\patchers') { New-Item -ItemType Directory -Force "$Prof\$d" | Out-Null }
New-Item -ItemType Directory -Force "$tr\Swedish", "$tr\French" | Out-Null
Copy-Item "$Pack\BepInEx\core" "$Prof\BepInEx\" -Recurse
Copy-Item "$Pack\BepInEx\config\BepInEx.cfg" "$Prof\BepInEx\config\"
if (-not $Baseline) { Copy-Item $Dll "$Prof\BepInEx\plugins\Wubarrk-BlightedWorldHeart\" }
Copy-Item "$LT\Jotunn.dll" "$Prof\BepInEx\plugins\ValheimModding-Jotunn\"
$utf8 = New-Object System.Text.UTF8Encoding($false)
[IO.File]::WriteAllText("$tr\Swedish\test.json", "{ `"bwh_heart_name`": `"F$([char]0xF6)rd$([char]0xE4)rvat v$([char]0xE4)rldshj$([char]0xE4)rta`" }`n", $utf8)
[IO.File]::WriteAllText("$tr\French\broken.json", "{ `"bwh_heart_name`": `"oops", $utf8)

$RegKey = 'HKCU\Software\IronGate'
cmd /c "reg export `"$RegKey`" `"$Out\registry-before.reg`" /y >nul 2>&1"
$used = @(Get-NetUDPEndpoint -ErrorAction SilentlyContinue | ForEach-Object LocalPort)
$Port = @(2534, 2536, 2538, 2540) | Where-Object { $used -notcontains $_ -and $used -notcontains ($_ + 1) } | Select-Object -First 1
if (-not $Port) { Write-Output 'smoke: ports 2534-2541 are all in use'; exit 3 }
"date $(Get-Date -Format 'yyyy-MM-dd HH:mm:ss'); DLL sha256 $((Get-FileHash $Dll).Hash.ToLower()); server assembly_valheim md5 $((Get-FileHash "$Game\valheim_server_Data\Managed\assembly_valheim.dll" -Algorithm MD5).Hash.ToLower()); port $Port" | Tee-Object "$Out\run-info.txt"

$env:SteamAppId = '892970'
$p = Start-Process -FilePath "$Game\valheim_server.exe" -WorkingDirectory $Game -PassThru -WindowStyle Hidden -ArgumentList @(
  '--doorstop-enabled', 'true', '--doorstop-target-assembly', "`"$Prof\BepInEx\core\BepInEx.Preloader.dll`"",
  '-nographics', '-batchmode', '-name', 'BlightedHeartSmoke', '-port', "$Port", '-world', 'BlightedDedi', '-password', 'blighted123',
  '-public', '0', '-savedir', "`"$Out\saves`"", '-logFile', "`"$Out\console.log`"")
Write-Output "smoke: server pid $($p.Id), port $Port, waiting up to ${Wait}s"
$ready = $false; $t0 = Get-Date
while (-not $p.HasExited -and ((Get-Date) - $t0).TotalSeconds -lt $Wait) {
  Start-Sleep -Seconds 5
  if (Select-String -Path "$Out\console.log" -Pattern 'Game server connected|Done generating locations|Opened Steam server' -Quiet -ErrorAction SilentlyContinue) {
    $ready = $true; Write-Output "smoke: server up after ~$([int]((Get-Date) - $t0).TotalSeconds) s; letting zones settle 30 s"; Start-Sleep -Seconds 30; break
  }
}
$exitedEarly = $p.HasExited
if (-not $p.HasExited) { Stop-Process -Id $p.Id -Force; Start-Sleep -Seconds 3 }
Remove-Item Env:\SteamAppId -ErrorAction SilentlyContinue
cmd /c "reg export `"$RegKey`" `"$Out\registry-after.reg`" /y >nul 2>&1"
$regDiff = @(Compare-Object (Get-Content "$Out\registry-before.reg") (Get-Content "$Out\registry-after.reg") | ForEach-Object { $_.InputObject })
# Unity's own launch bookkeeping (session count and ids) is written by every Unity player, vanilla included: put back, noted.
# Any other value changed is the server writing the player's settings: put back, and the run FAILS.
$regKeys = @($regDiff | Where-Object { $_ -match '^"' } | ForEach-Object { ($_ -split '=')[0].Trim('"') } | Sort-Object -Unique)
$regForeign = @($regKeys | Where-Object { $_ -notmatch '^(unity\.player_session|unity_connect\.)' })
if ($regDiff.Count -gt 0) { cmd /c "reg delete `"$RegKey`" /f >nul 2>&1"; cmd /c "reg import `"$Out\registry-before.reg`" >nul 2>&1" }
cmd /c "reg export `"$RegKey`" `"$Out\registry-restored.reg`" /y >nul 2>&1"
$regRestored = -not (Compare-Object (Get-Content "$Out\registry-before.reg") (Get-Content "$Out\registry-restored.reg"))

$log = "$Prof\BepInEx\LogOutput.log"
$L = if (Test-Path $log) { Get-Content $log -Encoding utf8 } else { @() }
Write-Output '==== BlightedHeart lines (BepInEx log)'
$L | Where-Object { $_ -match 'Blighted' } | Select-Object -First 40
$allErrs = @($L | Where-Object { $_ -match '\[(Error|Fatal)|Exception|NullReference' })
$errs = @($allErrs | Where-Object { $_ -match 'Blighted|BSB_' })
Write-Output "==== $($allErrs.Count) error / exception line(s), $($errs.Count) naming BlightedHeart"
$allErrs | Group-Object | ForEach-Object { "  $($_.Count)x $($_.Name)" } | Select-Object -First 30
if ($Baseline) {
  Write-Output "==== BASELINE (no BlightedHeart): $($allErrs.Count) error line(s) from the game itself; registry values written: $($regKeys -join ', ')"
  exit 0
}
$nMod = @($L | Where-Object { $_ -match 'BlightedWorldHeart v1\.2\.3 loaded' }).Count
$nSb = @($L | Where-Object { $_ -match 'Sub-Boss prefab BlightedSB_.* registered' }).Count
$locLine = @($L | Where-Object { $_ -match '\[BlightedHeart\] Localization: ' }) | Select-Object -First 1
$svOk = @($L | Where-Object { $_ -match 'Translation override loaded: Swedish/test\.json' }).Count -eq 1
$brokenWarn = @($L | Where-Object { $_ -match 'broken\.json skipped' -and $_ -match '\[Warning' }).Count -eq 1
$locOk = $locLine -match 'Localization: 11 languages' -and $locLine -match 'Swedish 1' -and $locLine -match 'of 25 tokens'

$why = ''
if (-not (Test-Path $log)) { $why = 'no BepInEx log: BepInEx never started' }
elseif ($exitedEarly) { $why = 'the server exited by itself before it was stopped' }
elseif (-not $ready) { $why = "the world never came up within ${Wait}s" }
elseif ($nMod -eq 0) { $why = "no 'BlightedWorldHeart v1.2.3 loaded' line" }
$checks = @(
  @('plugin 1.2.3 loaded', ($nMod -eq 1)),
  @("6 of 6 Sub-Boss prefabs registered ($nSb)", ($nSb -eq 6)),
  @("9L: 11 languages (10 built in + the Swedish override) of 25 tokens: $locLine", [bool]$locOk),
  @('9L: Swedish override loaded', $svOk),
  @('9L: broken French file skipped with a warning', $brokenWarn),
  @("0 error / exception lines naming BlightedHeart ($($errs.Count); $($allErrs.Count - $errs.Count) other: compare with -Baseline)", ($errs.Count -eq 0)),
  @("registry $RegKey exactly as before ($(if ($regKeys.Count) { "the run wrote $($regKeys -join ', '); put back" } else { 'untouched' }))", $regRestored),
  @("registry: no player setting written ($(if ($regForeign.Count) { $regForeign -join ', ' } else { 'only Unity session bookkeeping' }))", ($regForeign.Count -eq 0))
)
$nf = 0
foreach ($c in $checks) { if (-not $c[1]) { $nf++ }; Write-Output ("{0}  {1}" -f $(if ($c[1]) { 'PASS' } else { 'FAIL' }), $c[0]) }
$v = if ($nf -gt 0) { 'FAIL' } elseif ($why) { 'NOT ASSESSED' } else { 'PASS' }
Write-Output "==== VERDICT: $v  ($nf failed of $($checks.Count) checks; ready=$ready)"
if ($why) { Write-Output "     not assessed because: $why" }
Write-Output '     note: the shutdown save is not checked on Windows (the hidden server is killed)'
if ($newer) { Write-Output "     WARNING: source is newer than the tested DLL (e.g. $(@($newer)[0].Name))" }
Write-Output "all output: $Out"
exit $(switch ($v) { 'PASS' { 0 } 'FAIL' { 1 } default { 4 } })
