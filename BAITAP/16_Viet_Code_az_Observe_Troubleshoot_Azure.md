# Bài tập viết code `az` – Observe and Troubleshoot Apps on Azure

> Tự viết lệnh `az` cho từng bài (Bash), chạy thử trên subscription lab. Lời giải mẫu ở cuối file, làm trước rồi mới xem.
> **Bài 1–9: cơ bản. Bài 10–14: nâng cao.**
> Kịch bản xuyên suốt: một Container App + Azure OpenAI, đẩy log/metric/trace vào Log Analytics và Application Insights, tạo cảnh báo, rồi gây lỗi để điều tra.
> Dữ liệu log cần vài phút mới xuất hiện sau khi phát sinh; nếu truy vấn rỗng, chờ rồi chạy lại.

Gợi ý biến:

```bash
RG=rg-observe-lab
LOC=southeastasia
SUFFIX=$RANDOM
WS=law-obs-$SUFFIX
AI=appi-obs-$SUFFIX
ENV=aca-env-obs
APP=obs-app
AOAI=aoai-obs$SUFFIX
AG=ag-obs
```

---

## Bài 0 – Chuẩn bị
Tạo resource group và cài extension cần thiết (`containerapp`, `application-insights`, `scheduled-query`).

## Bài 1 – Log Analytics và Application Insights
1. Tạo Log Analytics workspace (lưu giữ 30 ngày).
2. Tạo Application Insights workspace-based gắn vào workspace đó.
3. Lấy `connectionString` của Application Insights.

## Bài 2 – Container App gửi log và telemetry
1. Tạo Container Apps environment gắn Log Analytics (cần workspace id và key).
2. Tạo app (image quickstart, ingress external) có env var `APPLICATIONINSIGHTS_CONNECTION_STRING`.

## Bài 3 – Phát sinh lưu lượng
Gửi 50 request tới app, đếm số lần theo mã HTTP.

## Bài 4 – Xem log từ CLI
1. Xem log console theo thời gian thực.
2. Xem system log.
3. Xem các revision và trạng thái replica.

## Bài 5 – Truy vấn KQL
Từ CLI, viết 3 truy vấn:
1. 20 dòng console log gần nhất của app trong `ContainerAppConsoleLogs_CL`.
2. Số dòng system log theo `Reason_s` trong 1 giờ qua (`ContainerAppSystemLogs_CL`).
3. Số request theo mã kết quả (`AppRequests`) hoặc, nếu app chưa gửi telemetry, bỏ qua và ghi chú vì sao.

## Bài 6 – Diagnostic settings cho Azure OpenAI
1. Tạo Azure OpenAI.
2. Gửi tất cả resource logs và metrics vào Log Analytics bằng diagnostic settings.

## Bài 7 – Action group và metric alert
1. Tạo action group gửi email.
2. Tạo metric alert cho Container App khi `RestartCount` tổng > 3 trong 5 phút.

## Bài 8 – Activity Log và lỗi triển khai
1. Liệt kê các thao tác **thất bại** trong resource group trong 1 ngày qua.
2. Viết lệnh xem các operation thất bại của một deployment tên `<deploy-name>`.

## Bài 9 – Xem metric
Xem metric `Requests` của Container App (tổng theo 5 phút, 1 giờ gần nhất).

---

## Bài 10 – (Nâng cao) Log search alert bằng KQL
Tạo scheduled query alert: cảnh báo khi trong 5 phút có hơn 5 dòng `AppExceptions` (hoặc hơn 5 dòng console log chứa chữ `error`), gửi qua action group, severity 2.

## Bài 11 – (Nâng cao) Điều tra sự cố: tìm dependency chậm
Viết truy vấn KQL: lấy 10 request chậm nhất trong 1 giờ qua và join với `AppDependencies` theo `OperationId` để tìm dependency chiếm nhiều thời gian nhất.
Viết thêm truy vấn lấy p50/p95/p99 độ trễ request theo từng 5 phút.

## Bài 12 – (Nâng cao) Cold start và scale
1. Đặt `min-replicas 0`, đo thời gian response request đầu sau khi rảnh (dùng `curl -w`).
2. Đặt `min-replicas 1`, đo lại và so sánh.

## Bài 13 – (Nâng cao) Kiểm soát chi phí log
1. Đặt daily cap 1 GB cho workspace.
2. Đặt retention của bảng `AppTraces` là 30 ngày, tổng lưu giữ (archive) 90 ngày.

## Bài 14 – (Nâng cao) Cảnh báo cho Azure OpenAI 429
Dùng log của Azure OpenAI (đã gửi vào Log Analytics ở Bài 6) viết scheduled query alert khi số response 429 > 10 trong 5 phút.

## Bài 15 – Dọn dẹp
Xoá toàn bộ tài nguyên lab.

---
---

## Lời giải mẫu

<details>
<summary>Bài 0</summary>

```bash
az group create -n $RG -l $LOC
az extension add --name containerapp --upgrade
az extension add --name application-insights --upgrade
az extension add --name scheduled-query --upgrade
az provider register --namespace Microsoft.App
az provider register --namespace Microsoft.OperationalInsights
az provider register --namespace Microsoft.Insights
```
</details>

<details>
<summary>Bài 1</summary>

```bash
az monitor log-analytics workspace create -g $RG -n $WS -l $LOC --retention-time 30
WS_ID=$(az monitor log-analytics workspace show -g $RG -n $WS --query id -o tsv)
WS_CUST=$(az monitor log-analytics workspace show -g $RG -n $WS --query customerId -o tsv)

az monitor app-insights component create --app $AI -g $RG -l $LOC \
  --workspace $WS_ID --kind web
AI_CONN=$(az monitor app-insights component show --app $AI -g $RG --query connectionString -o tsv)
```
</details>

<details>
<summary>Bài 2</summary>

```bash
WS_KEY=$(az monitor log-analytics workspace get-shared-keys -g $RG -n $WS --query primarySharedKey -o tsv)

az containerapp env create -n $ENV -g $RG -l $LOC \
  --logs-workspace-id $WS_CUST --logs-workspace-key $WS_KEY

az containerapp create -n $APP -g $RG --environment $ENV \
  --image mcr.microsoft.com/k8se/quickstart:latest \
  --target-port 80 --ingress external \
  --env-vars "APPLICATIONINSIGHTS_CONNECTION_STRING=$AI_CONN"

FQDN=$(az containerapp show -n $APP -g $RG --query properties.configuration.ingress.fqdn -o tsv)
```
Image quickstart không tự gửi telemetry tới Application Insights; biến môi trường chỉ có tác dụng khi ứng dụng của bạn dùng OpenTelemetry Distro. Phần log console/system vẫn có trong Log Analytics.
</details>

<details>
<summary>Bài 3</summary>

```bash
for i in $(seq 1 50); do
  curl -s -o /dev/null -w "%{http_code}\n" https://$FQDN/
done | sort | uniq -c

# Thêm vài request lỗi (404)
for i in 1 2 3; do curl -s -o /dev/null -w "%{http_code}\n" https://$FQDN/not-found; done
```
</details>

<details>
<summary>Bài 4</summary>

```bash
az containerapp logs show -n $APP -g $RG --follow --tail 30
az containerapp logs show -n $APP -g $RG --type system --tail 30

az containerapp revision list -n $APP -g $RG \
  --query "[].{name:name, active:properties.active, replicas:properties.replicas, health:properties.healthState}" -o table
```
</details>

<details>
<summary>Bài 5</summary>

```bash
# 1
az monitor log-analytics query -w $WS_CUST --analytics-query \
  "ContainerAppConsoleLogs_CL | where ContainerAppName_s == '$APP' | order by TimeGenerated desc | take 20"

# 2
az monitor log-analytics query -w $WS_CUST --analytics-query \
  "ContainerAppSystemLogs_CL | where ContainerAppName_s == '$APP' and TimeGenerated > ago(1h) | summarize count() by Reason_s"

# 3 (chỉ có dữ liệu khi app gửi telemetry bằng OpenTelemetry)
az monitor log-analytics query -w $WS_CUST --analytics-query \
  "AppRequests | where TimeGenerated > ago(1h) | summarize count() by ResultCode"
```
Tên cột (`ContainerAppName_s`, `Reason_s`) có thể khác nếu workspace dùng bảng resource-specific; kiểm tra schema trong portal. Nếu bảng chưa tồn tại, truy vấn báo lỗi, nghĩa là chưa có dữ liệu.
</details>

<details>
<summary>Bài 6</summary>

```bash
az cognitiveservices account create -n $AOAI -g $RG -l $LOC \
  --kind OpenAI --sku S0 --custom-domain $AOAI
AOAI_ID=$(az cognitiveservices account show -n $AOAI -g $RG --query id -o tsv)

az monitor diagnostic-settings create --name aoai-diag --resource $AOAI_ID \
  --workspace $WS_ID \
  --logs '[{"categoryGroup":"allLogs","enabled":true}]' \
  --metrics '[{"category":"AllMetrics","enabled":true}]'
```
Nếu `categoryGroup` không được chấp nhận, liệt kê category bằng `az monitor diagnostic-settings categories list --resource $AOAI_ID` rồi khai báo từng category.
</details>

<details>
<summary>Bài 7</summary>

```bash
az monitor action-group create -n $AG -g $RG --short-name obsag \
  --action email admin you@example.com
AG_ID=$(az monitor action-group show -n $AG -g $RG --query id -o tsv)

APP_ID=$(az containerapp show -n $APP -g $RG --query id -o tsv)
az monitor metrics alert create -n alert-restarts -g $RG --scopes $APP_ID \
  --condition "total RestartCount > 3" \
  --window-size 5m --evaluation-frequency 1m \
  --severity 2 --action $AG_ID --description "Container restarts > 3 trong 5 phút"
```
Thay `you@example.com` bằng email của bạn. Tên metric kiểm tra bằng `az monitor metrics list-definitions --resource $APP_ID -o table`.
</details>

<details>
<summary>Bài 8</summary>

```bash
az monitor activity-log list -g $RG --offset 1d \
  --query "[?status.value=='Failed'].{time:eventTimestamp, op:operationName.localizedValue, msg:properties.statusMessage}" -o table

az deployment operation group list -g $RG -n <deploy-name> \
  --query "[?properties.provisioningState=='Failed'].{res:properties.targetResource.resourceName, msg:properties.statusMessage}" -o json
```
Liệt kê tên deployment bằng `az deployment group list -g $RG -o table`.
</details>

<details>
<summary>Bài 9</summary>

```bash
az monitor metrics list --resource $APP_ID --metric Requests \
  --aggregation Total --interval PT5M --offset 1h -o table
```
</details>

<details>
<summary>Bài 10</summary>

```bash
az monitor scheduled-query create -n alert-errors -g $RG \
  --scopes $WS_ID \
  --condition "count 'q1' > 5" \
  --condition-query q1="ContainerAppConsoleLogs_CL | where ContainerAppName_s == '$APP' and Log_s contains 'error'" \
  --window-size 5m --evaluation-frequency 5m \
  --severity 2 --action-groups $AG_ID \
  --description "Hơn 5 dòng log chứa 'error' trong 5 phút"
```
Với app gửi telemetry, thay truy vấn bằng `AppExceptions | where TimeGenerated > ago(5m)`. Nếu lệnh báo lỗi cú pháp `--condition`, xem `az monitor scheduled-query create -h` vì định dạng có thể thay đổi theo phiên bản extension.
</details>

<details>
<summary>Bài 11</summary>

```bash
# 10 request chậm nhất + dependency chiếm nhiều thời gian nhất trong từng request
az monitor log-analytics query -w $WS_CUST --analytics-query "
let slow = AppRequests | where TimeGenerated > ago(1h) | top 10 by DurationMs desc | project OperationId, Name, DurationMs;
slow
| join kind=leftouter (
    AppDependencies | where TimeGenerated > ago(1h)
    | summarize depMs = sum(DurationMs), maxDepMs = max(DurationMs), depTarget = take_any(Target) by OperationId
) on OperationId
| project Name, DurationMs, depMs, maxDepMs, depTarget
| order by DurationMs desc"

# p50/p95/p99 theo 5 phút
az monitor log-analytics query -w $WS_CUST --analytics-query "
AppRequests | where TimeGenerated > ago(1h)
| summarize p50=percentile(DurationMs,50), p95=percentile(DurationMs,95), p99=percentile(DurationMs,99) by bin(TimeGenerated, 5m)
| order by TimeGenerated asc"
```
Cần dữ liệu telemetry thật (OpenTelemetry) mới có kết quả.
</details>

<details>
<summary>Bài 12</summary>

```bash
az containerapp update -n $APP -g $RG --min-replicas 0 --max-replicas 3
sleep 600     # chờ app scale về 0 (phụ thuộc cấu hình scale)
curl -s -o /dev/null -w "cold: %{time_total}s\n" https://$FQDN/

az containerapp update -n $APP -g $RG --min-replicas 1
curl -s -o /dev/null -w "warm: %{time_total}s\n" https://$FQDN/
```
Thời gian chờ để về 0 phụ thuộc scale rule; có thể cần lâu hơn hoặc rút ngắn bằng cách chỉnh cooldown.
</details>

<details>
<summary>Bài 13</summary>

```bash
az monitor log-analytics workspace update -g $RG -n $WS --quota 1

az monitor log-analytics workspace table update -g $RG --workspace-name $WS -n AppTraces \
  --retention-time 30 --total-retention-time 90
```
Bảng `AppTraces` chỉ tồn tại sau khi có dữ liệu từ Application Insights workspace-based. Daily cap chặn việc nạp dữ liệu khi vượt hạn mức nên có thể mất log; cân nhắc trước khi dùng ở sản xuất.
</details>

<details>
<summary>Bài 14</summary>

```bash
az monitor scheduled-query create -n alert-aoai-429 -g $RG \
  --scopes $WS_ID \
  --condition "count 'q1' > 10" \
  --condition-query q1="AzureDiagnostics | where ResourceProvider == 'MICROSOFT.COGNITIVESERVICES' and ResultSignature == '429'" \
  --window-size 5m --evaluation-frequency 5m \
  --severity 2 --action-groups $AG_ID \
  --description "Azure OpenAI trả 429 > 10 lần trong 5 phút"
```
Tên cột/bảng phụ thuộc cách xuất log (`AzureDiagnostics` hoặc bảng riêng như `AzureOpenAIRequestUsage`/`ApiManagementGatewayLogs`); kiểm tra schema thực tế trước. Phương án thay thế là metric alert trên metric yêu cầu theo `StatusCode`.
</details>

<details>
<summary>Bài 15</summary>

```bash
az group delete -n $RG --yes --no-wait
```
Azure OpenAI bị xoá mềm; muốn dùng lại tên thì `az cognitiveservices account purge`.
</details>
