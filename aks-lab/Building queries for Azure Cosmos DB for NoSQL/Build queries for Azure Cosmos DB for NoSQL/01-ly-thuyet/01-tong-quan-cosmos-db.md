# Bài 1 – Tổng quan Azure Cosmos DB for NoSQL

> Nguồn: `file.txt` (Discover Azure Cosmos DB for NoSQL)
> Mục tiêu: hiểu cách dữ liệu được tổ chức và **tính tiền** → để chọn partition key và throughput đúng.

---

## 1. Phân cấp tài nguyên (Resource hierarchy)

```
Azure Subscription
└── Cosmos DB Account        ← 1 endpoint DNS, cấu hình consistency, region, network
    └── Database             ← namespace logic, có thể chia sẻ throughput
        └── Container        ← đơn vị scale, BẮT BUỘC có partition key
            └── Item         ← 1 document JSON
```

| Cấp | Vai trò | Ghi nhớ |
|---|---|---|
| **Account** | Đơn vị quản lý cao nhất | Endpoint `https://<account-name>.documents.azure.com:443/`. Cấu hình: **consistency mặc định**, **region replicate**, **network access**. Có thể tạo nhiều account để tách prod / staging / dev. |
| **Database** | Nhóm các container liên quan | Mặc định tối đa **500 database + container** trong 1 account. Có thể cấp **throughput dùng chung**. |
| **Container** | Chứa các item JSON, đơn vị scale | **Schema-free**: các item trong cùng container có thể khác cấu trúc (hợp với AI: nhiều loại event, nhiều loại document). |
| **Item** | Document JSON | Có thuộc tính do bạn định nghĩa + thuộc tính hệ thống (`_rid`, `_etag`...). |

**Ví dụ AI app:** 1 database `aiapp` gồm các container `users`, `products`, `inferenceResults`.

---

## 2. Partition key – quyết định quan trọng nhất

Cosmos DB dùng giá trị partition key để:
1. **Định tuyến** request đến đúng physical partition.
2. **Phân bố** dữ liệu và throughput đều trên hạ tầng.

### Tiêu chí partition key tốt

| ✅ Nên | ❌ Tránh |
|---|---|
| Có mặt trong **mọi** document | Ít giá trị (low cardinality), ví dụ boolean `isActive` → chỉ 2 partition |
| **Nhiều giá trị khác nhau** (high cardinality) | Phân bố lệch (skewed) → 1 partition gánh hết |
| Phân bố đều cả storage lẫn traffic | Theo thời gian (ngày) → ngày hôm nay thành **hot partition** |
| Khớp với kiểu query hay dùng nhất | |

**Ví dụ:**
- Dữ liệu theo user → `/userId` (dữ liệu 1 user nằm chung, nhiều user thì trải đều).
- Catalog sản phẩm → `/categoryId` (nếu các category có số lượng sản phẩm tương đương).
- RAG document chunks → `/documentId` hoặc `/tenantId`.

> **Hot partition** = 1 partition nhận quá nhiều request/dữ liệu → bị **throttle (HTTP 429)** dù tổng RU vẫn còn dư.

### Tạo container với partition key

```csharp
using Microsoft.Azure.Cosmos;

Database database = client.GetDatabase("productcatalog");

Container container = await database.CreateContainerIfNotExistsAsync(
    id: "products",
    partitionKeyPath: "/categoryId",   // path tới thuộc tính JSON
    throughput: 400);
```

- `path` có thể là thuộc tính lồng: `/metadata/region`.
- ⚠️ **Không thể đổi partition key** sau khi tạo container. Muốn đổi → tạo container mới và chuyển dữ liệu.

---

## 3. Throughput – Request Units per second (RU/s)

**RU** = đơn vị gộp CPU + memory + IOPS. Mọi thao tác (read, write, query, stored procedure) đều tốn RU.

### Cấp throughput ở đâu?

| Cấp | Đặc điểm | Dùng khi |
|---|---|---|
| **Database (shared)** | Các container chia nhau RU. Tối thiểu 400 RU/s, chia cho tối đa **25 container** | Nhiều container, tải thay đổi, muốn tiết kiệm |
| **Container (dedicated)** | RU dành riêng cho 1 container. Tối thiểu 400 RU/s | Workload quan trọng, cần hiệu năng ổn định |

### Chế độ throughput

| Chế độ | Cách hoạt động | Phù hợp |
|---|---|---|
| **Manual** | Số RU/s cố định do bạn đặt | Tải ổn định, dự đoán được |
| **Autoscale** | Tự scale từ **10% → 100%** của max RU/s. Max tối thiểu **1.000 RU/s** (tức chạy 100 → 1.000) | Tải AI khó đoán, có spike |
| **Serverless** | Không đặt RU/s, trả theo RU dùng thực tế | Dev/test, tải thấp, thỉnh thoảng mới chạy |

```csharp
// Autoscale max 4000 → chạy trong khoảng 400–4000 RU/s
await database.CreateContainerIfNotExistsAsync(
    new ContainerProperties("products", "/categoryId"),
    ThroughputProperties.CreateAutoscaleThroughput(4000));
```

---

## 4. Item và thuộc tính hệ thống

- Mỗi item **bắt buộc** có `id`. Bạn phải tự đặt — **SDK không tự sinh**.
- **`id` + partition key** = định danh duy nhất trong container. (Hai item có thể cùng `id` nếu khác partition key!)
- Nên đặt `id` có nghĩa: `user-12345`, `product-abc` → dễ debug, dễ point read.

| Thuộc tính | Ý nghĩa |
|---|---|
| `_rid` | ID tài nguyên do hệ thống sinh, dùng nội bộ |
| `_self` | URI định danh tài nguyên |
| `_etag` | **Entity tag**, đổi mỗi lần item thay đổi → dùng cho **optimistic concurrency** |
| `_ts` | Unix timestamp (giây) lần sửa cuối |
| `_attachments` | Đường dẫn attachment (tính năng cũ) |

### Optimistic concurrency với `_etag`
1. Đọc item → lấy `_etag`.
2. Update kèm điều kiện "chỉ ghi nếu etag vẫn như cũ".
3. Nếu có process khác đã sửa trước → lỗi **412 Precondition Failed** → không bị mất dữ liệu (lost update).

(Code chi tiết ở Bài 2.)

---

## 5. Chi phí RU và tối ưu

| Thao tác | RU (xấp xỉ) |
|---|---|
| Point read 1 KB (theo `id` + PK) | **~1 RU** — rẻ nhất |
| Write 1 KB | **~5–10 RU** |
| Query lọc đơn giản | ~3–5 RU |
| Query quét hàng nghìn item | hàng trăm RU |

### 5 yếu tố ảnh hưởng RU
1. **Kích thước item** – càng lớn càng tốn.
2. **Indexing policy** – index nhiều → **write tốn hơn**, nhưng **query rẻ hơn**.
3. **Consistency level** – càng mạnh (Strong, Bounded Staleness) càng tốn.
4. **Độ phức tạp query** – nhiều filter, sort, aggregate.
5. **Cross-partition query** – đắt hơn single-partition.

### Theo dõi RU
- Header **`x-ms-request-charge`** trong mọi response.
- Dashboard: **Azure Monitor**, **Cosmos DB Insights**.

---

## ⚠️ Bẫy đề thi

| Câu hỏi kiểu | Đáp án |
|---|---|
| Đổi partition key của container đang chạy? | Không được → tạo container mới, migrate dữ liệu |
| Partition key `isActive` / `country` (5 giá trị) / `orderDate`? | Đều là lựa chọn xấu |
| Autoscale max 4.000 thì tối thiểu là? | 400 RU/s (10%) |
| Autoscale max nhỏ nhất? | 1.000 RU/s |
| Database shared throughput chia cho tối đa bao nhiêu container? | 25 |
| Cách đọc rẻ nhất? | Point read (`id` + partition key) |
| Chống lost update khi nhiều process cùng sửa? | `_etag` + `IfMatchEtag` |
| Item có cần `id` không, SDK có tự sinh không? | Bắt buộc, **không** tự sinh |

## ✅ Tự kiểm tra
- [ ] Vẽ lại được sơ đồ phân cấp và nói cấu hình gì nằm ở account.
- [ ] Cho 1 bài toán, chọn và giải thích được partition key.
- [ ] Phân biệt manual / autoscale / serverless, database-level / container-level.
- [ ] Kể được 5 yếu tố ảnh hưởng RU.
