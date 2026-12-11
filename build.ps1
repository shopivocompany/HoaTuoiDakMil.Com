# =====================================================================
# ĐÓNG GÓI BẢN CHẠY CHO HOSTING (Plesk Windows)
# Chạy trong PowerShell, tại thư mục source:   .\build.ps1
# Kết quả:
#   ..\build_public\                 toàn bộ web đã build (đưa lên httpdocs)
#   ..\HoaTuoiDakMil-v<phiên bản>.zip   nén nội dung build_public
# Cần cài: .NET 10 SDK, Node.js 20+
# =====================================================================
param([string]$Version = "1.0.1")
$ErrorActionPreference = "Stop"
$src    = $PSScriptRoot
$root   = Split-Path $src -Parent
$out    = Join-Path $root "build_public"
$zip    = Join-Path $root "HoaTuoiDakMil-v$Version.zip"

Write-Host "1/4 Build trang quan tri (Vue)..." -ForegroundColor Cyan
Push-Location (Join-Path $src "HoaTuoi.Admin")
if (-not (Test-Path "node_modules")) { npm ci; if ($LASTEXITCODE) { throw "npm ci loi" } }
npm run build; if ($LASTEXITCODE) { throw "Build admin loi" }
Pop-Location

Write-Host "2/4 Build web (.NET publish)..." -ForegroundColor Cyan
if (Test-Path $out) { Remove-Item $out -Recurse -Force }
# Hosting Plesk Windows 64-bit: chỉ kèm thư viện cho Windows x64 (không kèm Linux/Mac), dùng .NET cài sẵn trên máy chủ
dotnet publish (Join-Path $src "HoaTuoi.Web\HoaTuoi.Web.csproj") -c Release -r win-x64 --self-contained false -o $out -p:Version=$Version --nologo
if ($LASTEXITCODE) { throw "dotnet publish loi" }

Write-Host "3/4 Chep du lieu web cu (de tu nap lan chay dau)..." -ForegroundColor Cyan
New-Item -ItemType Directory -Force (Join-Path $out "seed") | Out-Null
Copy-Item (Join-Path $src "seed\old_data.json") (Join-Path $out "seed\old_data.json")
Copy-Item (Join-Path $src "seed\upload") $out -Recurse -Force   # -> build_public\upload\...
New-Item -ItemType Directory -Force (Join-Path $out "logs") | Out-Null
# Chắc chắn không lọt cấu hình riêng của máy build
Remove-Item (Join-Path $out "appsettings.Local.json") -ErrorAction SilentlyContinue
Remove-Item (Join-Path $out "*.pdb") -ErrorAction SilentlyContinue

Write-Host "4/4 Nen thanh $zip ..." -ForegroundColor Cyan
if (Test-Path $zip) { Remove-Item $zip -Force }
Compress-Archive -Path (Join-Path $out "*") -DestinationPath $zip -CompressionLevel Optimal
$mb = [math]::Round((Get-Item $zip).Length / 1MB, 1)
Write-Host "XONG. $zip ($mb MB)" -ForegroundColor Green
