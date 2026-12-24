# Nâng cao – Cosmos DB for NoSQL cho ứng dụng AI

> ⚠️ Chỉ học file này **sau khi** đã xong `01-ly-thuyet` và `02-lab`.
> Đây là các chủ đề đề thi hay dùng để phân loại: indexing, consistency, vector/hybrid search, change feed, thiết kế partition, xử lý lỗi.

Mục lục
1. Indexing policy chi tiết
2. Consistency levels
3. Vector search chuyên sâu
4. Full-text search & hybrid search
5. Change feed chuyên sâu
6. Hierarchical partition key & thiết kế multi-tenant
7. Transactional batch, patch, bulk
8. TTL
9. Throttling (429) & retry
10. Global distribution
11. Chẩn đoán query: query metrics, index metrics
12. Bảng "tình huống → đáp án"

---

## 1. Indexing policy chi tiết

Mặc định Cosmos **index mọi thuộc tính** (`/*`) → query linh hoạt, nhưng **mỗi lần ghi phải cập nhật index** → tốn RU.

```json
{
  "indexingMode": "consistent",
  "automatic": true,
  "includedPaths": [ { "path": "/*" } ],
  "excludedPaths": [
    { "path": "/embedding/*" },
    { "path": "/rawText/?" },
    { "path": "/\"_etag\"/?" }
  ],
  "compositeIndexes": [
    [ { "path": "/tenantId", "order": "ascending" },
      { "path": "/createdAt", "order": "descending" } ]
  ],
  "vectorIndexes": [ { "path": "/embedding", "type": "diskANN" } ]
}
```

| Thành phần | Ý nghĩa |
|---|---|
| `indexingMode` | `consistent` (index cập nhật đồng bộ khi ghi) hoặc `none` (không index – chỉ dùng như key-value store, query sẽ rất đắt) |
| Path `/?` | Chỉ giá trị scalar tại path đó (vd `/name/?`) |
| Path `/*` | Mọi thứ bên dưới path (vd `/metadata/*`) |
| `includedPaths` / `excludedPaths` | Path cụ thể hơn thắng. Hai chiến lược: **include tất cả, exclude vài cái lớn** (phổ biến) hoặc **exclude `/*`, include vài path cần lọc** (ghi nhiều, query ít) |
| `compositeIndexes` | Cần cho `ORDER BY` nhiều field; giúp query **filter + ORDER BY** rẻ hơn |
| `vectorIndexes` | Index cho `VectorDistance` |
| `fullTextIndexes` | Index cho full-text search |

**Quy tắc composite index:**
- `ORDER BY a ASC, b DESC` cần composite `(a ASC, b DESC)` **hoặc** đảo ngược toàn bộ `(a DESC, b ASC)`.
- Thứ tự field phải khớp.
- Query `WHERE a = @x ORDER BY b` → composite `(a, b)` giúp giảm RU.

**Thay đổi indexing policy** trên container có sẵn → **reindex chạy nền** (online), dùng RU còn dư. Query trong lúc đó có thể chưa dùng được index mới đầy đủ.

> AI app: **luôn exclude path embedding** khỏi index thường. Mảng 1536 phần tử mà index range thì RU ghi tăng rất mạnh và vô ích.

---

## 2. Consistency levels

Cấu hình **mặc định ở cấp account**; client có thể **hạ xuống yếu hơn** cho từng request/client (không nâng lên mạnh hơn mặc định được).

| Mức | Đọc thấy gì | Chi phí đọc | Dùng khi |
|---|---|---|---|
| **Strong** | Luôn bản commit mới nhất | ~2× RU | Tài chính, tồn kho |
| **Bounded Staleness** | Trễ tối đa K version / T giây, đúng thứ tự | ~2× RU | Multi-region cần gần-strong |
| **Session** *(mặc định)* | Read-your-own-writes trong session | 1× | **Hầu hết app**, chat history, giỏ hàng |
| **Consistent Prefix** | Đúng thứ tự, có thể trễ | 1× | Feed, timeline |
| **Eventual** | Có thể sai thứ tự, cuối cùng sẽ hội tụ | 1× (thấp nhất) | Đếm like/view |

- Session dựa vào **session token**: SDK tự quản lý trong cùng client. Nếu request đi qua **nhiều instance app** (vd load balancer), phải truyền session token giữa các instance để vẫn "đọc được cái mình vừa ghi".
- Strong **không** dùng được với account **multi-region write**.

---

## 3. Vector search chuyên sâu

### 3.1. Vector embedding policy
```json
{ "vectorEmbeddings": [ {
    "path": "/embedding",
    "dataType": "float32",          // float32 (mặc định) | float16 | int8 | uint8
    "distanceFunction": "cosine",   // cosine | dotproduct | euclidean
    "dimensions": 1536
} ] }
```
- Một container có thể có **nhiều vector path** (vd `/titleEmbedding`, `/contentEmbedding`).
- Account phải bật capability **`EnableNoSQLVectorSearch`**.
- Policy khai báo lúc tạo container.

### 3.2. Hàm `VectorDistance`
```sql
VectorDistance(<vector_path>, <query_vector>, [bruteForce], [{options}])
```
- `bruteForce = true` → bỏ qua index, quét chính xác (để so sánh/kiểm thử).
- options: `{"distanceFunction": "...", "dataType": "...", "searchListSizeMultiplier": N}` → ghi đè cấu hình, hoặc chỉnh độ chính xác diskANN lúc query.

### 3.3. Mẫu query chuẩn
```sql
SELECT TOP @k c.id, c.content, VectorDistance(c.embedding, @q) AS score
FROM c
WHERE c.tenantId = @tenant AND c.metadata.lang = "vi"
ORDER BY VectorDistance(c.embedding, @q)
```
Checklist:
- [x] `TOP N`
- [x] Không `SELECT *` (tránh trả mảng embedding)
- [x] Filter metadata trong `WHERE` (pre-filter)
- [x] Partition key trong filter nếu có thể
- [x] Field filter được index thường

### 3.4. Lọc theo ngưỡng điểm
```sql
SELECT TOP 10 c.id, VectorDistance(c.embedding, @q) AS score
FROM c
WHERE VectorDistance(c.embedding, @q) > 0.8      -- cosine: lớn hơn = giống hơn
ORDER BY VectorDistance(c.embedding, @q)
```

### 3.5. Chọn loại index (tóm tắt)
| Tình huống | Chọn |
|---|---|
| ≤ 505 chiều, ít dữ liệu, cần chính xác 100% | `flat` |
| Dữ liệu vừa (tới ~50.000 vector/partition), muốn rẻ, recall cao | `quantizedFlat` |
| Dữ liệu lớn, latency thấp, RU thấp | `diskANN` |

### 3.6. Mẫu dữ liệu cho RAG
- **1 chunk = 1 item** (item tối đa **2 MB**; embedding 1536 float ≈ 6–20 KB JSON).
- Lưu `documentId`, `chunkIndex`, `content`, `metadata`, `embedding`, `embeddingModel` (để biết khi nào cần embed lại nếu đổi model).
- Lịch sử chat: container riêng, PK `/userId` hoặc `/sessionId`, dùng **TTL** để tự xoá.
- **Semantic cache**: lưu cặp (câu hỏi embedding → câu trả lời); câu hỏi mới có `VectorDistance > ngưỡng` thì trả cache, khỏi gọi LLM.

---

## 4. Full-text search & hybrid search

Vector search giỏi **ý nghĩa**, kém **từ khoá chính xác** (mã sản phẩm, tên riêng). Hybrid = kết hợp cả hai.

Bật capability `EnableNoSQLFullTextSearch`, khai báo **full-text policy** + **full-text index**:
```json
// full_text_policy
{ "defaultLanguage": "en-US",
  "fullTextPaths": [ { "path": "/content", "language": "en-US" } ] }

// indexing_policy
"fullTextIndexes": [ { "path": "/content" } ]
```

| Hàm | Dùng ở | Ý nghĩa |
|---|---|---|
| `FullTextContains(c.content, "cosmos")` | WHERE | Chứa từ (đã tách từ, stemming) |
| `FullTextContainsAll(c.content, "a", "b")` | WHERE | Chứa tất cả |
| `FullTextContainsAny(c.content, "a", "b")` | WHERE | Chứa bất kỳ |
| `FullTextScore(c.content, "a", "b")` | ORDER BY RANK | Điểm BM25 |
| `RRF(score1, score2)` | ORDER BY RANK | **Reciprocal Rank Fusion** – gộp nhiều bảng xếp hạng |

```sql
-- Xếp hạng theo BM25
SELECT TOP 10 c.id, c.content FROM c
ORDER BY RANK FullTextScore(c.content, "partition", "key")

-- HYBRID: vector + full-text, gộp bằng RRF
SELECT TOP 10 c.id, c.content FROM c
ORDER BY RANK RRF(VectorDistance(c.embedding, @q),
                  FullTextScore(c.content, "partition", "key"))
```
> Nhớ: `FullTextScore` và `RRF` chỉ dùng trong **`ORDER BY RANK`**, không đặt trong `WHERE`/SELECT như hàm thường.

---

## 5. Change feed chuyên sâu

| Đặc điểm | Chi tiết |
|---|---|
| Ghi nhận | **Insert + update**. Mặc định (*latest version mode*) **không có delete**, và nếu sửa nhiều lần nhanh có thể chỉ thấy bản mới nhất |
| *All versions and deletes mode* | Có delete + mọi version; yêu cầu **continuous backup**, chỉ đọc lại được trong khoảng retention |
| Thứ tự | Đảm bảo trong **từng logical partition** |
| Bắt đầu từ | Beginning / Now / thời điểm cụ thể / continuation token |
| Tiêu thụ | **Azure Functions trigger** (dễ nhất), **Change Feed Processor** (.NET/Java), **pull model** (tự đọc, .NET dùng `GetChangeFeedIterator`) |
| Lease container | Lưu tiến độ (checkpoint) + chia partition cho nhiều worker cùng xử lý |
| Tốn RU | Đọc change feed tiêu RU của container theo dõi; lease container tốn RU riêng |

**Các pattern AI hay ra đề**
1. **Tự sinh embedding** khi document đổi → nhớ chặn vòng lặp (so hash content / ghi sang container khác).
2. **Đồng bộ sang hệ thống khác** (Azure AI Search, cache, data lake).
3. **Materialized view**: cùng dữ liệu nhưng ghi sang container khác với **partition key khác** để phục vụ kiểu query khác (thay cho cross-partition query đắt).
4. **Event sourcing / audit**.

**Xử lý delete** (chế độ mặc định): soft delete (`isDeleted: true`) + TTL.

---

## 6. Hierarchical partition key & multi-tenant

Partition key nhiều cấp (tối đa **3 cấp**), ví dụ `tenantId → userId → sessionId`.

```csharp
Container container = await db.CreateContainerIfNotExistsAsync(
    new ContainerProperties("chat", new List<string> { "/tenantId", "/userId", "/sessionId" }));

PartitionKey fullKey = new PartitionKeyBuilder().Add("contoso").Add("u1").Add("s1").Build();
await container.ReadItemAsync<dynamic>("msg-1", fullKey);

// Query theo tiền tố (chỉ tenant) → vẫn chỉ chạm các partition của tenant đó
PartitionKey tenantOnly = new PartitionKeyBuilder().Add("contoso").Build();
using FeedIterator<dynamic> it = container.GetItemQueryIterator<dynamic>(
    new QueryDefinition("SELECT * FROM c WHERE c.tenantId = @t").WithParameter("@t", "contoso"),
    requestOptions: new QueryRequestOptions { PartitionKey = tenantOnly });
```

Giải quyết:
- Giới hạn **20 GB mỗi logical partition** (tenant lớn vượt 20 GB vẫn được, vì key đầy đủ là tổ hợp nhiều cấp).
- Tenant lớn không thành hot partition.
- Vẫn query hiệu quả theo **tiền tố** (tenant).

**Các mô hình multi-tenant**

| Mô hình | Cách ly | Chi phí | Dùng khi |
|---|---|---|---|
| PK = tenantId (chung container) | Thấp | Rẻ nhất | Nhiều tenant nhỏ |
| Container / tenant | Trung bình | Trung bình | Tenant cần indexing/throughput riêng |
| Account / tenant | Cao nhất | Đắt nhất | Yêu cầu compliance, key riêng, region riêng |

---

## 7. Transactional batch, patch, bulk

| Tính năng | Đặc điểm |
|---|---|
| **Transactional batch** | Nhiều thao tác **ACID**, tất cả thành công hoặc tất cả rollback. Chỉ trong **cùng 1 logical partition**, tối đa **100 thao tác**, 2 MB |
| **Patch** | Sửa từng field (`add`, `set`, `replace`, `remove`, `incr`, `move`), không cần đọc–sửa–ghi cả document; có thể kèm điều kiện (filter predicate) |
| **Stored procedure / trigger** | JavaScript chạy server-side, transaction trong 1 partition (cách cũ) |
| **Bulk** | Ghi khối lượng lớn tối ưu throughput (không transaction) |

```csharp
TransactionalBatch batch = container.CreateTransactionalBatch(new PartitionKey("c1"))
    .CreateItem(new { id = "order-1", customerId = "c1", total = 100 })
    .UpsertItem(new { id = "c1-summary", customerId = "c1", orderCount = 1 })
    .PatchItem("c1-profile", [PatchOperation.Increment("/points", 10)]);

using TransactionalBatchResponse response = await batch.ExecuteAsync();
if (!response.IsSuccessStatusCode)       // batch lỗi KHÔNG ném exception → phải tự kiểm tra
    Console.WriteLine($"Rollback toàn bộ: {response.StatusCode}");
```

---

## 8. Time to Live (TTL)

| Cấu hình container `defaultTtl` | Kết quả |
|---|---|
| Không đặt | Không bao giờ hết hạn (item có `ttl` cũng bị bỏ qua) |
| `-1` | Bật TTL nhưng mặc định không hết hạn; item tự đặt `ttl` thì có hiệu lực |
| `n` (giây) | Item hết hạn sau n giây kể từ `_ts`; item có thể ghi đè bằng `ttl` riêng |

- Xoá do TTL chạy nền, **dùng RU dư**, không tính RU cho request của bạn.
- Dùng cho: lịch sử chat, cache inference, session, dữ liệu tạm.

```csharp
await db.CreateContainerIfNotExistsAsync(
    new ContainerProperties("cache", "/key") { DefaultTimeToLive = 3600 });
```

---

## 9. Throttling (HTTP 429) & retry

- Vượt RU/s đã cấp (tổng, hoặc của **1 physical partition**) → **429 Too Many Requests**, header `x-ms-retry-after-ms`.
- SDK **tự retry** (mặc định vài lần). Hết retry mới ném lỗi ra app.

**Nguyên nhân & cách xử lý**
| Nguyên nhân | Xử lý |
|---|---|
| Tải vượt RU tổng | Tăng RU / dùng **autoscale** |
| **Hot partition** (tổng RU còn dư nhưng vẫn 429) | Đổi partition key (tạo container mới), hierarchical PK |
| Query tốn RU | Index, partition key, projection, TOP |
| Ghi tốn RU | Exclude path không cần index |

> Thỉnh thoảng có vài % 429 là **bình thường** (đang dùng tối đa RU). Đáng lo khi tỉ lệ cao kéo dài.

---

## 10. Global distribution

- Thêm region đọc → giảm latency cho user ở xa, tăng availability.
- **Multi-region write** → ghi ở mọi region; cần chính sách giải quyết xung đột (mặc định **Last Writer Wins** theo `_ts`, hoặc custom).
- **Service-managed failover** / **manual failover**.
- SDK: đặt **preferred regions** để đọc từ region gần nhất.
```csharp
var client = new CosmosClient(endpoint, new DefaultAzureCredential(), new CosmosClientOptions
{
    ApplicationPreferredRegions = new List<string> { "Southeast Asia", "East US" }
});
```

---

## 11. Chẩn đoán query

```csharp
using FeedIterator<dynamic> it = container.GetItemQueryIterator<dynamic>(
    query, requestOptions: new QueryRequestOptions { PopulateIndexMetrics = true });
while (it.HasMoreResults)
{
    FeedResponse<dynamic> page = await it.ReadNextAsync();
    ServerSideMetrics? m = page.Diagnostics.GetQueryMetrics()?.CumulativeMetrics;
    Console.WriteLine($"Đọc {m?.RetrievedDocumentCount}, trả về {m?.OutputDocumentCount}, {m?.TotalTime}");
    Console.WriteLine(page.IndexMetrics);   // index nào được dùng, index nào NÊN thêm
}
```
Dấu hiệu query cần tối ưu: **số document được đọc (retrieved) >> số trả về** → filter không dùng được index.

Công cụ khác: **Azure Monitor / Cosmos DB Insights**, **Diagnostic settings** gửi log `DataPlaneRequests`, `QueryRuntimeStatistics` vào Log Analytics để tìm query tốn RU nhất.

---

## 12. Bảng "tình huống → đáp án" (ôn thi)

| Tình huống | Đáp án |
|---|---|
| Embedding làm RU ghi cao | Exclude `/embedding/*` khỏi index thường |
| `ORDER BY` 2 field báo lỗi | Thêm **composite index** |
| Vector search tốn RU | Thêm vector index + `TOP N` + filter PK |
| Embedding 3072 chiều, dữ liệu lớn | `diskANN` (flat tối đa 505) |
| Cần tìm cả theo nghĩa lẫn mã sản phẩm chính xác | **Hybrid search**: `RRF(VectorDistance, FullTextScore)` |
| Tự embed lại khi document đổi | **Change feed** (Azure Functions trigger) + chặn vòng lặp |
| Cần biết khi item bị xoá | Soft delete + TTL, hoặc *all versions and deletes mode* |
| Chat history tự xoá sau 30 ngày | **TTL** |
| User phải thấy ngay tin nhắn vừa gửi, rẻ nhất | **Session** consistency |
| Tenant lớn vượt 20 GB | **Hierarchical partition key** |
| Ghi order + cập nhật summary, phải cùng thành công | **Transactional batch** (cùng PK) |
| Tăng counter không cần đọc document | **Patch** `incr` |
| 429 dù tổng RU còn dư | **Hot partition** → xem lại partition key |
| Tải thất thường, có spike | **Autoscale** |
| Dev/test, chạy thi thoảng | **Serverless** |
| Không lưu secret trong code | **Managed Identity** + `DefaultAzureCredential` + RBAC data plane |
| Query cùng dữ liệu theo 2 kiểu PK khác nhau | Change feed → **materialized view** sang container khác |
| Giảm chi phí gọi LLM cho câu hỏi lặp lại | **Semantic cache** bằng vector search |
