# GLOWLINE - Play Store'a yuklenecek imzali paketi (.aab) uretir.
#
# Sifreyi senden ister; yalnizca bu islemin bellegine konur, hicbir dosyaya
# yazilmaz, is bitince silinir. Cikti: Build\Glowline-<surum>-<kod>.aab
#
# Kullanim:
#   powershell -ExecutionPolicy Bypass -File tools\build_release.ps1
#   powershell -ExecutionPolicy Bypass -File tools\build_release.ps1 -VersionCode 2
#
# Her yeni yuklemede VersionCode bir oncekinden BUYUK olmali (1, 2, 3 ...).
# Gorunen surumu (1.0.0) degistirmek icin: Assets\_Project\Editor\AkimAndroidBuild.cs -> VersionName

param([int]$VersionCode = 0)

$root = Split-Path -Parent $PSScriptRoot
Set-Location $root
$keystore = Join-Path $env:USERPROFILE ".glowline\glowline-upload.keystore"
if (-not (Test-Path $keystore)) {
    Write-Output "Yukleme anahtari yok. Once: powershell -ExecutionPolicy Bypass -File tools\create_keystore.ps1"
    exit 1
}

$secure = Read-Host "Anahtar sifresi" -AsSecureString
$bstr = [Runtime.InteropServices.Marshal]::SecureStringToBSTR($secure)
try {
    $env:GLOWLINE_KEYSTORE_PASS = [Runtime.InteropServices.Marshal]::PtrToStringBSTR($bstr)
    if ($VersionCode -gt 0) { $env:GLOWLINE_VERSION_CODE = "$VersionCode" }

    & powershell -ExecutionPolicy Bypass -File "$root\tools\unity_run.ps1" `
        -Method Akim.EditorTools.AkimAndroidBuild.BuildAab -Log release.log
    $code = $LASTEXITCODE

    $line = Select-String -Path "$root\release.log" -Pattern "AAB HAZIR|AAB uretilemedi|Yukleme anahtari|KEYSTORE_PASS" |
        Select-Object -Last 1
    if ($line) { Write-Output $line.Line.Trim() }
    if ($code -ne 0) { Write-Output "BASARISIZ (cikis $code) - ayrinti: release.log" }
}
finally {
    [Runtime.InteropServices.Marshal]::ZeroFreeBSTR($bstr)
    Remove-Item Env:GLOWLINE_KEYSTORE_PASS -ErrorAction SilentlyContinue
    Remove-Item Env:GLOWLINE_VERSION_CODE -ErrorAction SilentlyContinue
}
exit $code
