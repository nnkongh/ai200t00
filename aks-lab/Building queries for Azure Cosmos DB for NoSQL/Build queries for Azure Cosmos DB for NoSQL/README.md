# Azure Cosmos DB for NoSQL – Lộ trình học (AI-200)

> Phần này chiếm **25–30% điểm thi**. Học theo đúng thứ tự dưới đây, xong mỗi bước thì tự check checklist.

## Cấu trúc thư mục

```
azure-cosmos-db-query/
├── README.md                      ← bạn đang ở đây (lộ trình + cheat sheet)
├── 01-ly-thuyet/
│   ├── 01-tong-quan-cosmos-db.md  ← account / database / container / item, partition key, RU   (từ file.txt)
│   ├── 02-sdk-dotnet.md           ← kết nối, auth, CRUD, etag, response header                 (từ file2.txt)
│   └── 03-query-nosql.md          ← SELECT, WHERE, tham số, partition, phân trang, aggregate    (từ file3.txt)
├── 02-lab/
│   ├── lab-01-rag-document-store.md   ← baitap.txt – bài 1
│   ├── lab-02-semantic-search.md      ← baitap.txt – bài 2
│   ├── lab-03-vector-index.md         ← baitap.txt – bài 3
│   ├── bai-tu-luyen.md                ← baitapluyenthem.txt (có gợi ý + đáp án)
│   └── CosmosLab/                     ← project C# của Lab 1 + dữ liệu mẫu
├── 03-nang-cao/
│   └── advanced.md                ← học SAU khi xong 01 + 02
├── 04-quiz/
│   └── quiz.md                    ← 40 câu, có đáp án + giải thích
└── (file gốc: file.txt, file2.txt, file3.txt, baitap.txt, baitapluyenthem.txt – giữ nguyên)
```

## Lộ trình

| Bước | Nội dung | Thời gian gợi ý | Xong khi... |
|---|---|---|---|
| 1 | `01-ly-thuyet/01` | 30 phút | Giải thích được partition key tốt/xấu, RU là gì |
| 2 | `01-ly-thuyet/02` | 45 phút | Viết được CRUD + optimistic concurrency không cần nhìn |
| 3 | `01-ly-thuyet/03` | 45 phút | Viết được query có tham số, phân trang, aggregate, JOIN |
| 4 | `02-lab/lab-01` | 1–2 giờ | Có container RAG chạy được |
| 5 | `02-lab/lab-02` | 1–2 giờ | Search vector + lọc metadata + change feed |
| 6 | `02-lab/lab-03` | 1 giờ | So sánh được flat / quantizedFlat / diskANN |
| 7 | `02-lab/bai-tu-luyen` | 2–3 giờ | Có bảng RU của chính bạn |
| 8 | `03-nang-cao/advanced` | 1–2 giờ | Hiểu consistency, indexing, hybrid search |
| 9 | `04-quiz/quiz` | 45 phút | Đúng ≥ 85% |

## Cheat sheet 1 trang (ôn trước giờ thi)

**Phân cấp:** Account → Database → Container → Item. Endpoint: `https://<account>.documents.azure.com:443/`

**Partition key**
- Có trong mọi item, **nhiều giá trị khác nhau** (high cardinality), phân bố đều, khớp với kiểu query hay dùng.
- **Không đổi được** sau khi tạo container → muốn đổi phải tạo container mới + copy dữ liệu.
- Xấu: boolean (`isActive`), ít giá trị, ngày tháng (hot partition).
- `id` + partition key = định danh duy nhất của item. `id` do bạn tự tạo, SDK không tự sinh.

**Throughput (RU/s)**
- Manual: tối thiểu 400 RU/s (container hoặc database dùng chung).
- Database shared throughput: chia cho tối đa 25 container.
- Autoscale: chạy từ **10% → 100%** của max; max tối thiểu **1.000 RU/s** (tức 100–1.000).
- Serverless: trả theo RU dùng thực tế, không cấu hình RU/s.

**Chi phí RU (nhớ số)**
- Point read 1 KB ≈ **1 RU** (rẻ nhất). Write 1 KB ≈ **5–10 RU**.
- Cross-partition query > single-partition query.
- Xem RU: header `x-ms-request-charge`. Hỗ trợ: `x-ms-activity-id`.

**SDK (.NET `Microsoft.Azure.Cosmos`)** – mọi lỗi là `CosmosException`, xem `ex.StatusCode`
| Method | Khi nào | Lỗi nếu |
|---|---|---|
| `CreateItemAsync` | Chắc chắn là item mới | Đã tồn tại → **409** `Conflict` |
| `UpsertItemAsync` | Không quan tâm có chưa | – |
| `ReplaceItemAsync` | Item phải tồn tại, hỗ trợ `IfMatchEtag` | Không có → 404; etag lệch → **412** `PreconditionFailed` |
| `ReadItemAsync` | Biết `id` + PK | Không có → **404** `NotFound` |
| `DeleteItemAsync` | Cần `id` + PK | Không có → 404 |
| `GetItemQueryIterator` | Lọc nhiều item | – |

- `CosmosClient` = **singleton**, tạo 1 lần lúc khởi động app.
- `GetDatabase()` / `GetContainer()` **không gọi mạng**, không kiểm tra tồn tại.
- Production: **Microsoft Entra ID + `DefaultAzureCredential`** + role `Cosmos DB Built-in Data Reader/Contributor`.

**Query**
- Luôn dùng **tham số** `@name` (chống injection + cache query plan).
- Có partition key → `QueryRequestOptions.PartitionKey` hoặc có trong `WHERE`. Không có → .NET tự chạy cross-partition (Python phải bật `enable_cross_partition_query=True`).
- `SELECT VALUE` → trả giá trị trần, không bọc object.
- Mảng: `ARRAY_CONTAINS(...)` hoặc `JOIN f IN p.features`.
- Phân trang: `MaxItemCount` + `ReadNextAsync()` + `ContinuationToken`.

**Vector**
- `VectorDistance(c.embedding, @vec)` + **luôn có `TOP N`** + `ORDER BY VectorDistance(...)`.
- Index: `flat` (≤ 505 chiều, kết quả chính xác 100%), `quantizedFlat`, `diskANN` (≤ 4.096 chiều, cần ~1.000+ vector).
- Loại path embedding khỏi index thường: `excludedPaths: "/embedding/*"`.

**Change feed:** mặc định (latest version) **không ghi nhận delete** → dùng soft delete + TTL. Handler tự update item → coi chừng **vòng lặp vô hạn**.
