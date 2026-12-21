# Bài tập viết code `az` – Enhance AI Solutions with Azure Managed Redis

> Tự viết lệnh `az` cho từng bài (Bash), chạy thử trên subscription lab. Lời giải mẫu ở cuối file, làm trước rồi mới xem.
> **Bài 1–8: cơ bản. Bài 9–13: nâng cao.**
> Azure Managed Redis dùng nhóm lệnh `az redisenterprise` (cùng resource provider `Microsoft.Cache/redisEnterprise`). Đây là dịch vụ mới, tên tham số có thể khác theo phiên bản CLI. **Luôn chạy `az redisenterprise create -h` để xác nhận tham số trước khi làm.**
> `az` chỉ quản lý control plane. Phần dữ liệu (`FT.CREATE`, `FT.SEARCH`, `SET`…) làm bằng `redis-cli` hoặc SDK.

Gợi ý biến:

```bash
RG=rg-redis-ai-lab
LOC=southeastasia          # chọn region có hỗ trợ Azure Managed Redis
REDIS=redisai$RANDOM       # tên duy nhất trong region
AOAI=aoai-redis$RANDOM
SUB=$(az account show --query id -o tsv)
```

---

## Bài 0 – Chuẩn bị
1. Đăng ký provider `Microsoft.Cache`.
2. Tạo resource group.

## Bài 1 – Tạo Azure Managed Redis
Tạo instance SKU `Balanced_B0` với:
- Module `RediSearch` (và `RedisJSON`),
- Clustering policy `EnterpriseCluster`,
- Eviction policy `NoEviction`.

## Bài 2 – Thông tin kết nối
In ra hostname, port, trạng thái và SKU. Lấy access key chính.

## Bài 3 – Kiểm tra kết nối
Dùng `redis-cli` kết nối TLS tới cổng 10000 và gửi `PING`.

## Bài 4 – Azure OpenAI cho embedding
Tạo Azure OpenAI và deploy `text-embedding-3-small` tên `embed`.

## Bài 5 – Tạo vector index (data plane)
Dùng `redis-cli` chạy `FT.CREATE` cho index `idx:docs` trên Hash có prefix `doc:` với:
- `content` (TEXT), `tenant` (TAG),
- `embedding` VECTOR HNSW, FLOAT32, 1536 chiều, COSINE.

## Bài 6 – Giám sát
Dùng `az monitor metrics list` xem `usedmemorypercentage` và `serverLoad` của instance trong 1 giờ gần nhất.

## Bài 7 – Scale
Đổi SKU của instance sang `Balanced_B1` (nếu CLI hỗ trợ trực tiếp) và đọc lại SKU.

## Bài 8 – Thêm dữ liệu đơn giản và TTL (data plane)
Với `redis-cli`: tạo key phiên `session:u1` có TTL 300 giây, kiểm tra `TTL`; tạo bộ đếm rate-limit bằng `INCR` + `EXPIRE`.

---

## Bài 9 – (Nâng cao) Truy vấn hybrid vector + filter (data plane)
Viết lệnh `FT.SEARCH` tìm 3 tài liệu gần nhất nhưng chỉ trong tenant `acme`. (Dùng placeholder cho blob vector.)

## Bài 10 – (Nâng cao) Private endpoint
Tạo VNet/subnet, rồi private endpoint tới instance Redis (group-id `redisEnterprise`) và private DNS zone `privatelink.redis.azure.net`, gắn DNS zone group.

## Bài 11 – (Nâng cao) Xác thực Entra ID, tắt access key
1. Gán quyền data access cho identity của bạn (tuỳ phiên bản: `az redisenterprise database access-policy-assignment` hoặc qua portal/`az rest`).
2. Tắt xác thực bằng access key.
3. Lấy token Entra để kết nối.

## Bài 12 – (Nâng cao) Active geo-replication
Tạo instance thứ hai ở region khác (cùng SKU, `EnterpriseCluster`, `NoEviction`) và liên kết hai database thành nhóm geo-replication.

## Bài 13 – (Nâng cao) Script end-to-end
Viết `deploy.sh` (`set -euo pipefail`) gộp Bài 0, 1, 2, 4, in ra host/port, không in key ra màn hình, nhắc dọn dẹp ở cuối.

## Bài 14 – Dọn dẹp
Xoá toàn bộ tài nguyên lab.

---
---

## Lời giải mẫu

<details>
<summary>Bài 0</summary>

```bash
az provider register --namespace Microsoft.Cache
az group create -n $RG -l $LOC
```
</details>

<details>
<summary>Bài 1</summary>

```bash
az redisenterprise create --cluster-name $REDIS -g $RG -l $LOC \
  --sku Balanced_B0 \
  --clustering-policy EnterpriseCluster \
  --eviction-policy NoEviction \
  --modules name=RediSearch name=RedisJSON
```
Nếu `--cluster-name` hoặc cú pháp `--modules` báo lỗi, xem `az redisenterprise create -h` (một số phiên bản dùng `--name/-n`). Việc tạo mất vài phút đến hơn chục phút. Module phải khai báo ngay lúc tạo.
</details>

<details>
<summary>Bài 2</summary>

```bash
az redisenterprise show --cluster-name $REDIS -g $RG \
  --query "{host:hostName, state:resourceState, sku:sku.name}" -o table

az redisenterprise database show --cluster-name $REDIS -g $RG \
  --query "{port:port, tls:clientProtocol, eviction:evictionPolicy, clustering:clusteringPolicy}"

KEY=$(az redisenterprise database list-keys --cluster-name $REDIS -g $RG \
  --query primaryKey -o tsv)
```
Database mặc định tên `default`. Không `echo` biến `$KEY` ra log chung.
</details>

<details>
<summary>Bài 3</summary>

```bash
HOST=$(az redisenterprise show --cluster-name $REDIS -g $RG --query hostName -o tsv)
redis-cli -h $HOST -p 10000 --tls -a "$KEY" PING
```
Kết quả mong đợi: `PONG`. Cần `redis-cli` bản có hỗ trợ TLS (6.0+). Nếu bị chặn, kiểm tra firewall/public network access.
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
</details>

<details>
<summary>Bài 5</summary>

```bash
redis-cli -h $HOST -p 10000 --tls -a "$KEY" \
  FT.CREATE idx:docs ON HASH PREFIX 1 doc: SCHEMA \
    content TEXT \
    tenant TAG \
    embedding VECTOR HNSW 6 TYPE FLOAT32 DIM 1536 DISTANCE_METRIC COSINE

redis-cli -h $HOST -p 10000 --tls -a "$KEY" FT.INFO idx:docs
```
`6` là số token tham số theo sau (TYPE, DIM, DISTANCE_METRIC mỗi cái là một cặp). Muốn tinh chỉnh HNSW thêm `M`, `EF_CONSTRUCTION`, `EF_RUNTIME` và tăng số đếm tham số tương ứng.
</details>

<details>
<summary>Bài 6</summary>

```bash
REDIS_ID=$(az redisenterprise show --cluster-name $REDIS -g $RG --query id -o tsv)

az monitor metrics list --resource $REDIS_ID \
  --metric usedmemorypercentage serverLoad \
  --aggregation Maximum --interval PT5M --offset 1h -o table
```
Tên metric có thể khác theo phiên bản; xem danh sách bằng `az monitor metrics list-definitions --resource $REDIS_ID -o table`.
</details>

<details>
<summary>Bài 7</summary>

```bash
az redisenterprise update --cluster-name $REDIS -g $RG --sku Balanced_B1
az redisenterprise show --cluster-name $REDIS -g $RG --query sku
```
Nếu CLI chưa hỗ trợ `update --sku`, đổi trong portal (Scale). Scale có thể gây gián đoạn ngắn; lab không ảnh hưởng.
</details>

<details>
<summary>Bài 8</summary>

```bash
R="redis-cli -h $HOST -p 10000 --tls -a $KEY"
$R SET session:u1 '{"history":[]}' EX 300
$R TTL session:u1

# rate limit 10 request / 60 giây cho user u1
$R INCR rl:u1
$R EXPIRE rl:u1 60 NX
```
`EXPIRE ... NX` chỉ đặt TTL nếu chưa có, để cửa sổ đếm không bị kéo dài mỗi lần.
</details>

<details>
<summary>Bài 9</summary>

```bash
# $VEC_BLOB là blob float32 1536 chiều (tạo bằng SDK); dưới đây chỉ minh hoạ cú pháp
redis-cli -h $HOST -p 10000 --tls -a "$KEY" \
  FT.SEARCH idx:docs "(@tenant:{acme})=>[KNN 3 @embedding \$vec AS score]" \
  PARAMS 2 vec "$VEC_BLOB" SORTBY score RETURN 2 content score DIALECT 2
```
Truyền blob nhị phân qua dòng lệnh Bash không thuận tiện; thực tế dùng `redis-py` (`np.array(...).astype(np.float32).tobytes()`).
</details>

<details>
<summary>Bài 10</summary>

```bash
az network vnet create -g $RG -n vnet-redis -l $LOC \
  --address-prefixes 10.20.0.0/16 --subnet-name snet-pe --subnet-prefixes 10.20.1.0/24

az network private-endpoint create -g $RG -n pe-redis -l $LOC \
  --vnet-name vnet-redis --subnet snet-pe \
  --private-connection-resource-id $REDIS_ID \
  --group-id redisEnterprise --connection-name redis-conn

az network private-dns zone create -g $RG -n privatelink.redis.azure.net
az network private-dns link vnet create -g $RG -n link-redis \
  --zone-name privatelink.redis.azure.net --virtual-network vnet-redis --registration-enabled false
az network private-endpoint dns-zone-group create -g $RG --endpoint-name pe-redis \
  -n default --private-dns-zone privatelink.redis.azure.net --zone-name redis
```
Sau khi có private endpoint, có thể tắt public network access ở instance (xem tham số `--public-network-access` trong `-h`).
</details>

<details>
<summary>Bài 11</summary>

```bash
ME=$(az ad signed-in-user show --query id -o tsv)

# Gán quyền dữ liệu (cú pháp phụ thuộc phiên bản; xem: az redisenterprise database -h)
# Ví dụ ý tưởng: gán access policy "default" cho object id của bạn

# Tắt access key (nếu CLI hỗ trợ)
az redisenterprise database update --cluster-name $REDIS -g $RG \
  --access-keys-authentication Disabled

# Token Entra dùng làm mật khẩu khi kết nối
TOKEN=$(az account get-access-token --resource https://redis.azure.com --query accessToken -o tsv)
redis-cli -h $HOST -p 10000 --tls --user $ME -a "$TOKEN" PING
```
Chưa chắc nhóm lệnh `access-policy-assignment` và tham số `--access-keys-authentication` có ở bản CLI của bạn. Nếu không có, thực hiện trong portal (Authentication) hoặc `az rest` với ARM API. Token Entra hết hạn sau khoảng 1 giờ nên client cần làm mới token.
</details>

<details>
<summary>Bài 12</summary>

```bash
LOC2=eastasia
REDIS2=${REDIS}b

az redisenterprise create --cluster-name $REDIS2 -g $RG -l $LOC2 \
  --sku Balanced_B0 --clustering-policy EnterpriseCluster --eviction-policy NoEviction \
  --modules name=RediSearch name=RedisJSON

DB1_ID=$(az redisenterprise database show --cluster-name $REDIS  -g $RG --query id -o tsv)
DB2_ID=$(az redisenterprise database show --cluster-name $REDIS2 -g $RG --query id -o tsv)

az redisenterprise database update --cluster-name $REDIS -g $RG \
  --group-nickname lab-group --linked-databases id=$DB1_ID id=$DB2_ID
```
Cú pháp liên kết cần đúng theo phiên bản CLI (xem `az redisenterprise database update -h`). Cả hai instance phải cùng SKU, cùng module, `EnterpriseCluster` và `NoEviction`. Geo-replication làm tăng chi phí gấp đôi trở lên.
</details>

<details>
<summary>Bài 13</summary>

```bash
#!/usr/bin/env bash
set -euo pipefail

RG=rg-redis-ai-lab
LOC=southeastasia
REDIS=redisai$RANDOM
AOAI=aoai-redis$RANDOM

az provider register --namespace Microsoft.Cache -o none
az group create -n "$RG" -l "$LOC" -o none

az redisenterprise create --cluster-name "$REDIS" -g "$RG" -l "$LOC" \
  --sku Balanced_B0 --clustering-policy EnterpriseCluster \
  --eviction-policy NoEviction --modules name=RediSearch name=RedisJSON -o none

HOST=$(az redisenterprise show --cluster-name "$REDIS" -g "$RG" --query hostName -o tsv)
PORT=$(az redisenterprise database show --cluster-name "$REDIS" -g "$RG" --query port -o tsv)

az cognitiveservices account create -n "$AOAI" -g "$RG" -l "$LOC" \
  --kind OpenAI --sku S0 --custom-domain "$AOAI" -o none
az cognitiveservices account deployment create -n "$AOAI" -g "$RG" \
  --deployment-name embed --model-name text-embedding-3-small \
  --model-version "1" --model-format OpenAI \
  --sku-name Standard --sku-capacity 10 -o none

echo "Redis: $HOST:$PORT (TLS)"
echo "Lấy key khi cần: az redisenterprise database list-keys --cluster-name $REDIS -g $RG --query primaryKey -o tsv"
echo "Dọn dẹp khi xong: az group delete -n $RG --yes --no-wait"
```
</details>

<details>
<summary>Bài 14</summary>

```bash
az group delete -n $RG --yes --no-wait
```
Azure OpenAI bị xoá mềm; muốn dùng lại cùng tên thì chạy `az cognitiveservices account purge`. Nếu đã tạo instance ở region thứ hai trong cùng resource group, nó cũng bị xoá cùng.
</details>
