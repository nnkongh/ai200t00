<#
.SYNOPSIS
    Xoá toàn bộ tài nguyên đã tạo bởi deploy.ps1 (xoá cả resource group) để dừng tính phí.
#>
param(
    [string]$ResourceGroup = "rg-aks-aspnet"
)

$ErrorActionPreference = "Stop"

Write-Host "Resource group sẽ bị XOÁ VĨNH VIỄN cùng mọi tài nguyên bên trong:" -ForegroundColor Yellow
az resource list --resource-group $ResourceGroup --query "[].{Tên:name, Loại:type}" -o table

$answer = Read-Host "Gõ đúng tên resource group '$ResourceGroup' để xác nhận xoá"
if ($answer -ne $ResourceGroup) {
    Write-Host "Tên không khớp, đã huỷ." -ForegroundColor Red
    exit 1
}

az group delete --name $ResourceGroup --yes --no-wait
Write-Host "Đã gửi lệnh xoá (chạy nền). Kiểm tra: az group exists -n $ResourceGroup" -ForegroundColor Green
