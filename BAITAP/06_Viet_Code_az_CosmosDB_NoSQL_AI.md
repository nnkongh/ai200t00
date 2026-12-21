# Bài tập viết code `az` – Develop AI Solutions with Azure Cosmos DB for NoSQL

> Tự viết lệnh `az` cho từng bài (Bash), chạy thử trên subscription lab. Lời giải mẫu ở cuối file, làm trước rồi mới xem.
> **Bài 1–7: cơ bản. Bài 8–12: nâng cao.**
> Lưu ý: `az` quản lý **control plane** (account, database, container, RBAC). Thêm/truy vấn document (data plane) làm bằng SDK/Data Explorer, không có lệnh `az` cho việc này.

Gợi ý biến:

```bash
RG=rg-cosmos-ai-lab
LOC=southeastasia
COSMOS=cosmosai$RANDOM         # tên duy nhất toàn cầu, chữ thường
DB=aidb
CONTAINER=docs
AOAI=aoai-cosmos-lab$RANDOM
```

---

## Bài 0 – Chuẩn bị
Tạo resource group.

## Bài 1 – Account Cosmos DB bật vector search và full-text search
Tạo account kind NoSQL (`GlobalDocumentDB`), consistency `Session`, bật capability vector search và full-text search, 1 region.

## Bài 2 – Database và container
1. Tạo database `aidb`.
2. Tạo container `docs` với partition key `/tenantId`, throughput **400 RU/s**.

## Bài 3 – Autoscale và điều chỉnh throughput
1. Chuyển throughput của container sang autoscale với tối đa 4000 RU/s.
2. Đọc lại cấu hình throughput hiện tại.

## Bài 4 – Azure OpenAI cho embedding
1. Tạo resource Azure OpenAI.
2. Deploy model `text-embedding-3-small` với tên deployment `embed`.

## Bài 5 – RBAC bằng Entra ID
1. Lấy object id của user đang đăng nhập.
2. Gán role data plane `Cosmos DB Built-in Data Contributor` ở phạm vi toàn account.
3. Liệt kê role assignment.

## Bài 6 – Lấy endpoint/khoá
1. In ra document endpoint của account.
2. Liệt kê keys (chỉ để biết lệnh; sản xuất nên dùng Entra ID).

## Bài 7 – Giám sát RU
Dùng `az monitor metrics list` xem metric `NormalizedRUConsumption` (tối đa) và `TotalRequests` của account trong 1 giờ gần nhất, độ chi tiết 5 phút.

---

## Bài 8 – (Nâng cao) Container có vector embedding policy + vector index + full-text
`az cosmosdb sql container create` không phải lúc nào cũng có đủ tham số cho vector/full-text policy (tuỳ phiên bản CLI). Hãy tạo container `chunks` bằng `az rest` gọi ARM REST API với body JSON gồm:
- Partition key `/tenantId`.
- `vectorEmbeddingPolicy`: path `/embedding`, `float32`, 1536 chiều, `cosine`.
- Indexing policy: exclude `/embedding/*`, `vectorIndexes` kiểu `diskANN` cho `/embedding`.
- `fullTextPolicy` cho `/content` (en-US) và `fullTextIndexes` tương ứng.

## Bài 9 – (Nâng cao) Container cho semantic cache và chat history
Tạo container `cache` với partition key `/sessionId`, TTL mặc định 3600 giây (`--ttl`), throughput autoscale tối đa 1000 RU/s.

## Bài 10 – (Nâng cao) Chỉ cho phép Entra ID
1. Tắt xác thực bằng key (`disableLocalAuth`).
2. Xác nhận cấu hình bằng `--query`.

## Bài 11 – (Nâng cao) Độ bền và đa region
1. Thêm region thứ hai (ví dụ `eastasia`) với failover priority 1.
2. Chuyển account sang continuous backup (PITR).
3. Xem danh sách region đọc/ghi.

## Bài 12 – (Nâng cao) Tổng hợp: script triển khai từ đầu đến cuối
Viết một script Bash hoàn chỉnh `deploy.sh` (có `set -euo pipefail`) thực hiện Bài 0, 1, 2, 4, 5 theo thứ tự và in ra endpoint cuối cùng. Thêm trap hoặc hướng dẫn dọn dẹp ở cuối.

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
az cosmosdb create -n $COSMOS -g $RG --kind GlobalDocumentDB \
  --default-consistency-level Session \
  --locations regionName=$LOC failoverPriority=0 isZoneRedundant=False \
  --capabilities EnableNoSQLVectorSearch EnableNoSQLFullTextSearch
```
Tạo account mất vài phút. Nếu muốn rẻ cho lab, thêm `--capabilities EnableServerless` (serverless không đi cùng `--throughput` ở container, nên Bài 2–3 sẽ không áp dụng được).
</details>

<details>
<summary>Bài 2</summary>

```bash
az cosmosdb sql database create -a $COSMOS -g $RG -n $DB

az cosmosdb sql container create -a $COSMOS -g $RG -d $DB -n $CONTAINER \
  --partition-key-path "/tenantId" --throughput 400
```
</details>

<details>
<summary>Bài 3</summary>

```bash
az cosmosdb sql container throughput migrate -a $COSMOS -g $RG -d $DB -n $CONTAINER \
  --throughput-type autoscale

az cosmosdb sql container throughput update -a $COSMOS -g $RG -d $DB -n $CONTAINER \
  --max-throughput 4000

az cosmosdb sql container throughput show -a $COSMOS -g $RG -d $DB -n $CONTAINER
```
</details>

<details>
<summary>Bài 4</summary>

```bash
az cognitiveservices account create -n $AOAI -g $RG -l $LOC \
  --kind OpenAI --sku S0 --custom-domain $AOAI

az cognitiveservices account deployment create -n $AOAI -g $RG \
  --deployment-name embed \
  --model-name text-embedding-3-small --model-version "1" --model-format OpenAI \
  --sku-name Standard --sku-capacity 10
```
Model/region phải có sẵn quota ở subscription của bạn; nếu lỗi thì đổi region hoặc `--sku-name`.
</details>

<details>
<summary>Bài 5</summary>

```bash
ME=$(az ad signed-in-user show --query id -o tsv)

az cosmosdb sql role assignment create -a $COSMOS -g $RG \
  --role-definition-name "Cosmos DB Built-in Data Contributor" \
  --principal-id $ME --scope "/"

az cosmosdb sql role assignment list -a $COSMOS -g $RG -o table
```
</details>

<details>
<summary>Bài 6</summary>

```bash
az cosmosdb show -n $COSMOS -g $RG --query documentEndpoint -o tsv
az cosmosdb keys list -n $COSMOS -g $RG --type keys
```
</details>

<details>
<summary>Bài 7</summary>

```bash
COSMOS_ID=$(az cosmosdb show -n $COSMOS -g $RG --query id -o tsv)

az monitor metrics list --resource $COSMOS_ID \
  --metric NormalizedRUConsumption --aggregation Maximum \
  --interval PT5M --offset 1h -o table

az monitor metrics list --resource $COSMOS_ID \
  --metric TotalRequests --aggregation Count \
  --interval PT5M --offset 1h -o table
```
</details>

<details>
<summary>Bài 8</summary>

```bash
SUB=$(az account show --query id -o tsv)
API=2024-12-01-preview     # kiểm tra api-version mới nhất hỗ trợ vector/full-text trong tài liệu

cat > chunks.json <<'EOF'
{
  "properties": {
    "resource": {
      "id": "chunks",
      "partitionKey": { "paths": ["/tenantId"], "kind": "Hash" },
      "indexingPolicy": {
        "indexingMode": "consistent",
        "includedPaths": [ { "path": "/*" } ],
        "excludedPaths": [ { "path": "/embedding/*" }, { "path": "/\"_etag\"/?" } ],
        "vectorIndexes": [ { "path": "/embedding", "type": "diskANN" } ],
        "fullTextIndexes": [ { "path": "/content" } ]
      },
      "vectorEmbeddingPolicy": {
        "vectorEmbeddings": [
          { "path": "/embedding", "dataType": "float32",
            "distanceFunction": "cosine", "dimensions": 1536 }
        ]
      },
      "fullTextPolicy": {
        "defaultLanguage": "en-US",
        "fullTextPaths": [ { "path": "/content", "language": "en-US" } ]
      }
    },
    "options": { "throughput": 400 }
  }
}
EOF

az rest --method put \
  --url "https://management.azure.com/subscriptions/$SUB/resourceGroups/$RG/providers/Microsoft.DocumentDB/databaseAccounts/$COSMOS/sqlDatabases/$DB/containers/chunks?api-version=$API" \
  --body @chunks.json
```
Trên Windows PowerShell/Git Bash, nếu `@chunks.json` bị lỗi đường dẫn, dùng đường dẫn tuyệt đối. Tên trường của body có thể khác ở các api-version; đối chiếu với tài liệu ARM `Microsoft.DocumentDB/databaseAccounts/sqlDatabases/containers`. Vector index `diskANN` yêu cầu đủ số vector tối thiểu để build hiệu quả; ở lab nhỏ bạn có thể dùng `quantizedFlat`.
</details>

<details>
<summary>Bài 9</summary>

```bash
az cosmosdb sql container create -a $COSMOS -g $RG -d $DB -n cache \
  --partition-key-path "/sessionId" --ttl 3600 --max-throughput 1000
```
`--max-throughput` tạo container ở chế độ autoscale (tối đa 1000, tối thiểu 10% = 100 RU/s).
</details>

<details>
<summary>Bài 10</summary>

```bash
az resource update --ids $(az cosmosdb show -n $COSMOS -g $RG --query id -o tsv) \
  --set properties.disableLocalAuth=true

az cosmosdb show -n $COSMOS -g $RG --query disableLocalAuth
```
Sau khi tắt, mọi app phải dùng Entra ID (Bài 5). Data Explorer trên portal có thể cần đăng nhập bằng Entra ID thay vì key.
</details>

<details>
<summary>Bài 11</summary>

```bash
az cosmosdb update -n $COSMOS -g $RG \
  --locations regionName=$LOC failoverPriority=0 isZoneRedundant=False \
  --locations regionName=eastasia failoverPriority=1 isZoneRedundant=False

az cosmosdb update -n $COSMOS -g $RG --backup-policy-type Continuous

az cosmosdb show -n $COSMOS -g $RG \
  --query "{write:writeLocations[].locationName, read:readLocations[].locationName}"
```
Khi `update --locations`, phải liệt kê **đầy đủ** các region muốn giữ lại, nếu thiếu region nào thì region đó bị gỡ. Chuyển sang Continuous là một chiều (không quay lại Periodic).
</details>

<details>
<summary>Bài 12</summary>

```bash
#!/usr/bin/env bash
set -euo pipefail

RG=rg-cosmos-ai-lab
LOC=southeastasia
COSMOS=cosmosai$RANDOM
DB=aidb
CONTAINER=docs
AOAI=aoai-cosmos-lab$RANDOM

az group create -n "$RG" -l "$LOC" -o none

az cosmosdb create -n "$COSMOS" -g "$RG" --kind GlobalDocumentDB \
  --default-consistency-level Session \
  --locations regionName="$LOC" failoverPriority=0 isZoneRedundant=False \
  --capabilities EnableNoSQLVectorSearch EnableNoSQLFullTextSearch -o none

az cosmosdb sql database create -a "$COSMOS" -g "$RG" -n "$DB" -o none
az cosmosdb sql container create -a "$COSMOS" -g "$RG" -d "$DB" -n "$CONTAINER" \
  --partition-key-path "/tenantId" --throughput 400 -o none

az cognitiveservices account create -n "$AOAI" -g "$RG" -l "$LOC" \
  --kind OpenAI --sku S0 --custom-domain "$AOAI" -o none
az cognitiveservices account deployment create -n "$AOAI" -g "$RG" \
  --deployment-name embed --model-name text-embedding-3-small \
  --model-version "1" --model-format OpenAI \
  --sku-name Standard --sku-capacity 10 -o none

ME=$(az ad signed-in-user show --query id -o tsv)
az cosmosdb sql role assignment create -a "$COSMOS" -g "$RG" \
  --role-definition-name "Cosmos DB Built-in Data Contributor" \
  --principal-id "$ME" --scope "/" -o none

echo "Cosmos endpoint: $(az cosmosdb show -n "$COSMOS" -g "$RG" --query documentEndpoint -o tsv)"
echo "Dọn dẹp khi xong: az group delete -n $RG --yes --no-wait"
```
</details>

<details>
<summary>Bài 13</summary>

```bash
az group delete -n $RG --yes --no-wait
```
Azure OpenAI bị xoá mềm; nếu cần tạo lại cùng tên, purge resource: `az cognitiveservices account purge`.
</details>
