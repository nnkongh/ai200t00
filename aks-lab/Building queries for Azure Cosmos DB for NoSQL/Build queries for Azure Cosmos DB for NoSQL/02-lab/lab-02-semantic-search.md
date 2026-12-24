# Lab 2 – Semantic search với Cosmos DB for NoSQL

> Đề (`baitap.txt`): *lưu embedding, tìm kiếm vector, lọc theo metadata và dùng change feed.*
> Cần làm xong Lab 1 trước.

## Mục tiêu
- [ ] Bật tính năng vector search trên account.
- [ ] Tạo container có **vector embedding policy** + **vector index**.
- [ ] Sinh embedding (Azure OpenAI) và lưu vào item.
- [ ] Query `VectorDistance` + `TOP N`, kết hợp lọc metadata.
- [ ] Đọc change feed để biết item mới / item bị sửa.

---

## 1. Khái niệm cần nắm trước

| Khái niệm | Ý nghĩa |
|---|---|
| **Embedding** | Mảng số (vd 1536 chiều) biểu diễn ý nghĩa của đoạn text. Text giống nghĩa → vector gần nhau. |
| **Vector embedding policy** | Khai báo cho container: field nào là vector, kiểu dữ liệu, số chiều, hàm khoảng cách. |
| **Vector index** | Index đặc biệt giúp tìm vector gần nhất nhanh, ít RU. |
| **`VectorDistance()`** | Hàm tính độ tương đồng trong query. |
| **Change feed** | Luồng ghi lại các item được **thêm/sửa** theo thứ tự trong mỗi partition. |

**Hàm khoảng cách (distanceFunction):**
| Hàm | Giá trị | Giống nhau khi |
|---|---|---|
| `cosine` | -1 → 1 | **càng lớn** càng giống |
| `dotproduct` | -∞ → +∞ | càng lớn càng giống |
| `euclidean` | 0 → +∞ | **càng nhỏ** càng giống |

> `ORDER BY VectorDistance(...)` tự sắp **giống nhất lên đầu** theo đúng hàm đã khai báo — không cần thêm ASC/DESC.

---

## 2. Bật vector search cho account

```bash
az cosmosdb update -n <account> -g rg-cosmos-lab --capabilities EnableNoSQLVectorSearch
```
(Hoặc Portal → Settings → Features → *Vector Search for NoSQL API*. Có thể mất vài phút.)

## 3. Tạo container có vector policy

```csharp
// Dùng tiếp client, db, SplitText và class Metadata của Lab 1
using System.Collections.ObjectModel;

var properties = new ContainerProperties("docs", "/documentId")
{
    VectorEmbeddingPolicy = new VectorEmbeddingPolicy(new Collection<Embedding>
    {
        new()
        {
            Path = "/embedding",
            DataType = VectorDataType.Float32,
            DistanceFunction = DistanceFunction.Cosine,
            Dimensions = 1536              // khớp với model embedding (text-embedding-3-small = 1536)
        }
    })
};

IndexingPolicy indexing = properties.IndexingPolicy;
indexing.IndexingMode = IndexingMode.Consistent;
indexing.IncludedPaths.Add(new IncludedPath { Path = "/*" });
indexing.ExcludedPaths.Add(new ExcludedPath { Path = "/\"_etag\"/?" });
indexing.ExcludedPaths.Add(new ExcludedPath { Path = "/embedding/*" });   // QUAN TRỌNG: không index thường mảng 1536 số
indexing.VectorIndexes.Add(new VectorIndexPath
{
    Path = "/embedding",
    Type = VectorIndexType.QuantizedFlat   // Lab 3 sẽ so sánh các loại
});

Container docs = await db.CreateContainerIfNotExistsAsync(properties);
```
> ⚠️ Vector embedding policy nên định nghĩa **ngay khi tạo container** (không sửa được về sau) → muốn đổi số chiều/hàm khoảng cách thường phải tạo container mới.

## 4. Sinh embedding và lưu

```csharp
// dotnet add package Azure.AI.OpenAI
using Azure.AI.OpenAI;
using OpenAI.Chat;
using OpenAI.Embeddings;

var aoai = new AzureOpenAIClient(
    new Uri(Environment.GetEnvironmentVariable("AOAI_ENDPOINT")!), new DefaultAzureCredential());
EmbeddingClient embedder = aoai.GetEmbeddingClient("text-embedding-3-small");   // tên deployment

async Task<float[]> EmbedAsync(string text)
{
    OpenAIEmbedding result = await embedder.GenerateEmbeddingAsync(text);
    return result.ToFloats().ToArray();
}

async Task IngestDocAsync(string documentId, string text, string source, string category)
{
    int i = 0;
    foreach (string part in SplitText(text))              // SplitText từ Lab 1
    {
        var doc = new DocChunk
        {
            Id = $"{documentId}-chunk-{i:D4}",
            DocumentId = documentId,
            ChunkIndex = i,
            Content = part,
            Metadata = new Metadata { Source = source, Category = category },
            Embedding = await EmbedAsync(part)
        };
        await docs.UpsertItemAsync(doc, new PartitionKey(documentId));
        i++;
    }
}

// Đặt ở cuối file
class DocChunk
{
    public string Id { get; set; } = "";
    public string DocumentId { get; set; } = "";
    public int ChunkIndex { get; set; }
    public string Content { get; set; } = "";
    public Metadata? Metadata { get; set; }
    public float[]? Embedding { get; set; }
}
```
Có thể dùng lại 3 file trong `CosmosLab/data/`. Nạp ít nhất 2–3 tài liệu thuộc các `category` khác nhau để thử lọc.

## 5. Vector search

```csharp
// Hàm chạy query dùng chung, in RU để so sánh
async Task<List<SearchHit>> RunSearchAsync(QueryDefinition query, PartitionKey? partitionKey = null)
{
    var hits = new List<SearchHit>();
    double ru = 0;
    using FeedIterator<SearchHit> it = docs.GetItemQueryIterator<SearchHit>(
        query, requestOptions: new QueryRequestOptions { PartitionKey = partitionKey });
    while (it.HasMoreResults)
    {
        FeedResponse<SearchHit> page = await it.ReadNextAsync();
        ru += page.RequestCharge;
        hits.AddRange(page);
    }
    Console.WriteLine($"{hits.Count} kết quả, RU = {ru:F2}");
    return hits;
}

async Task<List<SearchHit>> SearchAsync(string question, int top = 5)
{
    var q = new QueryDefinition("""
        SELECT TOP @top c.id, c.content, c.metadata,
               VectorDistance(c.embedding, @vec) AS score
        FROM c
        ORDER BY VectorDistance(c.embedding, @vec)
        """)
        .WithParameter("@top", top)
        .WithParameter("@vec", await EmbedAsync(question));
    return await RunSearchAsync(q);
}

foreach (SearchHit r in await SearchAsync("Làm sao chọn partition key tốt?"))
    Console.WriteLine($"{r.Score:F4} {r.Id} {r.Content[..Math.Min(80, r.Content.Length)]}");

// Đặt ở cuối file
class SearchHit
{
    public string Id { get; set; } = "";
    public string Content { get; set; } = "";
    public Metadata? Metadata { get; set; }
    public double Score { get; set; }
}
```

**Quy tắc vàng:**
1. **Luôn có `TOP N`** — không có thì query sẽ tính khoảng cách cho cả container → rất tốn RU.
2. **Không `SELECT *`** — sẽ kéo cả mảng embedding về → response to, tốn RU.
3. `ORDER BY VectorDistance(...)` phải dùng **cùng field và cùng vector** với trong SELECT.

## 6. Vector search + lọc metadata

```csharp
async Task<List<SearchHit>> SearchFilteredAsync(string question, string category, int top = 5)
{
    var q = new QueryDefinition("""
        SELECT TOP @top c.id, c.content, VectorDistance(c.embedding, @vec) AS score
        FROM c
        WHERE c.metadata.category = @cat
        ORDER BY VectorDistance(c.embedding, @vec)
        """)
        .WithParameter("@top", top)
        .WithParameter("@vec", await EmbedAsync(question))
        .WithParameter("@cat", category);
    return await RunSearchAsync(q);
}

// Lọc trong 1 tài liệu → single-partition, rẻ nhất
async Task<List<SearchHit>> SearchInDocumentAsync(string question, string documentId, int top = 3)
{
    var q = new QueryDefinition("""
        SELECT TOP @top c.id, c.content, VectorDistance(c.embedding, @vec) AS score
        FROM c ORDER BY VectorDistance(c.embedding, @vec)
        """)
        .WithParameter("@top", top)
        .WithParameter("@vec", await EmbedAsync(question));
    return await RunSearchAsync(q, new PartitionKey(documentId));
}
```
So sánh RU của `SearchAsync`, `SearchFilteredAsync`, `SearchInDocumentAsync`.

## 7. Ghép thành RAG (tuỳ chọn)

```csharp
ChatClient chat = aoai.GetChatClient("gpt-4o-mini");       // tên deployment

async Task<string> AnswerAsync(string question)
{
    string context = string.Join("\n---\n", (await SearchAsync(question, top: 4)).Select(r => r.Content));
    ChatCompletion completion = await chat.CompleteChatAsync(
        new SystemChatMessage("Chỉ trả lời dựa trên ngữ cảnh. Không biết thì nói không biết."),
        new UserChatMessage($"Ngữ cảnh:\n{context}\n\nCâu hỏi: {question}"));
    return completion.Content[0].Text;
}
```

## 8. Change feed

Change feed = danh sách item **được thêm hoặc sửa**, theo thứ tự trong từng partition.
Ứng dụng AI: tự sinh lại embedding, đồng bộ sang hệ thống khác, cập nhật cache.

```csharp
// Pull model: đọc từ đầu, lưu continuation để lần sau đọc tiếp
string? continuation = null;

async Task PollChangesAsync()
{
    ChangeFeedStartFrom start = continuation is null
        ? ChangeFeedStartFrom.Beginning()
        : ChangeFeedStartFrom.ContinuationToken(continuation);

    using FeedIterator<DocChunk> feed =
        docs.GetChangeFeedIterator<DocChunk>(start, ChangeFeedMode.LatestVersion);
    while (feed.HasMoreResults)          // change feed không có điểm kết thúc → HasMoreResults luôn true
    {
        FeedResponse<DocChunk> page = await feed.ReadNextAsync();
        continuation = page.ContinuationToken;
        if (page.StatusCode == HttpStatusCode.NotModified)   // 304 = tạm thời hết thay đổi
            break;
        foreach (DocChunk item in page)
            Console.WriteLine($"Changed: {item.Id}");
    }
}

await PollChangesAsync();                // in tất cả item hiện có

var docPk = new PartitionKey("doc-001");
DocChunk edited = await docs.ReadItemAsync<DocChunk>("doc-001-chunk-0001", docPk);
edited.Content += " (đã sửa)";
await docs.UpsertItemAsync(edited, docPk);   // sửa 1 item

await PollChangesAsync();                // chỉ in item vừa sửa
```

Trong production thường dùng:
- **Azure Functions – Cosmos DB trigger** (cần **lease container** để lưu tiến độ, cho phép nhiều instance chia việc).
- **Change Feed Processor** (.NET / Java SDK).

| Điều cần nhớ | Chi tiết |
|---|---|
| Có ghi nhận **delete** không? | Chế độ mặc định (*latest version*) → **KHÔNG**. Giải pháp: **soft delete** (`isDeleted: true`) + TTL để tự xoá sau. Hoặc chế độ *all versions and deletes*. |
| Thứ tự | Chỉ đảm bảo **trong 1 partition key**. |
| Sửa nhiều lần liên tiếp | Có thể chỉ thấy **phiên bản mới nhất**. |
| Vòng lặp vô hạn | Handler update lại chính item → sinh change mới → handler chạy lại... (xem bài tự luyện). |

---

## Kiểm tra kết quả
- [ ] Câu hỏi về partition key trả về chunk nói về partition key ở top 1–3.
- [ ] Lọc `category` chỉ trả chunk đúng category.
- [ ] `SearchInDocumentAsync` có RU thấp nhất.
- [ ] Sửa 1 item → change feed lần 2 chỉ in item đó.
- [ ] Xoá 1 item → change feed **không** hiện gì (đúng như lý thuyết).
