# Lab 1 – Xây RAG document store trên Cosmos DB for NoSQL

> Đề (`baitap.txt`): *kết nối bằng SDK, thao tác với item và viết query.*
> Kiến thức dùng: Bài 1, 2, 3.

## Mục tiêu (xong lab bạn phải làm được)
- [ ] Kết nối Cosmos DB bằng `DefaultAzureCredential` (hoặc key nếu đang lab nhanh).
- [ ] Tạo database `ragdb`, container `chunks` với partition key hợp lý.
- [ ] Chia 1 tài liệu thành các chunk và lưu vào Cosmos.
- [ ] Point read 1 chunk, query các chunk của 1 tài liệu, cập nhật với etag, xoá.
- [ ] In RU của mỗi thao tác.

---

## Bước 0 – Chuẩn bị

> Project `CosmosLab/` (cùng thư mục) đã có sẵn code C# của cả lab này và dữ liệu mẫu trong `CosmosLab/data/`. Đặt biến môi trường xong là chạy được `dotnet run`.

```bash
# Tạo account (serverless cho rẻ khi lab)
az group create -n rg-cosmos-lab -l eastus
az cosmosdb create -n <account> -g rg-cosmos-lab --capabilities EnableServerless

# Chỉ cần nếu tự tạo project mới thay vì dùng CosmosLab
dotnet new console -n CosmosLab
cd CosmosLab
dotnet add package Microsoft.Azure.Cosmos
dotnet add package Newtonsoft.Json
dotnet add package Azure.Identity
```
Nếu dùng Entra ID: gán role `Cosmos DB Built-in Data Contributor` cho tài khoản của bạn (xem Bài 2), và **tạo database/container bằng CLI/Portal** nếu SDK báo thiếu quyền.

Biến môi trường (PowerShell):
```powershell
$env:COSMOS_ENDPOINT = "https://<account>.documents.azure.com:443/"
$env:COSMOS_KEY = "<key>"      # bỏ trống nếu dùng Entra ID
```

## Bước 1 – Thiết kế document

**Chọn partition key:** RAG hay truy vấn "các chunk của tài liệu X" → chọn `/documentId`.
(Nếu là app nhiều tenant: `/tenantId`, hoặc hierarchical key `tenantId → documentId`, xem `advanced.md`.)

```json
{
  "id": "doc-001-chunk-0003",
  "documentId": "doc-001",
  "chunkIndex": 3,
  "content": "Azure Cosmos DB uses partition keys to ...",
  "metadata": { "source": "cosmos-guide.pdf", "category": "database", "page": 2 },
  "type": "chunk"
}
```
- `id` có nghĩa → dễ point read & debug.
- `metadata` dùng để lọc ở Lab 2.

## Bước 2 – Kết nối + tạo tài nguyên

```csharp
// Program.cs
using System.Net;
using Azure.Identity;
using Microsoft.Azure.Cosmos;

string endpoint = Environment.GetEnvironmentVariable("COSMOS_ENDPOINT")!;
string? key = Environment.GetEnvironmentVariable("COSMOS_KEY");

var options = new CosmosClientOptions
{
    SerializerOptions = new CosmosSerializationOptions
    {
        PropertyNamingPolicy = CosmosPropertyNamingPolicy.CamelCase,   // DocumentId <-> documentId
        IgnoreNullValues = true
    }
};

using CosmosClient client = string.IsNullOrEmpty(key)                  // 1 client duy nhất
    ? new CosmosClient(endpoint, new DefaultAzureCredential(), options)
    : new CosmosClient(endpoint, key, options);

Database db = await client.CreateDatabaseIfNotExistsAsync("ragdb");
Container chunks = await db.CreateContainerIfNotExistsAsync("chunks", "/documentId");
Console.WriteLine($"Container ready: {chunks.Id}");
```

## Bước 3 – Chia tài liệu thành chunk và ghi

```csharp
static IEnumerable<string> SplitText(string text, int size = 500, int overlap = 50)
{
    for (int i = 0; i < text.Length; i += size - overlap)
        yield return text.Substring(i, Math.Min(size, text.Length - i));
}

async Task IngestAsync(string documentId, string fileName, string category)
{
    string text = await File.ReadAllTextAsync(Path.Combine(AppContext.BaseDirectory, "data", fileName));
    int i = 0;
    double lastRu = 0;
    foreach (string part in SplitText(text))
    {
        var chunk = new Chunk
        {
            Id = $"{documentId}-chunk-{i:D4}",
            DocumentId = documentId,
            ChunkIndex = i,
            Content = part,
            Metadata = new Metadata { Source = fileName, Category = category }
        };
        // upsert: chạy lại nhiều lần không lỗi
        lastRu = (await chunks.UpsertItemAsync(chunk, new PartitionKey(documentId))).RequestCharge;
        i++;
    }
    Console.WriteLine($"Ingested {i} chunks, last write RU = {lastRu}");
}

await IngestAsync("doc-001", "doc-001.md", "database");
await IngestAsync("doc-002", "doc-002.md", "kubernetes");
await IngestAsync("doc-003", "doc-003.md", "ai");

// Model: trong Program.cs, class phải nằm ở CUỐI file
class Chunk
{
    public string Id { get; set; } = "";
    public string DocumentId { get; set; } = "";
    public int ChunkIndex { get; set; }
    public string Content { get; set; } = "";
    public Metadata? Metadata { get; set; }
    public string Type { get; set; } = "chunk";
}

class Metadata
{
    public string Source { get; set; } = "";
    public string Category { get; set; } = "";
    public bool? Reviewed { get; set; }
}
```

Thử `CreateItemAsync` với chunk đã có → quan sát lỗi **409**:
```csharp
const string firstId = "doc-001-chunk-0000";
var pk = new PartitionKey("doc-001");

try
{
    await chunks.CreateItemAsync(new Chunk { Id = firstId, DocumentId = "doc-001", Content = "dup" }, pk);
}
catch (CosmosException ex) when (ex.StatusCode == HttpStatusCode.Conflict)
{
    Console.WriteLine("409 – đã tồn tại");
}
```

## Bước 4 – Point read

```csharp
ItemResponse<Chunk> read = await chunks.ReadItemAsync<Chunk>(firstId, pk);
Console.WriteLine($"Point read RU: {read.RequestCharge}");   // ~1 RU
```

## Bước 5 – Query

```csharp
// Hàm dùng chung: đọc hết các trang và cộng dồn RU.
// Không truyền partitionKey → cross-partition.
async Task<List<T>> QueryAsync<T>(QueryDefinition query, PartitionKey? partitionKey = null)
{
    var rows = new List<T>();
    double ru = 0;
    using FeedIterator<T> it = chunks.GetItemQueryIterator<T>(
        query, requestOptions: new QueryRequestOptions { PartitionKey = partitionKey });
    while (it.HasMoreResults)
    {
        FeedResponse<T> page = await it.ReadNextAsync();
        ru += page.RequestCharge;
        rows.AddRange(page);
    }
    Console.WriteLine($"{rows.Count} dòng, RU = {ru:F2}");
    return rows;
}

// 5a. Tất cả chunk của 1 tài liệu, đúng thứ tự (single-partition)
var q5a = new QueryDefinition("""
    SELECT c.id, c.chunkIndex, c.content FROM c
    WHERE c.documentId = @doc ORDER BY c.chunkIndex
    """).WithParameter("@doc", "doc-001");
foreach (Chunk c in await QueryAsync<Chunk>(q5a, pk))
    Console.WriteLine($"{c.ChunkIndex}: {c.Id}");

// 5b. Tìm từ khoá trên mọi tài liệu (cross-partition)
var q5b = new QueryDefinition(
        "SELECT TOP 5 c.id, c.documentId FROM c WHERE CONTAINS(c.content, @kw, true)")
    .WithParameter("@kw", "partition");
foreach (Chunk c in await QueryAsync<Chunk>(q5b))
    Console.WriteLine(c.Id);

// 5c. Đếm chunk theo category
var q5c = new QueryDefinition(
    "SELECT c.metadata.category AS category, COUNT(1) AS total FROM c GROUP BY c.metadata.category");
foreach (CategoryCount x in await QueryAsync<CategoryCount>(q5c))
    Console.WriteLine($"{x.Category}: {x.Total}");

// 5d. Danh sách nguồn (mảng chuỗi)
var q5d = new QueryDefinition("SELECT DISTINCT VALUE c.metadata.source FROM c");
foreach (string source in await QueryAsync<string>(q5d))
    Console.WriteLine(source);

// Đặt ở cuối file, cạnh class Chunk
class CategoryCount
{
    public string Category { get; set; } = "";
    public int Total { get; set; }
}
```

## Bước 6 – Cập nhật có kiểm tra etag

```csharp
ItemResponse<Chunk> current = await chunks.ReadItemAsync<Chunk>(firstId, pk);
current.Resource.Metadata!.Reviewed = true;
try
{
    await chunks.ReplaceItemAsync(current.Resource, firstId, pk,
        new ItemRequestOptions { IfMatchEtag = current.ETag });
    Console.WriteLine("Updated");
}
catch (CosmosException ex) when (ex.StatusCode == HttpStatusCode.PreconditionFailed)
{
    Console.WriteLine("412 – có người khác sửa trước, đọc lại rồi thử lại");
}
```
**Thử gây xung đột:** đọc item 2 lần vào `a` và `b`, replace `a` trước, rồi replace `b` với etag cũ → phải ra 412.

## Bước 7 – Xoá

```csharp
await chunks.DeleteItemAsync<Chunk>(firstId, pk);
try
{
    await chunks.ReadItemAsync<Chunk>(firstId, pk);
}
catch (CosmosException ex) when (ex.StatusCode == HttpStatusCode.NotFound)
{
    Console.WriteLine("404 – đã xoá");
}
```

---

## Ghi kết quả

| Thao tác | RU đo được |
|---|---|
| Upsert 1 chunk | |
| Point read | |
| Query 5a (single-partition) | |
| Query 5b (cross-partition) | |
| Replace với etag | |
| Delete | |

**Câu hỏi suy nghĩ:**
1. Vì sao 5a rẻ hơn 5b?
2. Nếu đổi partition key thành `/metadata/category` thì query nào lợi, query nào thiệt?
3. Vì sao dùng `UpsertItemAsync` khi ingest mà không dùng `CreateItemAsync`?

<details><summary>Gợi ý trả lời</summary>

1. 5a có partition key → chỉ chạy trên 1 partition; 5b fan-out mọi partition.
2. Lọc theo category lợi; lấy chunk của 1 tài liệu thì thiệt (cross-partition nếu tài liệu trải nhiều category, hoặc phải biết category trước). Category ít giá trị → dễ hot partition.
3. Ingest cần **idempotent** – chạy lại không lỗi 409.
</details>
