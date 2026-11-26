# ================================================================================
#  Kurulum dosyasini olusturur (repo kokunden calistirilir):
#    installer\Output\FaceRecognition-Kurulum-<surum>.exe
#  Kullanim:
#    powershell -ExecutionPolicy Bypass -File installer\kurulum-olustur.ps1
#  Modeller (models\) publish ciktisina kopyalanir ve kuruluma gomulur.
# ================================================================================
param(
    [string]$Iscc = ""
)
$ErrorActionPreference = "Stop"

if (-not $Iscc) {
    $aday = @("$env:USERPROFILE\Desktop\Inno Setup 7\ISCC.exe") +
        (Get-ChildItem "C:\Program Files*\Inno Setup*\ISCC.exe" -ErrorAction SilentlyContinue | ForEach-Object FullName)
    $Iscc = $aday | Where-Object { $_ -and (Test-Path $_) } | Select-Object -First 1
    if (-not $Iscc) { throw "ISCC.exe bulunamadi. -Iscc ile yolunu verin." }
}

Write-Host "== FaceRecognition yayinlaniyor" -ForegroundColor Cyan
if (Test-Path publish\FaceRecognition) { Remove-Item publish\FaceRecognition -Recurse -Force }
dotnet publish src/FaceRecognition.WinForms -c Release -r win-x64 --self-contained false -o publish/FaceRecognition
if ($LASTEXITCODE -ne 0) { throw "dotnet publish basarisiz" }
foreach ($model in "face_detection_yunet_2023mar.onnx", "face_recognition_sface_2021dec.onnx") {
    if (-not (Test-Path "publish\FaceRecognition\models\$model")) { throw "Model publish ciktisinda yok: $model" }
}

Write-Host "== Kurulum derleniyor" -ForegroundColor Cyan
& $Iscc "installer\FaceRecognition.iss"
if ($LASTEXITCODE -ne 0) { throw "Inno Setup derlemesi basarisiz" }

Get-ChildItem installer\Output\*.exe | ForEach-Object { "{0}  {1:N1} MB" -f $_.Name, ($_.Length / 1MB) }
