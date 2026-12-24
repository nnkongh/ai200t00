# Bài 2 – Làm việc với Cosmos DB bằng SDK (.NET / C#)

> Nguồn: `file2.txt` (Deploying Azure Cosmos DB for NoSQL SDK)
> Mục tiêu: kết nối an toàn, tạo tài nguyên, CRUD item, xử lý lỗi, đọc RU.

Cài đặt:
```bash
dotnet add package Microsoft.Azure.Cosmos
dotnet add package Newtonsoft.Json
dotnet add package Azure.Identity
```

SDK có cho .NET, Python, JavaScript, Java, Go — **khái niệm giống nhau**, chỉ khác cú pháp.

> Các ví dụ C# dưới đây giả định client bật **camelCase**, để `CategoryId` (C#) khớp với `categoryId` (JSON) và `Id` khớp với `id`:
> `new CosmosClientOptions { SerializerOptions = new() { PropertyNamingPolicy = CosmosPropertyNamingPolicy.CamelCase } }`
> Truyền options này làm tham số thứ 3 của `new CosmosClient(...)`. Thiếu nó, ghi item sẽ lỗi vì không có `id`.

---

## 1. Kết nối: `CosmosClient`

`CosmosClient` là điểm vào duy nhất. Nó tự lo: connection pool, định tuyến request, failover giữa các region.

Cần 2 thứ: **endpoint** + **credential**.

### Cách A – Account key (chỉ nên dùng khi dev)
```csharp
using Microsoft.Azure.Cosmos;

string endpoint = "https://mycosmosaccount.documents.azure.com:443/";
string key = "<your-account-key>";
CosmosClient client = new(endpoint, key);
```

### Cách B – Microsoft Entra ID (khuyến nghị cho production)
```csharp
using Azure.Identity;
using Microsoft.Azure.Cosmos;

CosmosClient client = new(endpoint, new DefaultAzureCredential());
```

### So sánh 2 cách xác thực

| | Account key | Microsoft Entra ID (RBAC) |
|---|---|---|
| Bản chất | Shared secret, **toàn quyền** mọi tài nguyên | Danh tính (user, group, service principal, **managed identity**) |
| Phạm vi quyền | Tất cả | Theo account / database / container |
| Xoay vòng | Có primary + secondary key → rotate không downtime | Không cần quản lý secret |
| Conditional access, audit log | ❌ | ✅ |
| Dùng khi | Dev, demo | **Production** |

**`DefaultAzureCredential`** tự chọn credential theo môi trường:
- Máy local → Azure CLI (`az login`) / Visual Studio.
- Deploy trên Azure → **Managed Identity**.
→ **Cùng 1 đoạn code** chạy được cả dev lẫn prod.

**Role có sẵn (data plane)** — phải gán cho identity trước khi dùng:
- `Cosmos DB Built-in Data Reader` → chỉ đọc.
- `Cosmos DB Built-in Data Contributor` → đọc + ghi.

```bash
# Gán role Data Contributor cho 1 principal, phạm vi cả account
az cosmosdb sql role assignment create \
  --account-name <account> --resource-group <rg> \
  --role-definition-name "Cosmos DB Built-in Data Contributor" \
  --principal-id <object-id> --scope "/"
```

> ⚠️ Role data plane dùng cho **thao tác dữ liệu (item, query)**. Tạo/xoá database, container khi dùng Entra ID thường phải làm qua **control plane** (Portal, Azure CLI, Bicep/ARM) — đây là lỗi hay gặp khi lab.

---

## 2. Best practice: dùng 1 client duy nhất (singleton)

| ✅ Singleton | ❌ Tạo client mỗi request |
|---|---|
| Giữ connection pool "nóng" | Tốn thời gian mở kết nối |
| Cache thông tin định tuyến | Mất cache, latency dao động |
| Tự refresh endpoint chạy nền | Có thể cạn connection |

```csharp
// Program.cs (ASP.NET Core): đăng ký 1 lần lúc app khởi động
var builder = WebApplication.CreateBuilder(args);
builder.Services.AddSingleton(_ => new CosmosClient(
    "https://myaccount.documents.azure.com:443/", new DefaultAzureCredential()));
builder.Services.AddSingleton<CosmosService>();

// CosmosService.cs
public class CosmosService(CosmosClient client)
{
    public Container Products { get; } = client.GetContainer("aidata", "products");
}
```

---

## 3. Đi theo phân cấp: `Database`, `Container`

```csharp
Database database = client.GetDatabase("productcatalog");
Container products = database.GetContainer("products");

Product item = await products.ReadItemAsync<Product>("product-123", new PartitionKey("electronics"));
```

> ⚠️ `GetDatabase()` và `GetContainer()` **không gọi mạng** và **không kiểm tra** tài nguyên có tồn tại không. Chỉ khi thao tác thật (read/query...) mà tài nguyên không có → mới ném exception.

---

## 4. Tạo database và container

| Method | Nếu đã tồn tại | Dùng khi |
|---|---|---|
| `CreateDatabaseAsync(id)` | ❌ Ném lỗi | Muốn phát hiện tạo trùng |
| `CreateDatabaseIfNotExistsAsync(id)` | ✅ Trả về cái có sẵn | **Startup code** (idempotent, chạy nhiều lần không lỗi) |
| `CreateContainerAsync(...)` | ❌ Ném lỗi | |
| `CreateContainerIfNotExistsAsync(...)` | ✅ Trả về cái có sẵn | Startup code |

```csharp
Database database = await client.CreateDatabaseIfNotExistsAsync("productcatalog");

// Throughput manual 400 RU/s
Container products = await database.CreateContainerIfNotExistsAsync(
    new ContainerProperties("products", "/categoryId"),
    throughput: 400);

// Throughput autoscale 400–4000 RU/s
Container cache = await database.CreateContainerIfNotExistsAsync(
    new ContainerProperties("inferencecache", "/modelId"),
    ThroughputProperties.CreateAutoscaleThroughput(4000));
```

- Bỏ `throughput` nếu database đang dùng **shared throughput**.

---

## 5. Ghi item: create / upsert / replace / patch

### `CreateItemAsync` – thêm mới, trùng thì lỗi 409
```csharp
using System.Net;

var product = new Product
{
    Id = "product-12345",
    CategoryId = "electronics",   // partition key
    Name = "Smart Speaker",
    Price = 99.99,
    Features = ["voice-control", "wifi", "bluetooth"]
};
try
{
    await container.CreateItemAsync(product, new PartitionKey(product.CategoryId));
}
catch (CosmosException ex) when (ex.StatusCode == HttpStatusCode.Conflict)   // HTTP 409
{
    Console.WriteLine("Item already exists");
}

public class Product
{
    public string Id { get; set; } = "";
    public string CategoryId { get; set; } = "";
    public string Name { get; set; } = "";
    public double Price { get; set; }
    public string[] Features { get; set; } = [];
}
```

### `UpsertItemAsync` – có thì thay, chưa có thì thêm
Hay dùng khi lưu **output model** hoặc **đồng bộ dữ liệu** từ nguồn ngoài.
```csharp
await container.UpsertItemAsync(product, new PartitionKey(product.CategoryId));
```

### `ReplaceItemAsync` – item phải tồn tại + hỗ trợ optimistic concurrency
```csharp
var pk = new PartitionKey("electronics");
ItemResponse<Product> response = await container.ReadItemAsync<Product>("product-12345", pk);
Product item = response.Resource;
item.Price = 149.99;

try
{
    await container.ReplaceItemAsync(item, item.Id, pk,
        new ItemRequestOptions { IfMatchEtag = response.ETag });   // chỉ ghi nếu etag chưa đổi
}
catch (CosmosException ex) when (ex.StatusCode == HttpStatusCode.PreconditionFailed)   // HTTP 412
{
    Console.WriteLine("Item was modified by another process → đọc lại rồi thử lại");
}
```

### (Bổ sung) `PatchItemAsync` – sửa 1 vài field, không gửi cả document
```csharp
await container.PatchItemAsync<Product>("product-12345", new PartitionKey("electronics"),
[
    PatchOperation.Set("/price", 159.99),
    PatchOperation.Increment("/viewCount", 1)
]);
```

---

## 6. Đọc item: point read vs query

| | Point read `ReadItemAsync` | Query `GetItemQueryIterator` |
|---|---|---|
| Cần | `id` + partition key | Điều kiện lọc |
| Chi phí 1 KB | **~1 RU** (tối thiểu) | Cao hơn (phải parse + chạy query) |
| Latency | Thấp nhất | Cao hơn |
| Dùng khi | Biết chính xác item | Lọc / tìm nhiều item |

```csharp
Product? item;
try
{
    item = await container.ReadItemAsync<Product>("product-12345", new PartitionKey("electronics"));
}
catch (CosmosException ex) when (ex.StatusCode == HttpStatusCode.NotFound)   // HTTP 404
{
    item = null;   // fallback: tính lại giá trị chưa cache, trả default...
}
```

> 💡 Thiết kế data model sao cho **truy cập thường xuyên nhất dùng được point read** (profile theo userId, cache theo requestId, config theo id cố định).

---

## 7. Xoá item

```csharp
try
{
    await container.DeleteItemAsync<Product>("product-12345", new PartitionKey("electronics"));
}
catch (CosmosException ex) when (ex.StatusCode == HttpStatusCode.NotFound)
{
    Console.WriteLine("Item not found");
}
```
- Cần cả `id` + partition key. Xoá xong không tốn storage, nhưng **thao tác xoá vẫn tốn RU**.

---

## 8. Metadata trong response (RU, activity ID)

```csharp
ItemResponse<Product> response = await container.UpsertItemAsync(product, new PartitionKey(product.CategoryId));

Console.WriteLine($"RU: {response.RequestCharge}");           // header x-ms-request-charge
Console.WriteLine($"Activity ID: {response.ActivityId}");     // header x-ms-activity-id, gửi cho Azure Support khi debug
```
→ Log activity ID kèm lỗi hoặc khi RU cao bất thường.

---

## Bảng mã lỗi cần thuộc

.NET chỉ có **một** exception là `CosmosException`, phân biệt lỗi bằng `ex.StatusCode`.

| HTTP | `ex.StatusCode` | Nguyên nhân |
|---|---|---|
| 404 | `HttpStatusCode.NotFound` | Item / container không tồn tại |
| 409 | `HttpStatusCode.Conflict` | `CreateItemAsync` trùng `id` + PK |
| 412 | `HttpStatusCode.PreconditionFailed` | `_etag` không khớp |
| 429 | `HttpStatusCode.TooManyRequests` | Vượt RU/s → throttle. SDK tự retry theo `x-ms-retry-after-ms` |

## ⚠️ Bẫy đề thi
- Production, không muốn lưu secret → **Managed Identity + `DefaultAzureCredential`** (không phải account key, không phải connection string trong config).
- "App chậm, mỗi request tạo `CosmosClient` mới" → sửa thành **singleton**.
- Startup chạy nhiều lần không lỗi → `Create...IfNotExistsAsync`.
- Cần đảm bảo item **chưa tồn tại** → `CreateItemAsync` (không phải upsert).
- Ngăn lost update → `ReplaceItemAsync` với `IfMatchEtag`.
- Đọc 1 item biết id + PK → `ReadItemAsync` (không viết `SELECT ... WHERE c.id = ...`).

## ✅ Tự kiểm tra
- [ ] Viết được class service singleton dùng `DefaultAzureCredential`.
- [ ] Phân biệt create / upsert / replace / patch, nói được lỗi của từng cái.
- [ ] Viết được luồng read → sửa → replace với etag, bắt lỗi 412.
- [ ] In được RU của 1 thao tác.
