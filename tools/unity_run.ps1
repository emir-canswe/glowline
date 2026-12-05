# AKIM - Unity'yi batch modda calistirir ve surec GERCEKTEN cikana kadar bekler.
#
# Unity'yi dogrudan cagirmak surec tam kapanmadan donuyor; arkasindan ikinci bir
# komut calistirinca proje kilidi yuzunden "return code 1" ile dusuyor.
# Start-Process -Wait bunu cozuyor.
#
# Kullanim:
#   powershell -File tools\unity_run.ps1 -Method Akim.EditorTools.AkimBootstrapper.SetupEverything -Log kurulum.log
#   powershell -File tools\unity_run.ps1 -Log derleme.log          (sadece derle)

param(
    [string]$Method = "",
    [string]$Log = "unity.log",
    # UNITY_EDITOR ortam degiskeni verilmezse Unity Hub'in varsayilan yeri
    [string]$Editor = $(if ($env:UNITY_EDITOR) { $env:UNITY_EDITOR } else { Join-Path $env:USERPROFILE "Unity\Hub\Editor\6000.3.25f1\Editor\Unity.exe" }),
    [string]$Project = (Split-Path -Parent $PSScriptRoot)
)

if (-not (Test-Path $Editor)) {
    Write-Output "HATA: Unity bulunamadi -> $Editor"
    exit 2
}

# onceki ornegin cikmasini bekle
$running = Get-Process -Name "Unity" -ErrorAction SilentlyContinue | Where-Object { $_.Path -like "*Hub\Editor*" }
if ($running) {
    Write-Output ("Onceki Unity ornegi calisiyor (PID " + ($running.Id -join ", ") + "), cikmasi bekleniyor...")
    $running | Wait-Process -Timeout 900 -ErrorAction SilentlyContinue
}

if (Test-Path $Log) { Remove-Item $Log -Force }

$args = @("-batchmode", "-quit", "-nographics", "-projectPath", $Project, "-logFile", $Log)
if ($Method -ne "") { $args += @("-executeMethod", $Method) }

# DIKKAT: "Start-Process -Wait" butun surec agacini bekler. Unity kapanirken
# arkada bir dotnet derleme sunucusu acik kalabiliyor ve betik sonsuza kadar
# takiliyordu. Yalnizca Unity'nin kendisini bekle.
$proc = Start-Process -FilePath $Editor -ArgumentList $args -PassThru -NoNewWindow
# PowerShell 5.1: Handle'a erken dokunulmazsa surec bitince ExitCode BOS gelir
# ve betik hatayi "basarili" sanar.
$null = $proc.Handle
$proc.WaitForExit()
Write-Output ("Unity cikis kodu: " + $proc.ExitCode)

if (Test-Path $Log) {
    $errs = Select-String -Path $Log -Pattern "error CS" -ErrorAction SilentlyContinue
    if ($errs) {
        Write-Output "=== DERLEME HATALARI ==="
        $errs | Select-Object -First 40 | ForEach-Object { $_.Line.Trim() }
    } else {
        Write-Output "Derleme hatasi yok."
    }
}

exit $proc.ExitCode
