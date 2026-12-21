# Bài tập viết code `az` – Deploy and Manage Apps on Azure Container Apps

> Tự viết lệnh `az` cho từng bài (Bash hoặc PowerShell), chạy thử trên subscription lab.
> Lời giải mẫu ở cuối file, nhớ làm trước rồi mới xem.
> Quy ước tên: dùng biến cho tên tài nguyên để dễ dọn dẹp. ACR cần tên duy nhất toàn cầu.

Gợi ý biến (Bash):

```bash
RG=rg-aca-lab
LOC=southeastasia
ENV=aca-env-lab
APP=hello-app
ACR=acrlab$RANDOM
```

---

## Bài 0 – Chuẩn bị
Viết lệnh để:
1. Cài/cập nhật extension `containerapp`.
2. Đăng ký provider `Microsoft.App` và `Microsoft.OperationalInsights`.
3. Tạo resource group.

## Bài 1 – Environment và app đầu tiên
1. Tạo Container Apps environment.
2. Deploy app dùng image `mcr.microsoft.com/k8se/quickstart:latest`, ingress **external**, target port 80.
3. In ra FQDN của app bằng `--query`.

## Bài 2 – Build image với ACR và kéo bằng managed identity
1. Tạo ACR (SKU Basic) và build image từ thư mục có Dockerfile bằng `az acr build` (tag `web:v1`).
2. Cập nhật app ở Bài 1: bật system-assigned identity, gán role `AcrPull` trên ACR cho identity đó, cấu hình registry dùng identity, rồi đổi image sang `web:v1`.
   *(Không dùng admin user của ACR.)*

## Bài 3 – Revision & chia traffic
1. Chuyển app sang revision mode `multiple`.
2. Tạo revision mới với suffix `v2` bằng cách thêm env var `APP_VERSION=2`.
3. Liệt kê revision (tên, active, traffic weight).
4. Chia traffic 80% cho `v1` và 20% cho `v2`. Gắn label `green` cho revision v2.
5. Chuyển 100% traffic sang `v2`.

## Bài 4 – Scale
1. Đặt min 0, max 10 replica.
2. Thêm scale rule HTTP tên `http-rule` với 50 concurrent requests.
3. (Nâng cao) Thêm rule `cpu` utilization 70%.

## Bài 5 – Secret
1. Tạo secret `db-pass` với giá trị bất kỳ.
2. Gán vào biến môi trường `DB_PASSWORD` qua `secretref`.
3. Đổi giá trị secret, rồi làm cho replica nhận giá trị mới.

## Bài 6 – Job theo lịch
1. Tạo job tên `report-job` chạy mỗi 5 phút (cron), timeout 300s, retry tối đa 1 lần, image bất kỳ (ví dụ `mcr.microsoft.com/k8se/quickstart-jobs:latest`).
2. Chạy job thủ công 1 lần.
3. Liệt kê các execution của job.

## Bài 7 – Log & giám sát
1. Xem log console của app theo thời gian thực.
2. Xem system log của app.
3. Truy vấn Log Analytics (KQL) lấy 20 dòng gần nhất bảng `ContainerAppConsoleLogs_CL` cho app của bạn.

## Bài 8 – Dapr
1. Bật Dapr cho app với app-id `hello-app`, port 80.
2. Kiểm tra cấu hình Dapr của app (`--query properties.configuration.dapr`).

## Bài 9 – Custom domain (đọc hiểu, chỉ viết lệnh)
Giả sử bạn sở hữu `app.contoso.example` đã trỏ CNAME về FQDN của app. Viết lệnh bind hostname kèm managed certificate.

## Bài 10 – Dọn dẹp
Xoá toàn bộ tài nguyên lab, không chờ hoàn tất.

---
---

## Lời giải mẫu

<details>
<summary>Bài 0</summary>

```bash
az extension add --name containerapp --upgrade
az provider register --namespace Microsoft.App
az provider register --namespace Microsoft.OperationalInsights
az group create -n $RG -l $LOC
```
</details>

<details>
<summary>Bài 1</summary>

```bash
az containerapp env create -n $ENV -g $RG -l $LOC

az containerapp create -n $APP -g $RG --environment $ENV \
  --image mcr.microsoft.com/k8se/quickstart:latest \
  --target-port 80 --ingress external \
  --query properties.configuration.ingress.fqdn -o tsv
```
</details>

<details>
<summary>Bài 2</summary>

```bash
az acr create -n $ACR -g $RG --sku Basic
az acr build -r $ACR -t web:v1 .          # chạy trong thư mục có Dockerfile

az containerapp identity assign -n $APP -g $RG --system-assigned
PRINCIPAL_ID=$(az containerapp show -n $APP -g $RG --query identity.principalId -o tsv)
ACR_ID=$(az acr show -n $ACR --query id -o tsv)
az role assignment create --assignee $PRINCIPAL_ID --role AcrPull --scope $ACR_ID

az containerapp registry set -n $APP -g $RG \
  --server $ACR.azurecr.io --identity system

az containerapp update -n $APP -g $RG --image $ACR.azurecr.io/web:v1
```
Role assignment có thể mất vài chục giây để có hiệu lực; nếu update lỗi pull image thì thử lại.
</details>

<details>
<summary>Bài 3</summary>

```bash
az containerapp revision set-mode -n $APP -g $RG --mode multiple

az containerapp update -n $APP -g $RG \
  --revision-suffix v2 --set-env-vars APP_VERSION=2

az containerapp revision list -n $APP -g $RG \
  --query "[].{name:name, active:properties.active, traffic:properties.trafficWeight}" -o table

# v1 là tên revision cũ, xem tên thật ở lệnh list phía trên
az containerapp ingress traffic set -n $APP -g $RG \
  --revision-weight <ten-revision-v1>=80 $APP--v2=20

az containerapp revision label add -n $APP -g $RG \
  --label green --revision $APP--v2

az containerapp ingress traffic set -n $APP -g $RG \
  --revision-weight $APP--v2=100
```
</details>

<details>
<summary>Bài 4</summary>

```bash
az containerapp update -n $APP -g $RG \
  --min-replicas 0 --max-replicas 10 \
  --scale-rule-name http-rule --scale-rule-type http \
  --scale-rule-http-concurrency 50

# Nâng cao: rule CPU
az containerapp update -n $APP -g $RG \
  --scale-rule-name cpu-rule --scale-rule-type cpu \
  --scale-rule-metadata type=Utilization value=70
```
Lưu ý: mỗi lần `update` với `--scale-rule-*` có thể thay thế rule cũ; kiểm tra lại bằng `az containerapp show --query properties.template.scale`. Nếu cần nhiều rule cùng lúc, dùng `--yaml`.
</details>

<details>
<summary>Bài 5</summary>

```bash
az containerapp secret set -n $APP -g $RG --secrets db-pass=Passw0rd123
az containerapp update -n $APP -g $RG --set-env-vars "DB_PASSWORD=secretref:db-pass"

# Đổi secret
az containerapp secret set -n $APP -g $RG --secrets db-pass=NewPassw0rd456
# Replica đang chạy chưa nhận giá trị mới -> restart revision đang active
az containerapp revision restart -n $APP -g $RG --revision <ten-revision-active>
```
</details>

<details>
<summary>Bài 6</summary>

```bash
az containerapp job create -n report-job -g $RG --environment $ENV \
  --trigger-type Schedule --cron-expression "*/5 * * * *" \
  --replica-timeout 300 --replica-retry-limit 1 \
  --replica-completion-count 1 --parallelism 1 \
  --image mcr.microsoft.com/k8se/quickstart-jobs:latest \
  --cpu 0.25 --memory 0.5Gi

az containerapp job start -n report-job -g $RG
az containerapp job execution list -n report-job -g $RG -o table
```
</details>

<details>
<summary>Bài 7</summary>

```bash
az containerapp logs show -n $APP -g $RG --follow
az containerapp logs show -n $APP -g $RG --type system

WS_ID=$(az containerapp env show -n $ENV -g $RG \
  --query properties.appLogsConfiguration.logAnalyticsConfiguration.customerId -o tsv)
az monitor log-analytics query -w $WS_ID \
  --analytics-query "ContainerAppConsoleLogs_CL | where ContainerAppName_s == '$APP' | take 20"
```
Log Analytics có độ trễ ingest vài phút; nếu rỗng thì đợi rồi chạy lại.
</details>

<details>
<summary>Bài 8</summary>

```bash
az containerapp dapr enable -n $APP -g $RG --dapr-app-id hello-app --dapr-app-port 80
az containerapp show -n $APP -g $RG --query properties.configuration.dapr
```
</details>

<details>
<summary>Bài 9</summary>

```bash
az containerapp hostname bind -n $APP -g $RG \
  --hostname app.contoso.example --environment $ENV \
  --validation-method CNAME
```
Cần thêm bản ghi DNS (CNAME và TXT `asuid.<subdomain>` với custom domain verification ID của environment) trước khi bind.
</details>

<details>
<summary>Bài 10</summary>

```bash
az group delete -n $RG --yes --no-wait
```
</details>
