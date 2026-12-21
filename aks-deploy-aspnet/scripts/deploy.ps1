<#
.SYNOPSIS
    Triển khai aks-aspnet lên Azure Kubernetes Service (AKS).

.DESCRIPTION
    Các bước: Resource Group -> ACR -> AKS (gắn ACR) -> build image trên ACR -> kubectl apply.
    CẢNH BÁO CHI PHÍ: AKS (2 node VM) + Load Balancer IP công khai tính tiền theo giờ.
    Học xong hãy chạy scripts\cleanup.ps1 để xoá toàn bộ.

.EXAMPLE
    .\scripts\deploy.ps1 -AcrName acraksaspnet12345
    # AcrName: chỉ chữ thường + số, 5-50 ký tự, DUY NHẤT toàn cầu.
#>
param(
    [Parameter(Mandatory = $true)][string]$AcrName,
    [string]$ResourceGroup = "rg-aks-aspnet",
    [string]$Location      = "southeastasia",
    [string]$ClusterName   = "aks-aspnet",
    # Nếu SKU không có ở region của bạn: thử Standard_D2s_v6 / Standard_D2s_v3 ...
    # Kiểm tra: az vm list-skus -l <region> --size Standard_D2s --query "[].name" -o tsv
    [string]$NodeVmSize    = "Standard_D2s_v5",
    [int]$NodeCount        = 2,
    [string]$Tag           = "1.0.0"
)

$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot

function Invoke-Step([string]$Title, [scriptblock]$Block) {
    Write-Host "`n==> $Title" -ForegroundColor Cyan
    $global:LASTEXITCODE = 0
    & $Block
    if ($LASTEXITCODE -ne 0) { throw "Bước '$Title' thất bại (exit code $LASTEXITCODE)" }
}

foreach ($tool in "az", "kubectl") {
    if (-not (Get-Command $tool -ErrorAction SilentlyContinue)) { throw "Thiếu công cụ '$tool' trong PATH." }
}
az account show --query "{subscription:name, user:user.name}" -o table
Write-Host "Sẽ tạo tài nguyên trong subscription ở trên. Nhấn Ctrl+C trong 5 giây để huỷ..." -ForegroundColor Yellow
Start-Sleep -Seconds 5

Invoke-Step "Tạo resource group $ResourceGroup ($Location)" {
    az group create --name $ResourceGroup --location $Location --output none
}

Invoke-Step "Tạo Azure Container Registry $AcrName (SKU Basic)" {
    az acr create --resource-group $ResourceGroup --name $AcrName --sku Basic --output none
}

Invoke-Step "Tạo AKS $ClusterName ($NodeCount x $NodeVmSize) - mất khoảng 5-10 phút" {
    # --attach-acr: cấp quyền AcrPull cho kubelet của cluster để kéo image từ ACR
    az aks create --resource-group $ResourceGroup --name $ClusterName `
        --node-count $NodeCount --node-vm-size $NodeVmSize `
        --attach-acr $AcrName --generate-ssh-keys --output none
}

Invoke-Step "Build image trên ACR (không cần Docker cục bộ)" {
    az acr build --registry $AcrName --image "aks-aspnet:$Tag" `
        --build-arg "APP_VERSION=$Tag" "$root\src\AksDemo.Api"
}

Invoke-Step "Lấy thông tin kết nối cluster cho kubectl" {
    az aks get-credentials --resource-group $ResourceGroup --name $ClusterName --overwrite-existing
}

$acrServer = (az acr show --name $AcrName --resource-group $ResourceGroup --query loginServer -o tsv)

Invoke-Step "Áp dụng namespace + ConfigMap" {
    kubectl apply -f "$root\k8s\namespace.yaml"
    kubectl apply -f "$root\k8s\configmap.yaml"
}

Invoke-Step "Tạo Secret (giá trị ngẫu nhiên, không lưu vào file)" {
    $key = [guid]::NewGuid().ToString("N")
    kubectl create secret generic aks-aspnet-secret --namespace aks-demo `
        --from-literal=App__ApiKey=$key --dry-run=client -o yaml | kubectl apply -f -
}

Invoke-Step "Triển khai Deployment (image $acrServer/aks-aspnet:$Tag), Service, HPA" {
    $yaml = (Get-Content "$root\k8s\deployment.yaml" -Raw -Encoding UTF8) `
        -replace "ACR_LOGIN_SERVER", $acrServer -replace "IMAGE_TAG", $Tag
    $yaml | kubectl apply -f -
    kubectl apply -f "$root\k8s\service.yaml"
    kubectl apply -f "$root\k8s\hpa.yaml"
}

Invoke-Step "Chờ rollout hoàn tất" {
    kubectl rollout status deployment/aks-aspnet --namespace aks-demo --timeout=180s
}

Write-Host "`nTrạng thái:" -ForegroundColor Green
kubectl get pods,svc,hpa --namespace aks-demo
Write-Host "`nEXTERNAL-IP của service có thể mất 1-2 phút mới xuất hiện. Theo dõi bằng:" -ForegroundColor Yellow
Write-Host "  kubectl get svc aks-aspnet -n aks-demo --watch"
Write-Host "Xong rồi nhớ dọn dẹp:  .\scripts\cleanup.ps1 -ResourceGroup $ResourceGroup" -ForegroundColor Yellow
