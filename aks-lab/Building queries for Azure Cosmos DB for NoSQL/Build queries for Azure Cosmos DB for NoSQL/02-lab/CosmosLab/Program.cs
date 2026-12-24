// Lab 1 - RAG document store trên Cosmos DB for NoSQL (bản C# của lab-01-rag-document-store.md)
using System.Net;
using System.Text;
using Azure.Identity;
using Microsoft.Azure.Cosmos;

Console.OutputEncoding = Encoding.UTF8;

// ---------- Bước 2: kết nối + tạo tài nguyên ----------
string? endpoint = Environment.GetEnvironmentVariable("COSMOS_ENDPOINT");
string? key = Environment.GetEnvironmentVariable("COSMOS_KEY");
if (string.IsNullOrWhiteSpace(endpoint))
{
    Console.WriteLine("Chưa đặt biến môi trường COSMOS_ENDPOINT.");
    return 1;
}

var options = new CosmosClientOptions
{
    // DocumentId (C#) <-> documentId (JSON)
    SerializerOptions = new CosmosSerializationOptions
    {
        PropertyNamingPolicy = CosmosPropertyNamingPolicy.CamelCase,
        IgnoreNullValues = true
    }
};

// Có key thì dùng key, không có thì dùng Entra ID. Cả ứng dụng chỉ nên có 1 client.
using CosmosClient client = string.IsNullOrWhiteSpace(key)
    ? new CosmosClient(endpoint, new DefaultAzureCredential(), options)
    : new CosmosClient(endpoint, key, options);

Database db = await client.CreateDatabaseIfNotExistsAsync("ragdb");
Container chunks = await db.CreateContainerIfNotExistsAsync("chunks", "/documentId");
Console.WriteLine($"Container ready: {chunks.Id}");

// ---------- Bước 3: chia tài liệu thành chunk và ghi ----------
Title("Bước 3 - Ingest");
await IngestAsync("doc-001", "doc-001.md", "database");
await IngestAsync("doc-002", "doc-002.md", "kubernetes");
await IngestAsync("doc-003", "doc-003.md", "ai");
return 0;

const string firstId = "doc-001-chunk-0000";
var pk = new PartitionKey("doc-001");

try
{
    await chunks.CreateItemAsync(new Chunk { Id = firstId, DocumentId = "doc-001", Content = "dup" }, pk);
}
catch (CosmosException ex) when (ex.StatusCode == HttpStatusCode.Conflict)
{
    Console.WriteLine("409 - đã tồn tại");
}

// ---------- Bước 4: point read ----------
Title("Bước 4 - Point read");
ItemResponse<Chunk> read = await chunks.ReadItemAsync<Chunk>(firstId, pk);
Console.WriteLine($"{read.Resource.Id}, RU = {read.RequestCharge:F2}");

// ---------- Bước 5: query ----------
Title("Bước 5a - Mọi chunk của 1 tài liệu (single-partition)");
var q5a = new QueryDefinition(
        "SELECT c.id, c.chunkIndex, c.content FROM c WHERE c.documentId = @doc ORDER BY c.chunkIndex")
    .WithParameter("@doc", "doc-001");
foreach (Chunk c in await QueryAsync<Chunk>(q5a, pk))
    Console.WriteLine($"  {c.ChunkIndex}: {c.Id}");

Title("Bước 5b - Tìm từ khoá (cross-partition)");
var q5b = new QueryDefinition(
        "SELECT TOP 5 c.id, c.documentId FROM c WHERE CONTAINS(c.content, @kw, true)")
    .WithParameter("@kw", "partition");
foreach (Chunk c in await QueryAsync<Chunk>(q5b))
    Console.WriteLine($"  {c.Id}");

Title("Bước 5c - Đếm chunk theo category");
var q5c = new QueryDefinition(
    "SELECT c.metadata.category AS category, COUNT(1) AS total FROM c GROUP BY c.metadata.category");
foreach (CategoryCount x in await QueryAsync<CategoryCount>(q5c))
    Console.WriteLine($"  {x.Category}: {x.Total}");

Title("Bước 5d - Danh sách nguồn");
foreach (string s in await QueryAsync<string>(new QueryDefinition("SELECT DISTINCT VALUE c.metadata.source FROM c")))
    Console.WriteLine($"  {s}");

// ---------- Bước 6: cập nhật có kiểm tra etag ----------
Title("Bước 6 - Replace với etag");
// Hai "người dùng" a và b cùng đọc một phiên bản
ItemResponse<Chunk> a = await chunks.ReadItemAsync<Chunk>(firstId, pk);
ItemResponse<Chunk> b = await chunks.ReadItemAsync<Chunk>(firstId, pk);

a.Resource.Metadata!.Reviewed = true;
ItemResponse<Chunk> replaced = await chunks.ReplaceItemAsync(
    a.Resource, firstId, pk, new ItemRequestOptions { IfMatchEtag = a.ETag });
Console.WriteLine($"a: updated, RU = {replaced.RequestCharge:F2}");

try
{
    b.Resource.Metadata!.Reviewed = false;
    await chunks.ReplaceItemAsync(b.Resource, firstId, pk, new ItemRequestOptions { IfMatchEtag = b.ETag });
}
catch (CosmosException ex) when (ex.StatusCode == HttpStatusCode.PreconditionFailed)
{
    Console.WriteLine("b: 412 - có người khác sửa trước, đọc lại rồi thử lại");
}

// ---------- Bước 7: xoá ----------
Title("Bước 7 - Delete");
ItemResponse<Chunk> deleted = await chunks.DeleteItemAsync<Chunk>(firstId, pk);
Console.WriteLine($"Deleted, RU = {deleted.RequestCharge:F2}");
try
{
    await chunks.ReadItemAsync<Chunk>(firstId, pk);
}
catch (CosmosException ex) when (ex.StatusCode == HttpStatusCode.NotFound)
{
    Console.WriteLine("404 - đã xoá");
}
return 0;

// ================= Hàm phụ =================
static void Title(string text) => Console.WriteLine($"\n=== {text} ===");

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
        // Upsert: chạy lại nhiều lần không lỗi
        lastRu = (await chunks.UpsertItemAsync(chunk, new PartitionKey(documentId))).RequestCharge;
        i++;
    }
    Console.WriteLine($"{documentId}: {i} chunks, RU lần ghi cuối = {lastRu:F2}");
}

// Không truyền partitionKey => cross-partition. RU được cộng dồn qua các trang.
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

// ================= Model =================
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

class CategoryCount
{
    public string Category { get; set; } = "";
    public int Total { get; set; }
}
