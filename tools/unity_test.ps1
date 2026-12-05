# AKIM - PlayMode duman testlerini calistirir ve sonucu ozetler.
#
# Testler oyunu gercekten oynatir:
#   - 10 saniye boyunca hic error/exception olmamali
#   - oyuncu araci ve sistemler olusmali
#   - dusmanlar dogmali
#   - otomatik ates mermi uretmeli
#
# Kullanim:  powershell -File tools\unity_test.ps1

param(
    [string]$Editor = $(if ($env:UNITY_EDITOR) { $env:UNITY_EDITOR } else { Join-Path $env:USERPROFILE "Unity\Hub\Editor\6000.3.25f1\Editor\Unity.exe" }),
    [string]$Project = (Split-Path -Parent $PSScriptRoot),
    [string]$Results = "test-sonuc.xml",
    [string]$Log = "test.log",
    [string]$Filter = ""
)

if (-not (Test-Path $Editor)) { Write-Output "HATA: Unity bulunamadi -> $Editor"; exit 2 }

$running = Get-Process -Name "Unity" -ErrorAction SilentlyContinue | Where-Object { $_.Path -like "*Hub\Editor*" }
if ($running) {
    Write-Output "Onceki Unity ornegi calisiyor, cikmasi bekleniyor..."
    $running | Wait-Process -Timeout 900 -ErrorAction SilentlyContinue
}

foreach ($f in @($Results, $Log)) { if (Test-Path $f) { Remove-Item $f -Force } }

$args = @(
    "-batchmode",
    "-projectPath", $Project,
    "-runTests",
    "-testPlatform", "PlayMode",
    "-testResults", $Results,
    "-logFile", $Log
)
if ($Filter -ne "") { $args += @("-testFilter", $Filter) }

$proc = Start-Process -FilePath $Editor -ArgumentList $args -Wait -PassThru -NoNewWindow

if (-not (Test-Path $Results)) {
    Write-Output "Sonuc dosyasi uretilmedi. Log sonu:"
    if (Test-Path $Log) { Get-Content $Log -Tail 25 }
    exit 1
}

[xml]$xml = Get-Content $Results
$run = $xml.'test-run'
Write-Output ("TESTLER: toplam {0} | gecti {1} | kaldi {2} | atlandi {3}" -f $run.total, $run.passed, $run.failed, $run.skipped)
Write-Output ""

foreach ($case in $xml.SelectNodes("//test-case")) {
    $mark = if ($case.result -eq "Passed") { "  OK  " } else { " KALDI" }
    Write-Output ("{0}  {1}" -f $mark, $case.name)
    if ($case.result -ne "Passed" -and $case.failure) {
        Write-Output ("        -> " + ($case.failure.message.'#cdata-section' -replace "`r?`n", " "))
    }
}

exit ([int]$run.failed)
