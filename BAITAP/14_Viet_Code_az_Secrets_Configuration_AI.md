# Bài tập viết code `az` – Manage Application Secrets and Configuration for AI Solutions

> Tự viết lệnh `az` cho từng bài (Bash), chạy thử trên subscription lab. Lời giải mẫu ở cuối file, làm trước rồi mới xem.
> **Bài 1–9: cơ bản. Bài 10–14: nâng cao.**
> Phạm vi: Key Vault, App Configuration, Azure OpenAI (key và Entra), Container Apps, Function App, Event Grid, audit log.

Gợi ý biến:

```bash
RG=rg-secrets-lab
LOC=southeastasia
SUFFIX=$RANDOM
KV=kvsec$SUFFIX              # 3-24 ký tự, duy nhất toàn cầu
AC=appcfg-sec-$SUFFIX        # App Configuration
AOAI=aoai-sec$SUFFIX
ENV=aca-env-sec
APP=secret-app
WS=law-sec-$SUFFIX
ME=$(az ad signed-in-user show --query id -o tsv)
```

---

## Bài 0 – Chuẩn bị
Tạo resource group.

## Bài 1 – Key Vault an toàn
Tạo Key Vault dùng RBAC, bật purge protection, soft-delete 7 ngày. Gán cho bạn role `Key Vault Secrets Officer`.

## Bài 2 – Secret và version
1. Tạo secret `AiApiKey` giá trị bất kỳ, có ngày hết hạn sau 90 ngày.
2. Cập nhật giá trị (tạo version mới) và liệt kê các version.
3. Lấy secret mới nhất, chỉ in ra giá trị.

## Bài 3 – Xoá và khôi phục
Xoá secret `AiApiKey`, liệt kê secret đã xoá, rồi khôi phục.

## Bài 4 – App Configuration
1. Tạo App Configuration store (SKU `Standard`).
2. Tạo key `Ai:Model` giá trị `gpt-4o-mini` với label `dev`, và `gpt-4o` với label `prod`.
3. Liệt kê các key `Ai:*` theo label `dev`.

## Bài 5 – Key Vault reference trong App Configuration
Tạo key `Ai:ApiKey` (label `dev`) là Key Vault reference tới secret `AiApiKey`.

## Bài 6 – Feature flag
Tạo feature flag `UseNewModel`, tắt mặc định, rồi bật; thêm filter percentage 25%.

## Bài 7 – Container App đọc secret từ Key Vault
1. Tạo Container Apps environment và app (image quickstart) với system-assigned identity.
2. Gán identity role `Key Vault Secrets User` trên vault.
3. Khai báo secret `ai-key` kiểu `keyvaultref` tới `AiApiKey` và gán vào env var `AI_API_KEY` qua `secretref`.

## Bài 8 – Function App dùng Key Vault reference
Tạo Function App (Flex Consumption hoặc plan khác bạn chọn) có identity, gán `Key Vault Secrets User`, đặt app setting `AI_API_KEY` bằng `@Microsoft.KeyVault(...)`.

## Bài 9 – Phân quyền App Configuration
Gán cho identity của Container App role `App Configuration Data Reader` trên store ở Bài 4.

---

## Bài 10 – (Nâng cao) Mạng cho Key Vault
Đặt firewall Key Vault: mặc định Deny, cho phép IP của bạn và dịch vụ tin cậy (`AzureServices`).

## Bài 11 – (Nâng cao) Xoay vòng key Azure OpenAI
1. Tạo Azure OpenAI.
2. Lưu `key1` vào Key Vault dưới tên `AoaiKey`.
3. Tạo lại (regenerate) `key2`, rồi cập nhật Key Vault sang `key2` (version mới).

## Bài 12 – (Nâng cao) Bỏ key, chỉ dùng Entra
Tắt local auth của Azure OpenAI và gán `Cognitive Services OpenAI User` cho identity của Container App.

## Bài 13 – (Nâng cao) Tự động xoay vòng: sự kiện sắp hết hạn
Tạo Event Grid system topic cho Key Vault và event subscription gửi sự kiện `Microsoft.KeyVault.SecretNearExpiry` vào một Storage Queue.

## Bài 14 – (Nâng cao) Audit và snapshot
1. Bật diagnostic settings cho Key Vault gửi `AuditEvent` vào Log Analytics; truy vấn các lần truy cập secret gần đây.
2. Tạo snapshot của các key `Ai:*` label `prod` trong App Configuration.

## Bài 15 – Dọn dẹp
Xoá tài nguyên lab, xử lý soft-delete/purge protection.

---
---

## Lời giải mẫu

<details>
<summary>Bài 0</summary>

```bash
az group create -n $RG -l $LOC
```
</details>

<details>
<summary>Bài 1</summary>

```bash
az keyvault create -n $KV -g $RG -l $LOC \
  --enable-rbac-authorization true \
  --enable-purge-protection true --retention-days 7

KV_ID=$(az keyvault show -n $KV --query id -o tsv)
az role assignment create --assignee $ME --role "Key Vault Secrets Officer" --scope $KV_ID
```
Purge protection không tắt lại được; với lab, tên vault bị giữ tới hết thời gian lưu giữ (xem Bài 15). Role có thể cần vài chục giây để có hiệu lực.
</details>

<details>
<summary>Bài 2</summary>

```bash
EXP=$(date -u -d "+90 days" +%Y-%m-%dT%H:%MZ)    # Linux/Git Bash; macOS: date -u -v+90d +%Y-%m-%dT%H:%MZ
az keyvault secret set --vault-name $KV -n AiApiKey --value "sk-demo-v1" --expires $EXP

az keyvault secret set --vault-name $KV -n AiApiKey --value "sk-demo-v2"
az keyvault secret list-versions --vault-name $KV -n AiApiKey -o table

az keyvault secret show --vault-name $KV -n AiApiKey --query value -o tsv
```
Version thứ hai không kế thừa `expires` của version đầu; truyền lại `--expires` nếu muốn.
</details>

<details>
<summary>Bài 3</summary>

```bash
az keyvault secret delete --vault-name $KV -n AiApiKey
az keyvault secret list-deleted --vault-name $KV -o table
az keyvault secret recover --vault-name $KV -n AiApiKey
```
Không thể `purge` khi đã bật purge protection.
</details>

<details>
<summary>Bài 4</summary>

```bash
az appconfig create -g $RG -n $AC -l $LOC --sku Standard

az appconfig kv set -n $AC --key "Ai:Model" --value "gpt-4o-mini" --label dev --yes --auth-mode login
az appconfig kv set -n $AC --key "Ai:Model" --value "gpt-4o"      --label prod --yes --auth-mode login

az appconfig kv list -n $AC --key "Ai:*" --label dev --auth-mode login -o table
```
`--auth-mode login` cần bạn có role `App Configuration Data Owner`. Nếu bị Forbidden, gán role đó cho bản thân trên store (hoặc bỏ `--auth-mode login` để dùng access key).
</details>

<details>
<summary>Bài 5</summary>

```bash
SECRET_URI=$(az keyvault secret show --vault-name $KV -n AiApiKey --query id -o tsv)
SECRET_URI_NOVER=${SECRET_URI%/*}           # bỏ phần version để luôn lấy bản mới nhất

az appconfig kv set-keyvault -n $AC --key "Ai:ApiKey" --label dev \
  --secret-identifier "$SECRET_URI_NOVER" --yes --auth-mode login
```
Ứng dụng đọc key này (qua provider App Configuration) sẽ tự động gọi Key Vault bằng identity của nó.
</details>

<details>
<summary>Bài 6</summary>

```bash
az appconfig feature set -n $AC --feature UseNewModel --yes --auth-mode login
az appconfig feature enable -n $AC --feature UseNewModel --yes --auth-mode login
az appconfig feature filter add -n $AC --feature UseNewModel \
  --filter-name Microsoft.Percentage --filter-parameters Value=25 --yes --auth-mode login
az appconfig feature show -n $AC --feature UseNewModel --auth-mode login
```
</details>

<details>
<summary>Bài 7</summary>

```bash
az extension add --name containerapp --upgrade
az containerapp env create -n $ENV -g $RG -l $LOC

az containerapp create -n $APP -g $RG --environment $ENV \
  --image mcr.microsoft.com/k8se/quickstart:latest \
  --target-port 80 --ingress external --system-assigned

CA_PID=$(az containerapp show -n $APP -g $RG --query identity.principalId -o tsv)
az role assignment create --assignee-object-id $CA_PID --assignee-principal-type ServicePrincipal \
  --role "Key Vault Secrets User" --scope $KV_ID

az containerapp secret set -n $APP -g $RG \
  --secrets "ai-key=keyvaultref:$SECRET_URI_NOVER,identityref:system"

az containerapp update -n $APP -g $RG --set-env-vars "AI_API_KEY=secretref:ai-key"
```
Role cần thời gian lan truyền; nếu `secret set` lỗi quyền thì chờ rồi chạy lại.
</details>

<details>
<summary>Bài 8</summary>

```bash
ST=stsec$SUFFIX
FUNC=func-sec-$SUFFIX
az storage account create -n $ST -g $RG -l $LOC --sku Standard_LRS
az functionapp create -g $RG -n $FUNC --storage-account $ST \
  --flexconsumption-location $LOC --runtime python --runtime-version 3.11
az functionapp identity assign -g $RG -n $FUNC
F_PID=$(az functionapp identity show -g $RG -n $FUNC --query principalId -o tsv)

az role assignment create --assignee-object-id $F_PID --assignee-principal-type ServicePrincipal \
  --role "Key Vault Secrets User" --scope $KV_ID

az functionapp config appsettings set -g $RG -n $FUNC --settings \
  "AI_API_KEY=@Microsoft.KeyVault(SecretUri=https://$KV.vault.azure.net/secrets/AiApiKey/)"
```
Có thể dùng plan khác (ví dụ Premium) nếu Flex không có ở region của bạn.
</details>

<details>
<summary>Bài 9</summary>

```bash
AC_ID=$(az appconfig show -n $AC -g $RG --query id -o tsv)
az role assignment create --assignee-object-id $CA_PID --assignee-principal-type ServicePrincipal \
  --role "App Configuration Data Reader" --scope $AC_ID
```
</details>

<details>
<summary>Bài 10</summary>

```bash
MYIP=$(curl -s https://api.ipify.org)
az keyvault network-rule add -n $KV --ip-address $MYIP/32
az keyvault update -n $KV -g $RG --default-action Deny --bypass AzureServices
az keyvault show -n $KV --query properties.networkAcls
```
Sau khi Deny, các client ngoài IP cho phép sẽ không đọc được vault. Container Apps/Functions cần private endpoint hoặc dải IP outbound được cho phép; `AzureServices` chỉ áp dụng với một số dịch vụ tin cậy.
</details>

<details>
<summary>Bài 11</summary>

```bash
az cognitiveservices account create -n $AOAI -g $RG -l $LOC \
  --kind OpenAI --sku S0 --custom-domain $AOAI

K1=$(az cognitiveservices account keys list -n $AOAI -g $RG --query key1 -o tsv)
az keyvault secret set --vault-name $KV -n AoaiKey --value "$K1" -o none

az cognitiveservices account keys regenerate -n $AOAI -g $RG --key-name key2
K2=$(az cognitiveservices account keys list -n $AOAI -g $RG --query key2 -o tsv)
az keyvault secret set --vault-name $KV -n AoaiKey --value "$K2" -o none

az keyvault secret list-versions --vault-name $KV -n AoaiKey -o table
```
Quy trình xoay vòng thực tế: (1) tạo lại key dự phòng, (2) cập nhật Key Vault, (3) ứng dụng chuyển sang key mới, (4) tạo lại key cũ. Tránh `echo` key ra log.
</details>

<details>
<summary>Bài 12</summary>

```bash
AOAI_ID=$(az cognitiveservices account show -n $AOAI -g $RG --query id -o tsv)
az role assignment create --assignee-object-id $CA_PID --assignee-principal-type ServicePrincipal \
  --role "Cognitive Services OpenAI User" --scope $AOAI_ID

az resource update --ids $AOAI_ID --set properties.disableLocalAuth=true
az cognitiveservices account show -n $AOAI -g $RG --query properties.disableLocalAuth
```
Sau khi tắt local auth, mọi client dùng key sẽ bị từ chối; chuyển client sang `DefaultAzureCredential` trước.
</details>

<details>
<summary>Bài 13</summary>

```bash
az provider register --namespace Microsoft.EventGrid
STQ=stq$SUFFIX
az storage account create -n $STQ -g $RG -l $LOC --sku Standard_LRS
az storage queue create --account-name $STQ -n secret-expiry --auth-mode login
STQ_ID=$(az storage account show -n $STQ -g $RG --query id -o tsv)

az eventgrid system-topic create -g $RG -n st-kv-$SUFFIX -l $LOC \
  --source $KV_ID --topic-type Microsoft.KeyVault.vaults

az eventgrid system-topic event-subscription create -g $RG \
  --system-topic-name st-kv-$SUFFIX -n secret-near-expiry \
  --endpoint-type storagequeue --endpoint "$STQ_ID/queueservices/default/queues/secret-expiry" \
  --included-event-types Microsoft.KeyVault.SecretNearExpiry
```
Bạn cần role `Storage Queue Data Contributor` để tạo queue với `--auth-mode login`. Sự kiện `SecretNearExpiry` chỉ phát ra cho secret có `expires`. Sau đó Function có queue trigger sẽ tạo key mới và ghi version mới vào Key Vault.
</details>

<details>
<summary>Bài 14</summary>

```bash
az monitor log-analytics workspace create -g $RG -n $WS -l $LOC
WS_ID=$(az monitor log-analytics workspace show -g $RG -n $WS --query id -o tsv)
WS_CUST=$(az monitor log-analytics workspace show -g $RG -n $WS --query customerId -o tsv)

az monitor diagnostic-settings create --name kv-audit --resource $KV_ID --workspace $WS_ID \
  --logs '[{"category":"AuditEvent","enabled":true}]'

# Sau vài phút có dữ liệu
az monitor log-analytics query -w $WS_CUST --analytics-query \
  "AzureDiagnostics | where ResourceProvider == 'MICROSOFT.KEYVAULT' and OperationName == 'SecretGet' | project TimeGenerated, CallerIPAddress, identity_claim_oid_g, ResultSignature | order by TimeGenerated desc | take 20"

az appconfig snapshot create -n $AC --name snap-prod-v1 \
  --filters '[{"key":"Ai:*","label":"prod"}]' --auth-mode login
az appconfig snapshot show -n $AC --name snap-prod-v1 --auth-mode login
```
Tên cột trong `AzureDiagnostics` có thể khác (ví dụ khi dùng bảng resource-specific `AZKVAuditLogs`); kiểm tra schema trong workspace. Snapshot có thể mất vài giây để chuyển trạng thái sang `ready`.
</details>

<details>
<summary>Bài 15</summary>

```bash
az group delete -n $RG --yes --no-wait
```
Key Vault có purge protection nên **không purge được** trước khi hết 7 ngày, và tên vault bị giữ trong thời gian đó (dùng tên khác nếu làm lại). Azure OpenAI và App Configuration cũng có soft-delete: `az cognitiveservices account purge`, `az appconfig purge`.
</details>
