# Bài tập viết code `az` – Integrate Backend Services for AI Solutions

> Tự viết lệnh `az` cho từng bài (Bash), chạy thử trên subscription lab. Lời giải mẫu ở cuối file, làm trước rồi mới xem.
> **Bài 1–8: cơ bản. Bài 9–12: nâng cao.**
> Phạm vi: Service Bus, Key Vault, Function App, Azure OpenAI, Event Grid, API Management (AI gateway), Application Insights, mạng riêng.
> Một số phần APIM (policy, backend pool, circuit breaker) cấu hình qua `az rest` gọi ARM REST API vì CLI không có lệnh riêng cho mọi thứ; `api-version` có thể cần đổi theo tài liệu mới nhất.

Gợi ý biến:

```bash
RG=rg-ai-backend-lab
LOC=southeastasia
SUFFIX=$RANDOM
SB=sbai$SUFFIX                 # Service Bus namespace
KV=kvai$SUFFIX                 # Key Vault (3-24 ký tự)
ST=stfunc$SUFFIX               # Storage cho Function (chữ thường, không gạch)
FUNC=func-ai-$SUFFIX
AOAI=aoai-backend$SUFFIX
APIM=apim-ai-$SUFFIX
AI=appi-ai-$SUFFIX
SUB=$(az account show --query id -o tsv)
```

---

## Bài 0 – Chuẩn bị
Tạo resource group.

## Bài 1 – Service Bus
1. Tạo namespace Service Bus SKU `Standard`.
2. Tạo queue `ai-requests` với `maxDeliveryCount = 5`, lock duration 1 phút, bật dead-lettering khi hết hạn.
3. Tạo topic `ai-results` và subscription `notifier`.

## Bài 2 – Key Vault
Tạo Key Vault dùng RBAC, lưu secret `ExternalApiKey`.

## Bài 3 – Function App với managed identity
1. Tạo Storage account.
2. Tạo Function App (Python 3.11, Linux, **Flex Consumption**).
3. Bật system-assigned identity.
4. Gán cho identity các role: gửi/nhận Service Bus, đọc secret Key Vault.
5. Đặt app setting kết nối Service Bus bằng identity (không dùng connection string) và một setting tham chiếu secret Key Vault.

## Bài 4 – Azure OpenAI
1. Tạo resource Azure OpenAI và deploy `gpt-4o-mini` tên `chat`.
2. Gán cho identity của Function App role `Cognitive Services OpenAI User`.

## Bài 5 – Application Insights
Tạo Application Insights (gắn Log Analytics workspace), rồi cấu hình `APPLICATIONINSIGHTS_CONNECTION_STRING` cho Function App.

## Bài 6 – Event Grid
Khi blob mới được tạo trong storage account, gửi sự kiện vào queue `ai-requests`. Viết lệnh tạo system topic và event subscription (lọc `Microsoft.Storage.BlobCreated`).

## Bài 7 – API Management cơ bản
1. Tạo APIM (gợi ý SKU `BasicV2` hoặc `Developer`, bật system-assigned identity).
2. Gán cho identity của APIM role `Cognitive Services OpenAI User` trên Azure OpenAI.
3. Tạo API `aoai` (path `openai`) trỏ tới endpoint Azure OpenAI và gắn vào product `ai-product`.

## Bài 8 – Quan sát hàng đợi
Viết lệnh xem số message đang chờ và số message trong dead-letter của queue `ai-requests`.

---

## Bài 9 – (Nâng cao) Policy AI gateway
Viết policy XML cho API `aoai` gồm:
1. Xác thực tới Azure OpenAI bằng managed identity.
2. Giới hạn 5000 tokens/phút theo subscription.
3. Xuất metric token với dimension `Subscription ID`.
Áp dụng policy bằng `az rest`.

## Bài 10 – (Nâng cao) Backend pool và circuit breaker
Tạo 2 backend (hai deployment/region Azure OpenAI; có thể dùng hai endpoint giả định) có circuit breaker (ngắt khi ≥ 3 lỗi 429/5xx trong 1 phút, mở lại sau 1 phút, tôn trọng `Retry-After`), rồi tạo backend pool với priority 1 và 2.

## Bài 11 – (Nâng cao) Mạng riêng cho Azure OpenAI
Tắt public network access của Azure OpenAI và tạo private endpoint trong một VNet/subnet đã có (tạo VNet nếu chưa có).

## Bài 12 – (Nâng cao) Script triển khai end-to-end
Viết `deploy.sh` (`set -euo pipefail`) gộp Bài 0, 1, 2, 3, 4, 5, in ra tên các tài nguyên cuối cùng, và nhắc dọn dẹp.

## Bài 13 – Dọn dẹp
Xoá toàn bộ tài nguyên lab.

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
az servicebus namespace create -g $RG -n $SB -l $LOC --sku Standard

az servicebus queue create -g $RG --namespace-name $SB -n ai-requests \
  --max-delivery-count 5 --lock-duration PT1M \
  --enable-dead-lettering-on-message-expiration true

az servicebus topic create -g $RG --namespace-name $SB -n ai-results
az servicebus topic subscription create -g $RG --namespace-name $SB \
  --topic-name ai-results -n notifier
```
</details>

<details>
<summary>Bài 2</summary>

```bash
az keyvault create -n $KV -g $RG -l $LOC --enable-rbac-authorization true

# Cần tự có quyền ghi secret trước (RBAC)
ME=$(az ad signed-in-user show --query id -o tsv)
az role assignment create --assignee $ME --role "Key Vault Secrets Officer" \
  --scope $(az keyvault show -n $KV --query id -o tsv)

az keyvault secret set --vault-name $KV -n ExternalApiKey --value "demo-key-123"
```
Role assignment cần vài chục giây để có hiệu lực; nếu `secret set` báo Forbidden thì chờ rồi thử lại.
</details>

<details>
<summary>Bài 3</summary>

```bash
az storage account create -n $ST -g $RG -l $LOC --sku Standard_LRS

az functionapp create -g $RG -n $FUNC \
  --storage-account $ST \
  --flexconsumption-location $LOC \
  --runtime python --runtime-version 3.11

az functionapp identity assign -g $RG -n $FUNC
FUNC_PID=$(az functionapp identity show -g $RG -n $FUNC --query principalId -o tsv)

SB_ID=$(az servicebus namespace show -g $RG -n $SB --query id -o tsv)
KV_ID=$(az keyvault show -n $KV --query id -o tsv)

for ROLE in "Azure Service Bus Data Sender" "Azure Service Bus Data Receiver"; do
  az role assignment create --assignee-object-id $FUNC_PID \
    --assignee-principal-type ServicePrincipal --role "$ROLE" --scope $SB_ID
done
az role assignment create --assignee-object-id $FUNC_PID \
  --assignee-principal-type ServicePrincipal --role "Key Vault Secrets User" --scope $KV_ID

az functionapp config appsettings set -g $RG -n $FUNC --settings \
  "ServiceBusConnection__fullyQualifiedNamespace=$SB.servicebus.windows.net" \
  "EXTERNAL_API_KEY=@Microsoft.KeyVault(SecretUri=https://$KV.vault.azure.net/secrets/ExternalApiKey/)"
```
Flex Consumption chưa có ở mọi region; nếu lỗi, kiểm tra `az functionapp list-flexconsumption-locations` hoặc đổi region. Với Flex, identity có thể cần cấu hình thêm cho storage của chính app (xem tài liệu), nhưng bước tạo ở trên đủ cho bài tập.
</details>

<details>
<summary>Bài 4</summary>

```bash
az cognitiveservices account create -n $AOAI -g $RG -l $LOC \
  --kind OpenAI --sku S0 --custom-domain $AOAI

az cognitiveservices account deployment create -n $AOAI -g $RG \
  --deployment-name chat \
  --model-name gpt-4o-mini --model-version "2024-07-18" --model-format OpenAI \
  --sku-name Standard --sku-capacity 10

AOAI_ID=$(az cognitiveservices account show -n $AOAI -g $RG --query id -o tsv)
az role assignment create --assignee-object-id $FUNC_PID \
  --assignee-principal-type ServicePrincipal \
  --role "Cognitive Services OpenAI User" --scope $AOAI_ID
```
Phiên bản model/quota phụ thuộc region và subscription; đổi nếu lỗi.
</details>

<details>
<summary>Bài 5</summary>

```bash
az extension add --name application-insights --upgrade

az monitor log-analytics workspace create -g $RG -n law-ai-$SUFFIX -l $LOC
WS_ID=$(az monitor log-analytics workspace show -g $RG -n law-ai-$SUFFIX --query id -o tsv)

az monitor app-insights component create --app $AI -g $RG -l $LOC \
  --workspace $WS_ID --kind web

CONN=$(az monitor app-insights component show --app $AI -g $RG --query connectionString -o tsv)
az functionapp config appsettings set -g $RG -n $FUNC \
  --settings "APPLICATIONINSIGHTS_CONNECTION_STRING=$CONN"
```
</details>

<details>
<summary>Bài 6</summary>

```bash
ST_ID=$(az storage account show -n $ST -g $RG --query id -o tsv)
QUEUE_ID=$(az servicebus queue show -g $RG --namespace-name $SB -n ai-requests --query id -o tsv)

az eventgrid system-topic create -g $RG -n st-blob-$SUFFIX -l $LOC \
  --source $ST_ID --topic-type Microsoft.Storage.StorageAccounts

az eventgrid system-topic event-subscription create -g $RG \
  --system-topic-name st-blob-$SUFFIX -n blob-to-queue \
  --endpoint-type servicebusqueue --endpoint $QUEUE_ID \
  --included-event-types Microsoft.Storage.BlobCreated
```
Cần provider `Microsoft.EventGrid` đã đăng ký: `az provider register --namespace Microsoft.EventGrid`. Event Grid gửi vào Service Bus bằng quyền của hệ thống; nếu bị từ chối thì cấu hình delivery bằng managed identity của system topic và gán role `Azure Service Bus Data Sender`.
</details>

<details>
<summary>Bài 7</summary>

```bash
az apim create -n $APIM -g $RG -l $LOC \
  --publisher-email you@example.com --publisher-name "AI Lab" \
  --sku-name BasicV2 --enable-managed-identity true

APIM_PID=$(az apim show -n $APIM -g $RG --query identity.principalId -o tsv)
az role assignment create --assignee-object-id $APIM_PID \
  --assignee-principal-type ServicePrincipal \
  --role "Cognitive Services OpenAI User" --scope $AOAI_ID

AOAI_ENDPOINT=$(az cognitiveservices account show -n $AOAI -g $RG --query properties.endpoint -o tsv)

az apim api create -g $RG --service-name $APIM --api-id aoai \
  --display-name "Azure OpenAI" --path openai \
  --service-url "${AOAI_ENDPOINT}openai" --protocols https \
  --subscription-required true

az apim product create -g $RG --service-name $APIM --product-id ai-product \
  --product-name "AI Product" --subscription-required true --state published
az apim product api add -g $RG --service-name $APIM --product-id ai-product --api-id aoai
```
Thay `you@example.com` bằng email của bạn. Việc tạo APIM có thể mất từ vài phút (v2) đến 30–45 phút (Developer/Premium). Nếu CLI của bạn không có `BasicV2`, dùng `Developer`. Các policy `azure-openai-*` / `llm-*` chỉ có ở một số tier; kiểm tra tài liệu. Ví dụ import cần thêm operation (`/deployments/{id}/chat/completions`) để gọi thật.
</details>

<details>
<summary>Bài 8</summary>

```bash
az servicebus queue show -g $RG --namespace-name $SB -n ai-requests \
  --query "{active:countDetails.activeMessageCount, deadLetter:countDetails.deadLetterMessageCount}"
```
</details>

<details>
<summary>Bài 9</summary>

```bash
cat > policy.json <<'EOF'
{
  "properties": {
    "format": "rawxml",
    "value": "<policies><inbound><base /><authentication-managed-identity resource=\"https://cognitiveservices.azure.com\" /><azure-openai-token-limit counter-key=\"@(context.Subscription.Id)\" tokens-per-minute=\"5000\" estimate-prompt-tokens=\"false\" remaining-tokens-variable-name=\"remainingTokens\" /><azure-openai-emit-token-metric namespace=\"AzureOpenAI\"><dimension name=\"Subscription ID\" /></azure-openai-emit-token-metric></inbound><backend><base /></backend><outbound><base /></outbound><on-error><base /></on-error></policies>"
  }
}
EOF

az rest --method put \
  --url "https://management.azure.com/subscriptions/$SUB/resourceGroups/$RG/providers/Microsoft.ApiManagement/service/$APIM/apis/aoai/policies/policy?api-version=2022-08-01" \
  --body @policy.json
```
`azure-openai-emit-token-metric` cần APIM đã kết nối Application Insights (logger) và bật diagnostic. Với API nói chung dùng `llm-token-limit` / `llm-emit-token-metric`.
</details>

<details>
<summary>Bài 10</summary>

```bash
API=2024-05-01     # kiểm tra api-version có hỗ trợ backend pool/circuit breaker

for N in 1 2; do
cat > backend$N.json <<EOF
{
  "properties": {
    "url": "https://$AOAI-$N.openai.azure.com/openai",
    "protocol": "http",
    "circuitBreaker": {
      "rules": [{
        "name": "breaker-$N",
        "failureCondition": {
          "count": 3,
          "interval": "PT1M",
          "statusCodeRanges": [
            { "min": 429, "max": 429 },
            { "min": 500, "max": 599 }
          ]
        },
        "tripDuration": "PT1M",
        "acceptRetryAfter": true
      }]
    }
  }
}
EOF
az rest --method put \
  --url "https://management.azure.com/subscriptions/$SUB/resourceGroups/$RG/providers/Microsoft.ApiManagement/service/$APIM/backends/aoai-$N?api-version=$API" \
  --body @backend$N.json
done

cat > pool.json <<EOF
{
  "properties": {
    "type": "Pool",
    "pool": {
      "services": [
        { "id": "/subscriptions/$SUB/resourceGroups/$RG/providers/Microsoft.ApiManagement/service/$APIM/backends/aoai-1", "priority": 1, "weight": 1 },
        { "id": "/subscriptions/$SUB/resourceGroups/$RG/providers/Microsoft.ApiManagement/service/$APIM/backends/aoai-2", "priority": 2, "weight": 1 }
      ]
    }
  }
}
EOF
az rest --method put \
  --url "https://management.azure.com/subscriptions/$SUB/resourceGroups/$RG/providers/Microsoft.ApiManagement/service/$APIM/backends/aoai-pool?api-version=$API" \
  --body @pool.json
```
Sau đó trong policy dùng `<set-backend-service backend-id="aoai-pool" />` ở phần inbound. Endpoint `$AOAI-1/-2` ở đây là giả định; thay bằng hai resource Azure OpenAI thật (ví dụ khác region). Cấu trúc JSON có thể thay đổi theo api-version.
</details>

<details>
<summary>Bài 11</summary>

```bash
az network vnet create -g $RG -n vnet-ai -l $LOC \
  --address-prefixes 10.10.0.0/16 \
  --subnet-name snet-pe --subnet-prefixes 10.10.1.0/24

az cognitiveservices account update -n $AOAI -g $RG --public-network-access Disabled

az network private-endpoint create -g $RG -n pe-aoai -l $LOC \
  --vnet-name vnet-ai --subnet snet-pe \
  --private-connection-resource-id $AOAI_ID \
  --group-id account --connection-name aoai-conn

az network private-dns zone create -g $RG -n privatelink.openai.azure.com
az network private-dns link vnet create -g $RG -n link-ai \
  --zone-name privatelink.openai.azure.com --virtual-network vnet-ai --registration-enabled false
az network private-endpoint dns-zone-group create -g $RG --endpoint-name pe-aoai \
  -n default --private-dns-zone privatelink.openai.azure.com --zone-name openai
```
Sau khi tắt public access, APIM/Function phải truy cập qua VNet (VNet integration hoặc APIM chế độ VNet); nếu không, lời gọi sẽ thất bại.
</details>

<details>
<summary>Bài 12</summary>

```bash
#!/usr/bin/env bash
set -euo pipefail

RG=rg-ai-backend-lab
LOC=southeastasia
SUFFIX=$RANDOM
SB=sbai$SUFFIX
KV=kvai$SUFFIX
ST=stfunc$SUFFIX
FUNC=func-ai-$SUFFIX
AOAI=aoai-backend$SUFFIX
AI=appi-ai-$SUFFIX

az group create -n "$RG" -l "$LOC" -o none

az servicebus namespace create -g "$RG" -n "$SB" -l "$LOC" --sku Standard -o none
az servicebus queue create -g "$RG" --namespace-name "$SB" -n ai-requests \
  --max-delivery-count 5 --lock-duration PT1M \
  --enable-dead-lettering-on-message-expiration true -o none

az keyvault create -n "$KV" -g "$RG" -l "$LOC" --enable-rbac-authorization true -o none
ME=$(az ad signed-in-user show --query id -o tsv)
az role assignment create --assignee "$ME" --role "Key Vault Secrets Officer" \
  --scope "$(az keyvault show -n "$KV" --query id -o tsv)" -o none
sleep 30
az keyvault secret set --vault-name "$KV" -n ExternalApiKey --value "demo-key-123" -o none

az storage account create -n "$ST" -g "$RG" -l "$LOC" --sku Standard_LRS -o none
az functionapp create -g "$RG" -n "$FUNC" --storage-account "$ST" \
  --flexconsumption-location "$LOC" --runtime python --runtime-version 3.11 -o none
az functionapp identity assign -g "$RG" -n "$FUNC" -o none
FUNC_PID=$(az functionapp identity show -g "$RG" -n "$FUNC" --query principalId -o tsv)

SB_ID=$(az servicebus namespace show -g "$RG" -n "$SB" --query id -o tsv)
KV_ID=$(az keyvault show -n "$KV" --query id -o tsv)
for ROLE in "Azure Service Bus Data Sender" "Azure Service Bus Data Receiver"; do
  az role assignment create --assignee-object-id "$FUNC_PID" \
    --assignee-principal-type ServicePrincipal --role "$ROLE" --scope "$SB_ID" -o none
done
az role assignment create --assignee-object-id "$FUNC_PID" \
  --assignee-principal-type ServicePrincipal --role "Key Vault Secrets User" --scope "$KV_ID" -o none

az cognitiveservices account create -n "$AOAI" -g "$RG" -l "$LOC" \
  --kind OpenAI --sku S0 --custom-domain "$AOAI" -o none
az cognitiveservices account deployment create -n "$AOAI" -g "$RG" \
  --deployment-name chat --model-name gpt-4o-mini --model-version "2024-07-18" \
  --model-format OpenAI --sku-name Standard --sku-capacity 10 -o none
az role assignment create --assignee-object-id "$FUNC_PID" \
  --assignee-principal-type ServicePrincipal --role "Cognitive Services OpenAI User" \
  --scope "$(az cognitiveservices account show -n "$AOAI" -g "$RG" --query id -o tsv)" -o none

az monitor log-analytics workspace create -g "$RG" -n "law-ai-$SUFFIX" -l "$LOC" -o none
az monitor app-insights component create --app "$AI" -g "$RG" -l "$LOC" \
  --workspace "$(az monitor log-analytics workspace show -g "$RG" -n "law-ai-$SUFFIX" --query id -o tsv)" -o none

az functionapp config appsettings set -g "$RG" -n "$FUNC" --settings \
  "ServiceBusConnection__fullyQualifiedNamespace=$SB.servicebus.windows.net" \
  "EXTERNAL_API_KEY=@Microsoft.KeyVault(SecretUri=https://$KV.vault.azure.net/secrets/ExternalApiKey/)" \
  "APPLICATIONINSIGHTS_CONNECTION_STRING=$(az monitor app-insights component show --app "$AI" -g "$RG" --query connectionString -o tsv)" -o none

echo "RG=$RG  SB=$SB  KV=$KV  FUNC=$FUNC  AOAI=$AOAI  AI=$AI"
echo "Dọn dẹp khi xong: az group delete -n $RG --yes --no-wait"
```
</details>

<details>
<summary>Bài 13</summary>

```bash
az group delete -n $RG --yes --no-wait
```
Key Vault và Azure OpenAI bị xoá mềm (soft-delete); muốn dùng lại tên thì purge: `az keyvault purge -n $KV` và `az cognitiveservices account purge`. APIM cũng có soft-delete: `az apim deletedservice purge`.
</details>
