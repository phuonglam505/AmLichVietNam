<#
.SYNOPSIS
    Đóng gói Âm Lịch Việt Nam thành file .msix chuẩn Microsoft Store (x64).
.EXAMPLE
    # Build bản chuẩn bị nộp lên Microsoft Store (điền đúng thông tin từ Partner Center -> Product Identity):
    .\Store-Windows\build-msix.ps1 `
        -PackageName "HoPhuongLam.AmLichVietNam" `
        -Publisher "CN=XXXXXXXX-XXXX-XXXX-XXXX-XXXXXXXXXXXX" `
        -PublisherDisplayName "Ho Phuong Lam"

    # Hoặc build bản thử nghiệm tự ký để cài test trực tiếp trên máy Windows hiện tại:
    .\Store-Windows\build-msix.ps1 -SelfSign
#>
param(
    [string]$PackageName = "hophuonglam.mlch-VitNam",
    [string]$Publisher = "CN=B8E773C5-32C7-4655-9B42-80922804408B",
    [string]$PublisherDisplayName = "hophuonglam",
    [string]$DisplayName = "Âm lịch - Việt Nam",
    [string]$Version = "2.6.1.0",
    [switch]$SelfSign
)

$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot
$csproj = Join-Path $root "AmLichDesktop\AmLichDesktop.csproj"
$stageDir = Join-Path $root "Store-Windows\bin\msix-stage"
$priConfig = Join-Path $root "Store-Windows\bin\priconfig.xml"
$outDir = Join-Path $root "Publish-Store"
$suffix = if ($SelfSign) { "SignedTest" } else { "StoreUpload" }
$outMsix = Join-Path $outDir "AmLichVietNam-$Version-x64-$suffix.msix"

# 1. Tìm makeappx.exe, makepri.exe & signtool.exe từ Windows SDK
$makeAppx = Get-ChildItem "C:\Program Files (x86)\Windows Kits\10\bin" -Recurse -Filter "makeappx.exe" -ErrorAction SilentlyContinue |
    Where-Object { $_.FullName -match "\\x64\\" } |
    Sort-Object FullName -Descending |
    Select-Object -First 1 -ExpandProperty FullName

$makePri = Get-ChildItem "C:\Program Files (x86)\Windows Kits\10\bin" -Recurse -Filter "makepri.exe" -ErrorAction SilentlyContinue |
    Where-Object { $_.FullName -match "\\x64\\" } |
    Sort-Object FullName -Descending |
    Select-Object -First 1 -ExpandProperty FullName

if (-not $makeAppx) {
    throw "Không tìm thấy makeappx.exe trong Windows 10/11 SDK."
}

Write-Host "[1/4] Dọn thư mục tạm & xuất bản AmLichDesktop (self-contained unpacked chuẩn MSIX)..." -ForegroundColor Cyan
if (Test-Path $stageDir) { Remove-Item -Recurse -Force $stageDir }
New-Item -ItemType Directory -Force -Path $stageDir | Out-Null
New-Item -ItemType Directory -Force -Path $outDir | Out-Null

# Microsoft Store khuyên dùng PublishSingleFile=false trong MSIX (khởi động nhanh & không tốn ổ đĩa giải nén tạm)
dotnet publish $csproj -c Release -r win-x64 --self-contained true `
    -p:PublishSingleFile=false -p:DebugType=None -p:DebugSymbols=false `
    -o $stageDir
if ($LASTEXITCODE -ne 0) { throw "dotnet publish thất bại." }

Write-Host "[2/4] Chép bộ icon/tile chuẩn Store & tạo AppxManifest.xml..." -ForegroundColor Cyan
$assetsDst = Join-Path $stageDir "Assets"
New-Item -ItemType Directory -Force -Path $assetsDst | Out-Null
Copy-Item -Path (Join-Path $PSScriptRoot "Assets\*.png") -Destination $assetsDst -Force

$manifest = Get-Content -Raw -Encoding UTF8 (Join-Path $PSScriptRoot "AppxManifest.template.xml")
$manifest = $manifest.Replace("__PACKAGE_NAME__", $PackageName)
$manifest = $manifest.Replace("__PUBLISHER__", $Publisher)
$manifest = $manifest.Replace("__PUBLISHER_DISPLAY_NAME__", $PublisherDisplayName)
$manifest = $manifest.Replace("__DISPLAY_NAME__", $DisplayName)
$manifest = $manifest.Replace("__VERSION__", $Version)
[System.IO.File]::WriteAllText((Join-Path $stageDir "AppxManifest.xml"), $manifest, (New-Object System.Text.UTF8Encoding($false)))

if ($makePri) {
    Write-Host "[2.5/4] Tạo resources.pri thống nhất bằng MakePri (kích hoạt icon .scale-200/.scale-400 & unplated)..." -ForegroundColor Cyan
    # Đưa riêng thư mục Assets\ vào thư mục nguồn tạm để MakePri chỉ lập chỉ mục Assets\* với đường dẫn chuẩn Files/Assets/*.png (không tách .pri, không dính thư mục ngôn ngữ .NET)
    $priSrcDir = Join-Path $root "Store-Windows\bin\pri-src"
    if (Test-Path $priSrcDir) { Remove-Item -Recurse -Force $priSrcDir }
    $priAssetsDir = Join-Path $priSrcDir "Assets"
    New-Item -ItemType Directory -Force -Path $priAssetsDir | Out-Null
    Copy-Item -Path (Join-Path $assetsDst "*.png") -Destination $priAssetsDir -Force

    $priXml = @"
<?xml version="1.0" encoding="UTF-8" standalone="yes"?>
<resources targetOsVersion="10.0.0" majorVersion="1">
  <index root="\" startIndexAt="\">
    <default>
      <qualifier name="Language" value="vi-VN"/>
      <qualifier name="Contrast" value="standard"/>
      <qualifier name="Scale" value="200"/>
      <qualifier name="HomeRegion" value="001"/>
      <qualifier name="TargetSize" value="256"/>
      <qualifier name="LayoutDirection" value="LTR"/>
      <qualifier name="DXFeatureLevel" value="DX9"/>
      <qualifier name="Configuration" value=""/>
      <qualifier name="AlternateForm" value=""/>
      <qualifier name="Platform" value="UAP"/>
    </default>
    <indexer-config type="folder" foldernameAsQualifier="true" filenameAsQualifier="true" qualifierDelimiter="."/>
  </index>
</resources>
"@
    [System.IO.File]::WriteAllText($priConfig, $priXml, (New-Object System.Text.UTF8Encoding($false)))
    & $makePri new /pr $priSrcDir /cf $priConfig /mn (Join-Path $stageDir "AppxManifest.xml") /of (Join-Path $stageDir "resources.pri") /o
    if ($LASTEXITCODE -ne 0) { throw "makepri new thất bại." }
}

Write-Host "[3/4] Đóng gói MSIX bằng MakeAppx..." -ForegroundColor Cyan
if (Test-Path $outMsix) { Remove-Item -Force $outMsix }
& $makeAppx pack /d $stageDir /p $outMsix /o
if ($LASTEXITCODE -ne 0) { throw "makeappx pack thất bại." }

if ($SelfSign) {
    Write-Host "[4/4] Tạo chứng chỉ tự ký cục bộ & ký gói .msix để cài thử trên máy cá nhân..." -ForegroundColor Cyan
    $signTool = Get-ChildItem "C:\Program Files (x86)\Windows Kits\10\bin" -Recurse -Filter "signtool.exe" -ErrorAction SilentlyContinue |
        Where-Object { $_.FullName -match "\\x64\\" } |
        Sort-Object FullName -Descending |
        Select-Object -First 1 -ExpandProperty FullName
    if (-not $signTool) { throw "Không tìm thấy signtool.exe." }

    $cert = Get-ChildItem Cert:\CurrentUser\My | Where-Object { $_.Subject -eq $Publisher } | Select-Object -First 1
    if (-not $cert) {
        $cert = New-SelfSignedCertificate -Type Custom -Subject $Publisher `
            -KeyUsage DigitalSignature -FriendlyName "AmLichVietNam Local Test Cert" `
            -CertStoreLocation "Cert:\CurrentUser\My" `
            -TextExtension @("2.5.29.37={text}1.3.6.1.5.5.7.3.3", "2.5.29.19={text}")
    }
    $pfxPath = Join-Path $outDir "AmLichVietNam-TestCert.pfx"
    $cerPath = Join-Path $outDir "AmLichVietNam-TestCert.cer"
    $pwd = ConvertTo-SecureString -String "AmLichTest123!" -Force -AsPlainText
    Export-PfxCertificate -Cert $cert -FilePath $pfxPath -Password $pwd | Out-Null
    Export-Certificate -Cert $cert -FilePath $cerPath | Out-Null

    & $signTool sign /fd SHA256 /a /f $pfxPath /p "AmLichTest123!" $outMsix
    if ($LASTEXITCODE -ne 0) { throw "signtool thất bại." }
    Write-Host "Đã ký thử nghiệm! (Khi nộp lên Microsoft Store KHÔNG cần tự ký, Store sẽ tự ký bằng chứng chỉ Microsoft.)" -ForegroundColor Yellow
} else {
    Write-Host "[4/4] Bỏ qua tự ký (chuẩn để upload trực tiếp lên Microsoft Partner Center — Microsoft Store tự ký!)." -ForegroundColor Green
}

$sizeMB = [math]::Round((Get-Item $outMsix).Length / 1MB, 2)
Write-Host "HOÀN TẤT MSIX: $outMsix ($sizeMB MB)" -ForegroundColor Green
