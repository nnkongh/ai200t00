# Bài tập viết code `az` – Develop AI Solutions with Azure Database for PostgreSQL

> Tự viết lệnh `az` cho từng bài (Bash), chạy thử trên subscription lab. Lời giải mẫu ở cuối file, làm trước rồi mới xem.
> **Bài 1–8: cơ bản. Bài 9–13: nâng cao.**
> `az postgres flexible-server` quản lý **control plane** (server, firewall, parameter, Entra admin). Phần SQL có thể chạy bằng `az postgres flexible-server execute` (extension `rdbms-connect`, tự cài khi dùng lần đầu) hoặc `psql`.

Gợi ý biến:

```bash
RG=rg-pg-ai-lab
LOC=southeastasia
PG=pgai$RANDOM                  # tên duy nhất toàn cầu, chữ thường
ADMIN=pgadmin
PASS='<mật-khẩu-mạnh-của-bạn>'   # không commit mật khẩu vào git
DB=aidb
AOAI=aoai-pg-lab$RANDOM
MYIP=$(curl -s https://api.ipify.org)
```

---

## Bài 0 – Chuẩn bị
Tạo resource group.

## Bài 1 – Tạo flexible server
Tạo server PostgreSQL 16, tier `GeneralPurpose`, SKU `Standard_D2ds_v5`, storage 32 GB, mở truy cập từ IP của bạn.

## Bài 2 – Firewall
Thêm một firewall rule riêng tên `allow-my-ip` cho IP của bạn (nếu chưa có), rồi liệt kê các rule.

## Bài 3 – Allowlist extension
Cho phép `vector` và `azure_ai` qua server parameter `azure.extensions`, rồi đọc lại giá trị.

## Bài 4 – Database
Tạo database `aidb`.

## Bài 5 – Bật pgvector và tạo bảng
Dùng `az postgres flexible-server execute` để:
1. `CREATE EXTENSION vector;`
2. Tạo bảng `documents(id, content, embedding vector(1536))`.

## Bài 6 – Azure OpenAI
1. Tạo resource Azure OpenAI.
2. Deploy `text-embedding-3-small` với tên deployment `embed`.
3. In ra endpoint của resource.

## Bài 7 – Cấu hình `azure_ai`
Dùng `execute` để `CREATE EXTENSION azure_ai;`, đặt `azure_openai.endpoint` và `azure_openai.subscription_key`, rồi tạo thử embedding cho một câu và in số chiều.

## Bài 8 – Thêm embedding cho dữ liệu mẫu
Insert 3 dòng vào `documents` trong đó `embedding` được tạo bởi `azure_openai.create_embeddings`, rồi viết truy vấn lấy 2 dòng gần nhất với câu hỏi bằng cosine distance.

---

## Bài 9 – (Nâng cao) Index HNSW
Tạo HNSW index cho cột `embedding` dùng cosine (`m = 16`, `ef_construction = 64`).
Sau đó chạy `EXPLAIN` để kiểm tra index được dùng.

## Bài 10 – (Nâng cao) Tối ưu tham số server để build index
Dùng `az postgres flexible-server parameter set` để tăng `maintenance_work_mem` và `max_parallel_maintenance_workers`. Đọc lại giá trị.

## Bài 11 – (Nâng cao) Hybrid search
Thêm cột `tsv tsvector` (generated từ `content`), index GIN, rồi viết truy vấn hybrid dùng Reciprocal Rank Fusion (k = 60) kết hợp vector và full-text.

## Bài 12 – (Nâng cao) Entra ID
1. Đặt Entra admin cho server là user đăng nhập hiện tại.
2. Lấy access token để dùng làm mật khẩu.
3. Kết nối bằng `psql` với token đó.

## Bài 13 – (Nâng cao) Độ sẵn sàng cao và giám sát
1. Bật high availability zone-redundant (hoặc same-zone nếu region không hỗ trợ).
2. Xem metric `cpu_percent` và `storage_percent` của server trong 1 giờ gần nhất.

## Bài 14 – (Nâng cao) Script triển khai end-to-end
Viết `deploy.sh` (có `set -euo pipefail`) gộp Bài 0, 1, 3, 4, 5, 6 theo thứ tự, không in mật khẩu ra màn hình, và nhắc lệnh dọn dẹp ở cuối.

## Bài 15 – Dọn dẹp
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
az postgres flexible-server create -g $RG -n $PG -l $LOC \
  --version 16 --tier GeneralPurpose --sku-name Standard_D2ds_v5 \
  --storage-size 32 \
  --admin-user $ADMIN --admin-password "$PASS" \
  --public-access $MYIP
```
Một số subscription bị hạn chế SKU ở một số region; nếu lỗi thì đổi region hoặc SKU (ví dụ `Standard_B2s` với `--tier Burstable` cho lab, nhớ kiểm tra extension có hỗ trợ).
</details>

<details>
<summary>Bài 2</summary>

```bash
az postgres flexible-server firewall-rule create -g $RG -n $PG \
  --rule-name allow-my-ip --start-ip-address $MYIP --end-ip-address $MYIP

az postgres flexible-server firewall-rule list -g $RG -n $PG -o table
```
Nếu rule tạo ở Bài 1 trùng IP, lệnh trên vẫn tạo thêm rule tên khác hoặc cập nhật; kiểm tra bằng `list`.
</details>

<details>
<summary>Bài 3</summary>

```bash
az postgres flexible-server parameter set -g $RG --server-name $PG \
  --name azure.extensions --value "vector,azure_ai"

az postgres flexible-server parameter show -g $RG --server-name $PG \
  --name azure.extensions --query value -o tsv
```
Nếu sau này dùng thêm extension khác (ví dụ `pg_diskann`), phải thêm vào cùng giá trị, ngăn cách bằng dấu phẩy. Lệnh `set` ghi đè toàn bộ giá trị.
</details>

<details>
<summary>Bài 4</summary>

```bash
az postgres flexible-server db create -g $RG --server-name $PG --database-name $DB
```
</details>

<details>
<summary>Bài 5</summary>

```bash
az postgres flexible-server execute -n $PG -u $ADMIN -p "$PASS" -d $DB \
  --querytext "CREATE EXTENSION IF NOT EXISTS vector;"

az postgres flexible-server execute -n $PG -u $ADMIN -p "$PASS" -d $DB \
  --querytext "CREATE TABLE IF NOT EXISTS documents (
     id bigserial PRIMARY KEY,
     content text NOT NULL,
     embedding vector(1536));"
```
</details>

<details>
<summary>Bài 6</summary>

```bash
az cognitiveservices account create -n $AOAI -g $RG -l $LOC \
  --kind OpenAI --sku S0 --custom-domain $AOAI

az cognitiveservices account deployment create -n $AOAI -g $RG \
  --deployment-name embed \
  --model-name text-embedding-3-small --model-version "1" --model-format OpenAI \
  --sku-name Standard --sku-capacity 10

az cognitiveservices account show -n $AOAI -g $RG --query properties.endpoint -o tsv
```
Model/region phụ thuộc quota; nếu lỗi thì đổi region.
</details>

<details>
<summary>Bài 7</summary>

```bash
AOAI_ENDPOINT=$(az cognitiveservices account show -n $AOAI -g $RG --query properties.endpoint -o tsv)
AOAI_KEY=$(az cognitiveservices account keys list -n $AOAI -g $RG --query key1 -o tsv)

q() { az postgres flexible-server execute -n $PG -u $ADMIN -p "$PASS" -d $DB --querytext "$1"; }

q "CREATE EXTENSION IF NOT EXISTS azure_ai;"
q "SELECT azure_ai.set_setting('azure_openai.endpoint', '$AOAI_ENDPOINT');"
q "SELECT azure_ai.set_setting('azure_openai.subscription_key', '$AOAI_KEY');"
q "SELECT vector_dims(azure_openai.create_embeddings('embed', 'xin chào')::vector);"
```
Kết quả mong đợi: `1536`. Dùng key chỉ cho lab; sản xuất nên ưu tiên managed identity. Tuỳ phiên bản `azure_ai`, kiểu trả về của `create_embeddings` là `real[]`, nên cần ép sang `vector`.
</details>

<details>
<summary>Bài 8</summary>

```bash
q "INSERT INTO documents (content, embedding) VALUES
   ('Azure Container Apps chạy container không cần quản lý cụm', azure_openai.create_embeddings('embed', 'Azure Container Apps chạy container không cần quản lý cụm')::vector),
   ('AKS là dịch vụ Kubernetes được quản lý trên Azure', azure_openai.create_embeddings('embed', 'AKS là dịch vụ Kubernetes được quản lý trên Azure')::vector),
   ('Cosmos DB là cơ sở dữ liệu NoSQL phân tán toàn cầu', azure_openai.create_embeddings('embed', 'Cosmos DB là cơ sở dữ liệu NoSQL phân tán toàn cầu')::vector);"

q "SELECT id, content, 1 - (embedding <=> azure_openai.create_embeddings('embed', 'Kubernetes trên Azure là gì?')::vector) AS similarity
   FROM documents
   ORDER BY embedding <=> azure_openai.create_embeddings('embed', 'Kubernetes trên Azure là gì?')::vector
   LIMIT 2;"
```
</details>

<details>
<summary>Bài 9</summary>

```bash
q "CREATE INDEX IF NOT EXISTS documents_embedding_hnsw
   ON documents USING hnsw (embedding vector_cosine_ops)
   WITH (m = 16, ef_construction = 64);"

q "SET enable_seqscan = off;
   EXPLAIN SELECT id FROM documents
   ORDER BY embedding <=> (SELECT embedding FROM documents WHERE id = 1) LIMIT 5;"
```
Với bảng rất ít dòng, planner có thể chọn Seq Scan dù có index; `enable_seqscan = off` chỉ để kiểm tra, không dùng ở sản xuất. Lưu ý mỗi lần `execute` có thể dùng một session riêng, nên `SET` và `EXPLAIN` được gộp trong cùng một chuỗi.
</details>

<details>
<summary>Bài 10</summary>

```bash
az postgres flexible-server parameter set -g $RG --server-name $PG \
  --name maintenance_work_mem --value 524288        # đơn vị KB (512 MB)

az postgres flexible-server parameter set -g $RG --server-name $PG \
  --name max_parallel_maintenance_workers --value 4

az postgres flexible-server parameter show -g $RG --server-name $PG \
  --name maintenance_work_mem --query value -o tsv
```
Giá trị phải phù hợp RAM của SKU; đặt quá cao có thể gây thiếu bộ nhớ khi nhiều session cùng build.
</details>

<details>
<summary>Bài 11</summary>

```bash
q "ALTER TABLE documents
   ADD COLUMN IF NOT EXISTS tsv tsvector
   GENERATED ALWAYS AS (to_tsvector('simple', content)) STORED;"
q "CREATE INDEX IF NOT EXISTS documents_tsv_gin ON documents USING gin (tsv);"

q "WITH qv AS (SELECT azure_openai.create_embeddings('embed', 'Kubernetes Azure')::vector AS v),
vec AS (
  SELECT id, ROW_NUMBER() OVER (ORDER BY embedding <=> (SELECT v FROM qv)) AS rnk
  FROM documents ORDER BY embedding <=> (SELECT v FROM qv) LIMIT 20
),
fts AS (
  SELECT id, ROW_NUMBER() OVER (ORDER BY ts_rank(tsv, plainto_tsquery('simple','Kubernetes Azure')) DESC) AS rnk
  FROM documents WHERE tsv @@ plainto_tsquery('simple','Kubernetes Azure') LIMIT 20
)
SELECT d.id, d.content,
       COALESCE(1.0/(60+vec.rnk),0) + COALESCE(1.0/(60+fts.rnk),0) AS rrf_score
FROM documents d
LEFT JOIN vec ON vec.id = d.id
LEFT JOIN fts ON fts.id = d.id
WHERE vec.id IS NOT NULL OR fts.id IS NOT NULL
ORDER BY rrf_score DESC
LIMIT 5;"
```
Cấu hình `'simple'` dùng cho lab vì không có từ điển tiếng Việt; với tiếng Anh dùng `'english'`.
</details>

<details>
<summary>Bài 12</summary>

```bash
ME_UPN=$(az ad signed-in-user show --query userPrincipalName -o tsv)
ME_ID=$(az ad signed-in-user show --query id -o tsv)

# Bật Entra auth (nếu server chưa bật) và đặt admin
az postgres flexible-server update -g $RG -n $PG --microsoft-entra-auth Enabled
az postgres flexible-server microsoft-entra-admin create -g $RG -s $PG \
  --display-name "$ME_UPN" --object-id $ME_ID --type User

TOKEN=$(az account get-access-token --resource-type oss-rdbms --query accessToken -o tsv)
PGPASSWORD=$TOKEN psql "host=$PG.postgres.database.azure.com port=5432 dbname=$DB user=$ME_UPN sslmode=require"
```
Token hết hạn sau khoảng 1 giờ nên mỗi kết nối mới nên lấy token mới. Nếu `update --microsoft-entra-auth` không được hỗ trợ ở phiên bản CLI của bạn, bật trong portal tại mục Authentication.
</details>

<details>
<summary>Bài 13</summary>

```bash
az postgres flexible-server update -g $RG -n $PG \
  --high-availability ZoneRedundant --standby-zone 2
# Region không có availability zone: dùng --high-availability SameZone

PG_ID=$(az postgres flexible-server show -g $RG -n $PG --query id -o tsv)
az monitor metrics list --resource $PG_ID \
  --metric cpu_percent storage_percent --aggregation Average \
  --interval PT5M --offset 1h -o table
```
HA tăng chi phí gần gấp đôi compute; chỉ bật khi cần thử nghiệm. HA không dùng được với tier Burstable.
</details>

<details>
<summary>Bài 14</summary>

```bash
#!/usr/bin/env bash
set -euo pipefail

RG=rg-pg-ai-lab
LOC=southeastasia
PG=pgai$RANDOM
ADMIN=pgadmin
DB=aidb
AOAI=aoai-pg-lab$RANDOM
MYIP=$(curl -s https://api.ipify.org)

read -r -s -p "Nhập mật khẩu admin PostgreSQL: " PASS; echo

az group create -n "$RG" -l "$LOC" -o none

az postgres flexible-server create -g "$RG" -n "$PG" -l "$LOC" \
  --version 16 --tier GeneralPurpose --sku-name Standard_D2ds_v5 --storage-size 32 \
  --admin-user "$ADMIN" --admin-password "$PASS" --public-access "$MYIP" -o none

az postgres flexible-server parameter set -g "$RG" --server-name "$PG" \
  --name azure.extensions --value "vector,azure_ai" -o none

az postgres flexible-server db create -g "$RG" --server-name "$PG" --database-name "$DB" -o none

az postgres flexible-server execute -n "$PG" -u "$ADMIN" -p "$PASS" -d "$DB" \
  --querytext "CREATE EXTENSION IF NOT EXISTS vector; CREATE TABLE IF NOT EXISTS documents (id bigserial PRIMARY KEY, content text NOT NULL, embedding vector(1536));"

az cognitiveservices account create -n "$AOAI" -g "$RG" -l "$LOC" \
  --kind OpenAI --sku S0 --custom-domain "$AOAI" -o none
az cognitiveservices account deployment create -n "$AOAI" -g "$RG" \
  --deployment-name embed --model-name text-embedding-3-small \
  --model-version "1" --model-format OpenAI \
  --sku-name Standard --sku-capacity 10 -o none

echo "Server: $PG.postgres.database.azure.com"
echo "Dọn dẹp khi xong: az group delete -n $RG --yes --no-wait"
```
</details>

<details>
<summary>Bài 15</summary>

```bash
az group delete -n $RG --yes --no-wait
```
Azure OpenAI bị xoá mềm; muốn tạo lại cùng tên thì chạy `az cognitiveservices account purge`.
</details>
