# Lab 3 – Tối ưu query bằng vector index

> Đề (`baitap.txt`): *tối ưu query bằng vector index.*
> Cần làm xong Lab 2 trước.

## Mục tiêu
- [ ] Hiểu 3 loại vector index: `flat`, `quantizedFlat`, `diskANN`.
- [ ] Tạo 3 container giống nhau, chỉ khác loại index, nạp cùng dữ liệu.
- [ ] Đo RU + latency + chất lượng kết quả của cùng 1 query vector.
- [ ] Biết khi nào chọn loại nào.

---

## 1. So sánh 3 loại vector index

| | `flat` | `quantizedFlat` | `diskANN` |
|---|---|---|---|
| Cách tìm | So **toàn bộ** vector (brute-force, kNN chính xác) | Brute-force trên vector **đã nén (quantize)** | Đồ thị ANN (Approximate Nearest Neighbor) |
| Độ chính xác | 100% | Gần 100% (có sai số nhỏ do nén) | Gần đúng, chỉnh được |
| Số chiều tối đa | **505** | **4.096** | **4.096** |
| RU / latency khi dữ liệu lớn | Cao | Trung bình | **Thấp nhất** |
| Phù hợp | Ít vector, vector nhỏ, cần chính xác tuyệt đối | Đến ~vài chục nghìn vector/partition | Dữ liệu lớn (hàng trăm nghìn – triệu vector) |
| Lưu ý | Embedding 1536 chiều **không dùng được** | Cần **~1.000 vector trở lên** mới hiệu quả | Cần **~1.000 vector trở lên** mới hiệu quả |

> Ít hơn ~1.000 vector, `quantizedFlat`/`diskANN` chưa xây index đầy đủ → query vẫn chạy nhưng giống quét toàn bộ, **kết quả đo không phản ánh đúng** hiệu năng.

**Không có vector index thì sao?** `VectorDistance` vẫn chạy được nhưng phải quét toàn bộ (full scan) → RU rất cao.

### Mẹo chọn nhanh (hay ra đề)
- Embedding 1536 chiều (OpenAI) → **loại `flat`** (vượt 505).
- Dataset nhỏ, cần recall chính xác → `quantizedFlat`.
- Dataset lớn, cần latency thấp, RU thấp → **`diskANN`**.

---

## 2. Chuẩn bị dữ liệu (≥ 1.000 vector)

Để tiết kiệm tiền gọi embedding, dùng vector **ngẫu nhiên** để đo hiệu năng (không đo chất lượng ngữ nghĩa):

```csharp
// Program.cs (nên tạo project console riêng cho Lab 3)
using System.Collections.ObjectModel;
using System.Diagnostics;
using Azure.Identity;
using Microsoft.Azure.Cosmos;

string endpoint = Environment.GetEnvironmentVariable("COSMOS_ENDPOINT")!;
string? key = Environment.GetEnvironmentVariable("COSMOS_KEY");
var options = new CosmosClientOptions
{
    SerializerOptions = new() { PropertyNamingPolicy = CosmosPropertyNamingPolicy.CamelCase },
    MaxRetryAttemptsOnRateLimitedRequests = 30   // nạp nhiều dữ liệu dễ gặp 429
};
using CosmosClient client = string.IsNullOrEmpty(key)
    ? new CosmosClient(endpoint, new DefaultAzureCredential(), options)
    : new CosmosClient(endpoint, key, options);
Database db = await client.CreateDatabaseIfNotExistsAsync("ragdb");

const int Dim = 256;      // ≤ 505 để thử được cả flat
const int N = 3000;

var random = new Random(42);
float[] RandVec() => Enumerable.Range(0, Dim).Select(_ => (float)(random.NextDouble() * 2 - 1)).ToArray();

string[] categories = ["a", "b", "c"];
List<VecItem> data = Enumerable.Range(0, N)
    .Select(i => new VecItem($"v{i}", $"p{i % 10}", categories[random.Next(3)], RandVec()))
    .ToList();

// Đặt ở cuối file
record VecItem(string Id, string Pk, string Category, float[] Embedding);
```

## 3. Tạo 3 container chỉ khác loại index

```csharp
async Task<Container> MakeContainerAsync(VectorIndexType indexType)
{
    var properties = new ContainerProperties($"vec_{indexType}", "/pk")
    {
        VectorEmbeddingPolicy = new VectorEmbeddingPolicy(new Collection<Embedding>
        {
            new()
            {
                Path = "/embedding",
                DataType = VectorDataType.Float32,
                DistanceFunction = DistanceFunction.Cosine,
                Dimensions = Dim
            }
        })
    };
    properties.IndexingPolicy.IncludedPaths.Add(new IncludedPath { Path = "/*" });
    properties.IndexingPolicy.ExcludedPaths.Add(new ExcludedPath { Path = "/embedding/*" });
    properties.IndexingPolicy.VectorIndexes.Add(new VectorIndexPath { Path = "/embedding", Type = indexType });
    return await db.CreateContainerIfNotExistsAsync(properties);
}

var containers = new Dictionary<VectorIndexType, Container>();
foreach (var type in new[] { VectorIndexType.Flat, VectorIndexType.QuantizedFlat, VectorIndexType.DiskANN })
    containers[type] = await MakeContainerAsync(type);

foreach (var (type, container) in containers)
{
    // Ghi song song 20 item một lúc cho nhanh
    await Parallel.ForEachAsync(data, new ParallelOptions { MaxDegreeOfParallelism = 20 },
        async (item, ct) => await container.UpsertItemAsync(item, new PartitionKey(item.Pk), cancellationToken: ct));
    Console.WriteLine($"loaded {type}");
}
```
Nạp xong, **chờ vài phút** để index được xây xong trước khi đo.

## 4. Đo RU, latency và độ trùng kết quả

```csharp
const string Query = """
    SELECT TOP 10 c.id, VectorDistance(c.embedding, @v) AS score
    FROM c ORDER BY VectorDistance(c.embedding, @v)
    """;

async Task<(List<string> Ids, double Ru, double Ms)> RunAsync(
    Container container, float[] vec, string extraWhere = "", PartitionKey? partitionKey = null)
{
    var q = new QueryDefinition(Query.Replace("FROM c", $"FROM c {extraWhere}")).WithParameter("@v", vec);
    var sw = Stopwatch.StartNew();
    var ids = new List<string>();
    double ru = 0;
    using FeedIterator<Hit> it = container.GetItemQueryIterator<Hit>(
        q, requestOptions: new QueryRequestOptions { PartitionKey = partitionKey });
    while (it.HasMoreResults)
    {
        FeedResponse<Hit> page = await it.ReadNextAsync();
        ids.AddRange(page.Select(h => h.Id));
        ru += page.RequestCharge;
    }
    return (ids, ru, sw.Elapsed.TotalMilliseconds);
}

float[] probe = RandVec();
var (truth, _, _) = await RunAsync(containers[VectorIndexType.Flat], probe);   // flat = kết quả chính xác làm chuẩn

foreach (var (type, container) in containers)
{
    var (ids, ru, ms) = await RunAsync(container, probe);
    double recall = (double)ids.Intersect(truth).Count() / truth.Count;
    Console.WriteLine($"{type,-14} RU={ru,8:F2}  latency={ms,7:F1} ms  recall@10={recall:P0}");
}

// Đặt ở cuối file
record Hit(string Id, double Score);
```

### Thử thêm
1. **Bỏ `TOP 10`** (hoặc tăng lên `TOP 1000`) → RU tăng thế nào?
2. **Thêm filter**: `await RunAsync(container, probe, "WHERE c.category = 'a'")`.
3. **Single-partition**: truyền `partitionKey: new PartitionKey("p1")` vào `RunAsync`.
4. Tăng `N` lên 10.000 → `flat` tăng RU nhanh hơn `diskANN` thế nào?
5. Container **không có** `vectorIndexes` → RU so với 3 loại kia.

## 5. Bảng kết quả (tự điền)

| Index | RU (TOP 10) | Latency | Recall@10 | RU khi bỏ TOP | RU có filter |
|---|---|---|---|---|---|
| (không index) | | | | | |
| flat | | | 100% | | |
| quantizedFlat | | | | | |
| diskANN | | | | | |

## 6. Tuning nâng cao (biết để đọc hiểu đề)

```json
"vectorIndexes": [{
  "path": "/embedding",
  "type": "diskANN",
  "quantizationByteSize": 96,        // quantizedFlat/diskANN: byte nén mỗi vector – lớn hơn = chính xác hơn, tốn hơn
  "indexingSearchListSize": 100      // diskANN: lớn hơn = index chất lượng hơn, ghi chậm hơn
}]
```
- Gợi ý ép brute-force để so sánh: `VectorDistance(c.embedding, @v, true)` (tham số thứ 3 = `bruteForce`).
- Luôn **exclude path embedding** khỏi index thường → giảm RU khi ghi rất nhiều.

## Kết luận cần rút ra
1. `TOP N` là bắt buộc để vector index phát huy tác dụng.
2. Dữ liệu càng lớn, `diskANN` càng có lợi về RU/latency; `flat` chính xác nhưng đắt và giới hạn 505 chiều.
3. Lọc theo partition key + metadata giảm thêm RU.
