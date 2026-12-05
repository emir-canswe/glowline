# AKIM - tam tur: kurulum -> dogrulama -> PlayMode testleri
#
# Uc adim tek komutta, her biri bir oncekinin basarisina bagli. Araya baska
# Unity ornegi girmesin diye adimlar SIRAYLA calisir (unity_run.ps1 zaten
# onceki ornegin cikmasini bekliyor).
#
# Kullanim:  powershell -File tools\full_check.ps1

$ErrorActionPreference = "Continue"
$root = Split-Path -Parent $PSScriptRoot

Write-Output "=== 1/3  KURULUM ==="
& powershell -ExecutionPolicy Bypass -File "$root\tools\unity_run.ps1" `
    -Method Akim.EditorTools.AkimBootstrapper.SetupEverything -Log kurulum.log
if ($LASTEXITCODE -ne 0) {
    Write-Output "KURULUM BASARISIZ (cikis $LASTEXITCODE) - durduruldu."
    exit 1
}

Write-Output "=== 2/3  DOGRULAMA ==="
& powershell -ExecutionPolicy Bypass -File "$root\tools\unity_run.ps1" `
    -Method Akim.EditorTools.AkimVerify.Verify -Log dogrulama.log
if ($LASTEXITCODE -ne 0) {
    Write-Output "DOGRULAMA BASARISIZ (cikis $LASTEXITCODE) - durduruldu."
    exit 2
}

$summary = Select-String -Path "$root\dogrulama.log" -Pattern "DOGRULAMA:" |
    Select-Object -Last 1
if ($summary) { Write-Output $summary.Line.Trim() }

Write-Output "=== 3/3  TESTLER ==="
& powershell -ExecutionPolicy Bypass -File "$root\tools\unity_test.ps1"
$testCode = $LASTEXITCODE

Write-Output "=== TUR BITTI (test cikis kodu $testCode) ==="
exit $testCode
