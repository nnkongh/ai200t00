# Bài tự luyện thêm

> Nguồn: `baitapluyenthem.txt`. Mỗi bài có: **Mục tiêu → Cách làm → Kết quả mong đợi → Đáp án (ẩn)**.
> Làm sau 3 lab. Ghi số RU **của chính bạn** vào bảng — nhớ số thật dễ hơn đọc lý thuyết.

Helper dùng chung:
```csharp
// Point read / ghi: RU nằm ngay trong response → response.RequestCharge
// Query: cộng dồn RU của từng trang
async Task<double> QueryRuAsync(Container container, QueryDefinition query, PartitionKey? partitionKey = null)
{
    double ru = 0;
    using FeedIterator<dynamic> it = container.GetItemQueryIterator<dynamic>(
        query, requestOptions: new QueryRequestOptions { PartitionKey = partitionKey });
    while (it.HasMoreResults)
        ru += (await it.ReadNextAsync()).RequestCharge;
    return ru;
}
```

---

## Bài 1 – Partition key: single vs cross-partition

**Mục tiêu:** thấy tận mắt partition key ảnh hưởng RU.

**Cách làm**
1. Tạo 2 container: `orders_by_customer` (PK `/customerId`) và `orders_by_status` (PK `/status`).
2. Nạp cùng 2.000 đơn hàng: 200 khách, 3 trạng thái (`new`, `paid`, `shipped`).
3. Chạy cùng query `SELECT * FROM c WHERE c.customerId = @cid` trên cả 2 container.
4. Chạy `SELECT * FROM c WHERE c.status = 'paid'` trên cả 2.

| Query | `/customerId` | `/status` |
|---|---|---|
| Theo customerId | | |
| Theo status | | |

<details><summary>Kết quả mong đợi</summary>

- Query theo `customerId`: container `/customerId` rẻ (single-partition), container `/status` đắt (cross-partition).
- `/status` chỉ có 3 giá trị → **low cardinality**, dễ hot partition, không scale. Dù query theo status trên container `/status` có vẻ rẻ, đây vẫn là PK tồi.
- Bài học: chọn PK theo **query phổ biến nhất** + **cardinality cao**.
</details>

---

## Bài 2 – Point read vs query

**Cách làm:** lấy cùng 1 item bằng 2 cách, ghi RU.
```csharp
var pk = new PartitionKey("cust-1");
var byId = new QueryDefinition("SELECT * FROM c WHERE c.id = @id").WithParameter("@id", "order-1");

Console.WriteLine((await container.ReadItemAsync<dynamic>("order-1", pk)).RequestCharge);   // point read
Console.WriteLine(await QueryRuAsync(container, byId, pk));                                 // query có PK
Console.WriteLine(await QueryRuAsync(container, byId));                                     // query cross-partition
```

| Cách | RU |
|---|---|
| `ReadItemAsync` | |
| Query có PK | |
| Query không PK (cross-partition) | |

<details><summary>Kết quả mong đợi</summary>

`ReadItemAsync` ≈ 1 RU (item 1 KB) < query có PK (~2,5–3 RU) < query cross-partition (tăng theo số partition).
→ Biết `id` + PK thì **luôn point read**.
</details>

---

## Bài 3 – Indexing policy

**Mục tiêu:** index ít đi → ghi rẻ hơn; composite index → ORDER BY nhiều field chạy được và rẻ hơn.

**Cách làm**
1. Container có item kèm `embedding` (1536 số) + `content` dài. Ghi 100 item với indexing mặc định (`/*`), ghi lại RU trung bình mỗi lần ghi.
2. Tạo container thứ 2 (để so sánh song song) với indexing policy loại trường lớn + composite index:
```json
{
  "indexingMode": "consistent",
  "includedPaths": [{ "path": "/*" }],
  "excludedPaths": [
    { "path": "/embedding/*" },
    { "path": "/content/?" },
    { "path": "/\"_etag\"/?" }
  ],
  "compositeIndexes": [
    [ { "path": "/category", "order": "ascending" },
      { "path": "/createdAt", "order": "descending" } ]
  ]
}
```
   (Muốn đổi policy của container đang có: `ContainerProperties props = await container.ReadContainerAsync();` → sửa `props.IndexingPolicy` → `await container.ReplaceContainerAsync(props);` — Cosmos sẽ reindex chạy nền.)
3. Ghi lại 100 item → so RU ghi.
4. Chạy `SELECT * FROM c WHERE c.category = 'a' ORDER BY c.category ASC, c.createdAt DESC` trước/sau composite index.

| | RU ghi TB | RU query ORDER BY 2 field |
|---|---|---|
| Index mặc định | | (lỗi hoặc đắt) |
| Đã tối ưu | | |

<details><summary>Kết quả mong đợi</summary>

- Loại `embedding`/`content` khỏi index → **RU ghi giảm rõ rệt** (mảng 1536 số sinh 1536 mục index).
- `ORDER BY` nhiều field **không có composite index → lỗi**; có composite index → chạy, RU thấp.
- Composite index phải khớp **thứ tự field** và **hướng sắp xếp** (hoặc đảo ngược toàn bộ).
- Đổi indexing policy trên container có sẵn thì Cosmos **reindex chạy nền** (tốn RU).
</details>

---

## Bài 4 – Consistency level: bảng so sánh + tình huống

**Cách làm:** tự điền cột "Tình huống của tôi" trước khi xem đáp án.

| Mức (mạnh → yếu) | Đảm bảo | Tình huống của tôi |
|---|---|---|
| Strong | | |
| Bounded Staleness | | |
| Session | | |
| Consistent Prefix | | |
| Eventual | | |

<details><summary>Đáp án</summary>

| Mức | Đảm bảo | Tình huống mẫu |
|---|---|---|
| **Strong** | Luôn đọc bản mới nhất đã commit (linearizable). RU đọc ~gấp đôi, latency ghi cao. | Số dư tài khoản, tồn kho khi thanh toán |
| **Bounded Staleness** | Trễ tối đa K version hoặc T giây, đúng thứ tự | Bảng giá chứng khoán chấp nhận trễ ≤ 5 giây, đọc ở nhiều region |
| **Session** *(mặc định)* | Trong **1 session**: đọc được chính cái mình vừa ghi, đúng thứ tự | Chat app / giỏ hàng: user thấy ngay tin nhắn mình gửi |
| **Consistent Prefix** | Không bao giờ thấy thứ tự sai, nhưng có thể trễ | Timeline / feed bình luận: trễ được, sai thứ tự thì không |
| **Eventual** | Rẻ nhất, nhanh nhất, có thể thấy sai thứ tự | Đếm lượt like, view, thống kê |

Mẹo nhớ: **S-B-S-C-E** — càng xuống càng rẻ, nhanh, sẵn sàng cao; càng lên càng "đúng".
Ứng dụng AI: lưu lịch sử chat theo user → **Session** là đủ.
</details>

---

## Bài 5 – Vector index: flat / quantizedFlat / diskANN

Làm theo **Lab 3**, nhưng tự thay đổi:
- Thử `Dim = 1536` với `flat` → lỗi gì? *(vượt 505 chiều)*
- Thử N = 500 so với N = 5.000 cho `diskANN` → nhận xét?
- **Luôn kèm `TOP N`**, thử bỏ đi để thấy RU tăng.

<details><summary>Kết quả mong đợi</summary>

- `flat` + 1536 chiều → tạo container bị từ chối (giới hạn 505).
- N < ~1.000: quantizedFlat/diskANN chưa thể hiện lợi thế. N lớn: diskANN rẻ và nhanh nhất, recall vẫn cao.
- Không `TOP` → chi phí tăng vọt.
</details>

---

## Bài 6 – Change feed: tự tạo lại embedding

**Yêu cầu:** khi document được thêm hoặc sửa `content` → tự tính lại `embedding`.

**2 cái bẫy phải xử lý:**
1. **Delete không xuất hiện** trong change feed mặc định.
2. **Vòng lặp vô hạn:** handler ghi `embedding` vào document → document đổi → change feed lại báo → handler chạy lại...

**Gợi ý:** lưu hash của `content` lúc đã embed; chỉ embed lại khi hash khác.

<details><summary>Đáp án mẫu</summary>

```csharp
using System.Net;
using System.Security.Cryptography;
using System.Text;
using Newtonsoft.Json;

static string ContentHash(string text) =>
    Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text)));

async Task HandleChangeAsync(FeedDoc item)
{
    if (item.IsDeleted)                       // soft delete → bỏ qua (TTL sẽ xoá thật)
        return;
    string h = ContentHash(item.Content);
    if (item.EmbeddingHash == h)              // chính mình vừa ghi → DỪNG, tránh vòng lặp
        return;
    item.Embedding = await EmbedAsync(item.Content);   // EmbedAsync từ Lab 2
    item.EmbeddingHash = h;
    await docs.ReplaceItemAsync(item, item.Id, new PartitionKey(item.DocumentId),
        new ItemRequestOptions { IfMatchEtag = item.ETag });   // etag: tránh ghi đè bản mới hơn
}

string? continuation = null;
async Task PollAsync()
{
    ChangeFeedStartFrom start = continuation is null
        ? ChangeFeedStartFrom.Beginning()
        : ChangeFeedStartFrom.ContinuationToken(continuation);
    using FeedIterator<FeedDoc> feed =
        docs.GetChangeFeedIterator<FeedDoc>(start, ChangeFeedMode.LatestVersion);
    while (feed.HasMoreResults)
    {
        FeedResponse<FeedDoc> page = await feed.ReadNextAsync();
        if (page.StatusCode != HttpStatusCode.NotModified)
            foreach (FeedDoc item in page)
                await HandleChangeAsync(item);
        continuation = page.ContinuationToken;   // chỉ lưu sau khi xử lý xong trang
        if (page.StatusCode == HttpStatusCode.NotModified)   // hết thay đổi
            break;
    }
}

// Đặt ở cuối file. Replace ghi đè CẢ document → class phải có đủ mọi field đang lưu, thiếu field nào mất field đó
class FeedDoc
{
    public string Id { get; set; } = "";
    public string DocumentId { get; set; } = "";
    public int ChunkIndex { get; set; }
    public string Content { get; set; } = "";
    public Metadata? Metadata { get; set; }
    public float[]? Embedding { get; set; }
    public string? EmbeddingHash { get; set; }
    public bool IsDeleted { get; set; }
    [JsonProperty("ttl", NullValueHandling = NullValueHandling.Ignore)]
    public int? Ttl { get; set; }
    [JsonProperty("_etag")]
    public string? ETag { get; set; }
}
```

Xử lý **xoá**: thay vì `DeleteItemAsync`, set `isDeleted = true` và `ttl = 60` (container phải bật TTL, ví dụ `DefaultTimeToLive = -1`) → change feed thấy được bản update đó, rồi Cosmos tự xoá sau 60 giây.

Cách khác tránh vòng lặp: ghi embedding vào **container khác**.
</details>

---

## Checklist hoàn thành
- [ ] Bảng RU bài 1, 2, 3 đã điền số thật.
- [ ] Bảng consistency tự điền xong mới mở đáp án.
- [ ] Code bài 6 chạy được, sửa content 1 lần → embed đúng 1 lần (không lặp).
