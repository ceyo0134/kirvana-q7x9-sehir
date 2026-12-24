# Gercek Windows makinesinde uctan uca deneme: yerel sunucudan launcher ile indir + dogrula + kur, eski surum/kayit ayrimi, oyunu ac, kisa tur.
param([string]$No = "1")
$ErrorActionPreference = "Continue"
New-Item -ItemType Directory -Force shots | Out-Null
$S = "$PWD\shots"
Expand-Archive g\CeyoLauncher.zip launcher
Get-Item launcher\CeyoLauncher.exe | ForEach-Object { $_.VersionInfo | Format-List FileDescription, FileVersion, CompanyName }

# yerel "indirme deposu"
New-Item -ItemType Directory -Force "web\$No" | Out-Null
Copy-Item g\CeyoCity-PC.zip "web\$No\"
$pc = Get-Content g\pc.json -Raw | ConvertFrom-Json
$sahte = [pscustomobject]@{ bilgi = $pc.bilgi; imza = $pc.imza.Substring(0, 20) + "AAAA" + $pc.imza.Substring(24) }   # imzasi bozuk kayit listede gorunmemeli
@{ surumler = @($pc, $sahte) } | ConvertTo-Json -Depth 5 | Set-Content web\surumler.json -Encoding utf8
$w = Start-Process python -PassThru -ArgumentList "-m", "http.server", "8077", "--directory", "web" -WindowStyle Hidden
Start-Sleep 3

function Ekran($ad) {
  Add-Type -AssemblyName System.Windows.Forms, System.Drawing
  $b = [System.Windows.Forms.Screen]::PrimaryScreen.Bounds
  $m = New-Object System.Drawing.Bitmap $b.Width, $b.Height
  $g = [System.Drawing.Graphics]::FromImage($m); $g.CopyFromScreen(0, 0, 0, 0, $m.Size)
  $m.Save("$S\$ad.png"); $g.Dispose(); $m.Dispose()
}

# oyunun eski kaydi varmis gibi (kayit ayrimi denemesi)
New-Item -Force "HKCU:\Software\ceyo0134\Ceyo City" | Out-Null
Set-ItemProperty "HKCU:\Software\ceyo0134\Ceyo City" -Name "deneme_h1" -Value 42 -Type DWord

$L = Start-Process launcher\CeyoLauncher.exe -PassThru -ArgumentList "-ltest", $S, "-kaynak", "http://127.0.0.1:8077", "-oyna", "-screen-width", "1200", "-screen-height", "675", "-force-driver-type-warp", "-logFile", "$S\launcher.log"
for ($i = 0; $i -lt 90; $i++) { Start-Sleep 10; if ($L.HasExited) { break }; if (Get-Process CeyoCity -ErrorAction SilentlyContinue) { break } }
Write-Host "launcher acik: $(-not $L.HasExited)  oyun acik: $([bool](Get-Process CeyoCity -ErrorAction SilentlyContinue))"
Start-Sleep 75; Ekran "m1_oyun_launcherdan"
$o = Get-Process CeyoCity -ErrorAction SilentlyContinue
if ($o) { Write-Host "oyun komut satiri: $((Get-CimInstance Win32_Process -Filter "Name='CeyoCity.exe'").CommandLine)"; $o | Stop-Process -Force; Start-Sleep 8; Ekran "m2_oyun_kapaninca" }
Get-ChildItem "$env:LOCALAPPDATA\Ceyo City" -Recurse -Depth 2 | Select-Object FullName, Length | Format-Table -AutoSize
Copy-Item "$env:USERPROFILE\AppData\LocalLow\ceyo0134\Ceyo City\Player.log" "$S\oyun_ilk.log" -ErrorAction SilentlyContinue
if (-not $L.HasExited) { $L | Stop-Process -Force }
$w | Stop-Process -Force
Get-Content "$S\launcher.log" | Select-String "\[TEST\]|imza|Exception|hata" | Select-Object -First 40

# oyunun kisa turu
$exe = "$env:LOCALAPPDATA\Ceyo City\surumler\3.$No\CeyoCity.exe"
if (-not (Test-Path $exe)) { Expand-Archive g\CeyoCity-PC.zip oyun; $exe = "oyun\CeyoCity.exe" }
$p = Start-Process $exe -PassThru -ArgumentList "-tour", "-pctur", "-shotdir", $S, "-screen-width", "1600", "-screen-height", "900", "-screen-fullscreen", "0", "-force-driver-type-warp", "-logFile", "$S\player.log"
if (-not $p.WaitForExit(1500000)) { Write-Host "SURE DOLDU"; $p.Kill() }
Write-Host "tur cikis kodu: $($p.ExitCode)"
Get-ChildItem shots | Format-Table Name, Length
Get-Content shots\tour.txt -ErrorAction SilentlyContinue
Get-Content "$S\player.log" -ErrorAction SilentlyContinue | Select-String "Exception|NullRef" | Group-Object Line | Select-Object Count, Name -First 15 | Format-Table -Wrap
exit 0
