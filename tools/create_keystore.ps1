# GLOWLINE - Play Store YUKLEME ANAHTARI olusturur (bir kez).
#
# Bu anahtar oyunun magazadaki kimligidir. KAYBEDERSEN guncelleme yukleyemezsin
# (Play App Signing acikken Google'a basvurup sifirlatabilirsin ama zahmetlidir).
#   - Dosyayi ve sifreyi GUVENLI bir yere yedekle (sifre yoneticisi, harici disk).
#   - Dosya proje klasorunun DISINDA tutulur; git'e asla girmez.
#
# Kullanim:  powershell -ExecutionPolicy Bypass -File tools\create_keystore.ps1
# keytool sifreyi ve kimlik bilgilerini (ad, ulke...) kendisi soracak.

$editorDir = if ($env:UNITY_EDITOR) { Split-Path -Parent $env:UNITY_EDITOR } else { Join-Path $env:USERPROFILE "Unity\Hub\Editor\6000.3.25f1\Editor" }
$keytool = Join-Path $editorDir "Data\PlaybackEngines\AndroidPlayer\OpenJDK\bin\keytool.exe"
$dir = Join-Path $env:USERPROFILE ".glowline"
$keystore = Join-Path $dir "glowline-upload.keystore"

if (-not (Test-Path $keytool)) { Write-Output "HATA: keytool bulunamadi -> $keytool"; exit 2 }
if (Test-Path $keystore) {
    Write-Output "Anahtar zaten var: $keystore"
    Write-Output "Uzerine YAZILMADI (eskisini kaybetmek magaza kimligini kaybetmek demek)."
    exit 1
}

New-Item -ItemType Directory -Force $dir | Out-Null
Write-Output "Anahtar olusturuluyor: $keystore"
Write-Output "Sifre en az 6 karakter olmali. Unutma ve yedekle!"
& $keytool -genkeypair -v -keystore $keystore -alias glowline -keyalg RSA -keysize 2048 -validity 10000
if ($LASTEXITCODE -eq 0) {
    Write-Output ""
    Write-Output "TAMAM. Simdi bu dosyayi yedekle: $keystore"
    Write-Output "Paket icin: powershell -ExecutionPolicy Bypass -File tools\build_release.ps1"
}
exit $LASTEXITCODE
