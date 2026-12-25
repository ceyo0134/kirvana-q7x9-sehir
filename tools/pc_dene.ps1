# Gercek Windows makinesinde uctan uca deneme: yerel sunucudan launcher ile indir + dogrula + kur, eski surum/kayit ayrimi, oyunu ac, kisa tur.
param([string]$No = "1", [switch]$Canli)
$ErrorActionPreference = "Continue"
New-Item -ItemType Directory -Force shots | Out-Null
$S = "$PWD\shots"
try { Set-DisplayResolution -Width 1920 -Height 1080 -Force } catch { Write-Host "cozunurluk: $_" }
Expand-Archive g\CeyoLauncher.zip launcher
Get-Item launcher\CeyoLauncher.exe | ForEach-Object { $_.VersionInfo | Format-List FileDescription, FileVersion, CompanyName }

if ($Canli) {   # yayindaki gercek depodan indir, kur, ac
  $L = Start-Process launcher\CeyoLauncher.exe -PassThru -ArgumentList "-ltest", $S, "-oyna", "-screen-width", "1200", "-screen-height", "675", "-force-driver-type-warp", "-logFile", "$S\launcher_canli.log"
  for ($i = 0; $i -lt 120; $i++) { Start-Sleep 5; if ($L.HasExited) { break }; if (Get-Process CeyoCity -ErrorAction SilentlyContinue) { break } }
  Start-Sleep 40
  Write-Host "== canli : $((Get-CimInstance Win32_Process -Filter "Name='CeyoCity.exe'").CommandLine)"
  Get-Content "$S\launcher_canli.log" | Select-String "\[TEST\]|imza|Exception|liste"
  Get-Process CeyoCity, CeyoLauncher -ErrorAction SilentlyContinue | Stop-Process -Force
  exit 0
}

# yerel "indirme deposu": iki surum (ayni ZIP) + imzasi bozuk bir kayit (listede gorunmemeli)
$N2 = [int]$No + 1
foreach ($n in $No, $N2) { New-Item -ItemType Directory -Force "web\$n" | Out-Null; Copy-Item g\CeyoCity-PC.zip "web\$n\" }
$pc = Get-Content g\pc.json -Raw | ConvertFrom-Json
$pc2 = Get-Content g\pc2.json -Raw | ConvertFrom-Json
$sahte = [pscustomobject]@{ bilgi = $pc.bilgi; imza = $pc.imza.Substring(0, 20) + "AAAA" + $pc.imza.Substring(24) }
@{ surumler = @($pc2, $pc, $sahte) } | ConvertTo-Json -Depth 5 | Set-Content web\surumler.json -Encoding utf8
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

$K = "HKCU:\Software\ceyo0134"
function Deger($k) { (Get-ItemProperty $k -ErrorAction SilentlyContinue).deneme_h1 }
function Baslat($ad, $ek, $bekle) {
  $script:L = Start-Process launcher\CeyoLauncher.exe -PassThru -ArgumentList (@("-ltest", $S, "-kaynak", "http://127.0.0.1:8077", "-oyna", "-screen-width", "1200", "-screen-height", "675", "-force-driver-type-warp", "-logFile", "$S\launcher_$ad.log") + $ek)
  for ($i = 0; $i -lt 90; $i++) { Start-Sleep 5; if ($L.HasExited) { break }; if (Get-Process CeyoCity -ErrorAction SilentlyContinue) { break } }
  Start-Sleep $bekle
  Write-Host "== $ad : $((Get-CimInstance Win32_Process -Filter "Name='CeyoCity.exe'").CommandLine)"
  Write-Host "   acik kayit=$(Deger "$K\Ceyo City")  guncel yedek=$(Deger "$K\Ceyo Launcher Kayitlar\guncel")  eski yedek=$(Deger "$K\Ceyo Launcher Kayitlar\3.$No")"
}
function Kapat($resim) {
  Get-Process CeyoCity -ErrorAction SilentlyContinue | Stop-Process -Force; Start-Sleep 8
  if ($resim) { Ekran $resim }
  if (-not $L.HasExited) { $L | Stop-Process -Force }; Start-Sleep 2
}
Baslat "1_yeni" @() 70; Ekran "m1_oyun_launcherdan"
Copy-Item "$env:USERPROFILE\AppData\LocalLow\ceyo0134\Ceyo City\Player.log" "$S\oyun_ilk.log" -ErrorAction SilentlyContinue
Kapat "m2_oyun_kapaninca"
Baslat "2_eski" @("-eski") 25                       # beklenen: acik=42 (kopya), guncel yedek=42
Get-Process CeyoCity -ErrorAction SilentlyContinue | Stop-Process -Force
Set-ItemProperty "$K\Ceyo City" -Name "deneme_h1" -Value 7 -Type DWord      # eski surumde ilerleme
Kapat $null
Baslat "3_yeni" @() 25                              # beklenen: acik=42, eski yedek=7
Kapat $null
Get-ChildItem "$env:USERPROFILE\AppData\LocalLow\ceyo0134" -Recurse -Depth 1 | Select-Object FullName | Format-Table -AutoSize
Get-ChildItem "$env:LOCALAPPDATA\Ceyo City" -Recurse -Depth 1 | Select-Object FullName | Format-Table -AutoSize
Get-Content "$S\launcher_*.log" | Select-String "\[TEST\]|imzasi|Exception" | Select-Object -First 40
$w | Stop-Process -Force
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
