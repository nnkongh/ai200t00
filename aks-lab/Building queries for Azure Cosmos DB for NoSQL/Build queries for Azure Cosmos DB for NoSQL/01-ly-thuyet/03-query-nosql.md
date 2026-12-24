# Bài 3 – Query Azure Cosmos DB for NoSQL

> Nguồn: `file3.txt` (Query Azure Cosmos DB for NoSQL)
> Mục tiêu: viết query đúng, an toàn, rẻ RU.

Dữ liệu mẫu dùng trong bài (container `products`, partition key `/categoryId`):
```json
{ "id": "p1", "categoryId": "electronics", "name": "Smart Speaker",
  "price": 99.99, "quantity": 12, "features": ["wifi", "bluetooth"] }
```

---

## 1. SELECT cơ bản

- Query chạy trên **1 container**. `FROM products p` → `p` là **alias** cho mỗi item (hay dùng `c`).
- Tên sau `FROM` thực ra chỉ là nhãn — container đã được chọn qua container client.

```sql
SELECT * FROM products p                          -- lấy toàn bộ document

SELECT p.id, p.name, p.price, p.categoryId        -- projection: chỉ lấy field cần
FROM products p
```
> 💡 Projection → response nhỏ hơn → **giảm RU** và băng thông. Rất hữu ích khi AI chỉ cần vài field (đặc biệt: đừng kéo cả mảng embedding nếu không dùng).

```csharp
// Không truyền PartitionKey → SDK .NET tự chạy cross-partition
using FeedIterator<Product> iterator = container.GetItemQueryIterator<Product>(
    "SELECT p.id, p.name, p.price FROM products p");

while (iterator.HasMoreResults)          // mỗi vòng = 1 trang = 1 round-trip
{
    foreach (Product item in await iterator.ReadNextAsync())
        Console.WriteLine($"{item.Name} {item.Price}");
}
```

---

## 2. WHERE – lọc

| Nhóm | Toán tử / hàm |
|---|---|
| So sánh | `=  !=  <  >  <=  >=`, `BETWEEN a AND b` |
| Logic | `AND  OR  NOT` |
| Danh sách | `IN (...)`, `NOT IN (...)` |
| Chuỗi | `CONTAINS`, `STARTSWITH`, `ENDSWITH`, `UPPER`, `LOWER` |
| Kiểm tra field | `IS_DEFINED(p.x)`, `IS_NULL(p.x)` |

```sql
SELECT * FROM products p
WHERE p.categoryId = "electronics" AND p.price < 500

SELECT * FROM products p
WHERE CONTAINS(p.name, "Speaker") AND p.price BETWEEN 50 AND 200

SELECT * FROM products p
WHERE p.categoryId IN ("electronics", "appliances", "computers")
```
> ⚠️ So sánh chuỗi **phân biệt hoa thường**. Muốn không phân biệt: `CONTAINS(p.name, "speaker", true)` hoặc `LOWER(p.name) = "..."`.

---

## 3. Parameterized query – LUÔN dùng với input từ ngoài

Lợi ích: (1) **chống injection**, (2) Cosmos **cache query plan** → nhanh hơn khi chạy lặp lại.

```csharp
QueryDefinition query = new QueryDefinition("""
    SELECT * FROM products p
    WHERE p.categoryId = @category AND p.price < @maxPrice
    """)
    .WithParameter("@category", "electronics")
    .WithParameter("@maxPrice", 500.00);

using FeedIterator<Product> iterator = container.GetItemQueryIterator<Product>(query);
```
❌ Không bao giờ: `$"... WHERE p.name = '{userInput}'"`

---

## 4. Single-partition vs cross-partition

| | Single-partition | Cross-partition |
|---|---|---|
| Cách | Truyền `QueryRequestOptions.PartitionKey` hoặc có PK trong `WHERE` | Không có PK → .NET tự fan-out (SDK Python phải bật `enable_cross_partition_query=True`) |
| Chạy | Đi thẳng đến 1 partition | Fan-out tất cả partition rồi gộp kết quả |
| RU, latency | Thấp | **Cao hơn** |

```csharp
using FeedIterator<Product> iterator = container.GetItemQueryIterator<Product>(
    query,
    requestOptions: new QueryRequestOptions
    {
        PartitionKey = new PartitionKey("electronics")   // → chỉ chạy trên 1 partition
    });
```
> 💡 Thiết kế partition key sao cho **query phổ biến nhất có PK trong điều kiện**.

---

## 5. ORDER BY và phân trang

```sql
SELECT * FROM products p
WHERE p.categoryId = "electronics"
ORDER BY p.price DESC          -- ASC là mặc định
```
- Sort tốn thêm chi phí, nhất là **cross-partition** (phải merge kết quả đã sort từ nhiều partition).
- `ORDER BY` nhiều field (`ORDER BY p.categoryId, p.price`) → cần **composite index** (xem `advanced.md`).

### Phân trang bằng continuation token
```csharp
var query = new QueryDefinition(
        "SELECT * FROM products p WHERE p.categoryId = @category ORDER BY p.price")
    .WithParameter("@category", "electronics");
var options = new QueryRequestOptions
{
    PartitionKey = new PartitionKey("electronics"),
    MaxItemCount = 50                      // số item tối đa mỗi trang
};

using FeedIterator<Product> first = container.GetItemQueryIterator<Product>(query, requestOptions: options);
FeedResponse<Product> firstPage = await first.ReadNextAsync();
string? token = firstPage.ContinuationToken;   // trả token này cho client của Web API (null = hết dữ liệu)

// Lần sau client gửi token lên:
using FeedIterator<Product> next = container.GetItemQueryIterator<Product>(query, token, options);
FeedResponse<Product> nextPage = await next.ReadNextAsync();
```
- Trang lớn → ít round-trip; trang nhỏ → ít tốn bộ nhớ.
- Continuation token mã hoá trạng thái query nội bộ → giữ cẩn thận.
- Phân trang kiểu `OFFSET 100 LIMIT 50` cũng có, nhưng **càng về sau càng tốn RU** (vẫn phải quét phần bị bỏ qua) → ưu tiên continuation token.

---

## 6. Projection nâng cao và `VALUE`

Tạo hình kết quả ngay trong query (đổi tên, tính field mới):
```sql
SELECT VALUE {
    "productId":   p.id,
    "productName": p.name,
    "currentPrice": p.price,
    "isAvailable": p.quantity > 0,
    "category":    p.categoryId
}
FROM products p
WHERE p.categoryId = @category
```

`VALUE` → trả **giá trị trần**, không bọc trong object:
```sql
SELECT VALUE p.name FROM products p WHERE p.categoryId = "electronics"
-- ["Smart Speaker", "Wireless Headphones", "Laptop"]

SELECT p.name FROM products p ...
-- [{"name": "Smart Speaker"}, {"name": "Wireless Headphones"}, ...]
```

---

## 7. Aggregate

`COUNT`, `SUM`, `AVG`, `MIN`, `MAX` (+ `GROUP BY`). Aggregate **quét mọi item khớp** → nhớ lọc trước.

```sql
SELECT VALUE COUNT(1) FROM products p WHERE p.categoryId = "electronics"
-- [42]
```
```csharp
var query = new QueryDefinition("""
    SELECT COUNT(1) AS totalProducts, AVG(p.price) AS averagePrice,
           MIN(p.price) AS minPrice, MAX(p.price) AS maxPrice
    FROM products p
    WHERE p.categoryId = @category
    """)
    .WithParameter("@category", "electronics");

using FeedIterator<ProductStats> iterator = container.GetItemQueryIterator<ProductStats>(
    query, requestOptions: new QueryRequestOptions { PartitionKey = new PartitionKey("electronics") });

ProductStats? stats = null;
while (iterator.HasMoreResults)
    foreach (ProductStats row in await iterator.ReadNextAsync())
        stats = row;                       // aggregate chỉ trả 1 dòng

record ProductStats(int TotalProducts, double AveragePrice, double MinPrice, double MaxPrice);
```
```sql
-- Đếm theo category
SELECT p.categoryId, COUNT(1) AS total FROM products p GROUP BY p.categoryId
```

---

## 8. Query trên mảng

```sql
-- Item có "wifi" trong mảng features?
SELECT * FROM products p WHERE ARRAY_CONTAINS(p.features, "wifi")

-- JOIN ... IN: "trải phẳng" mảng → mỗi phần tử thành 1 dòng
SELECT p.name, f AS feature
FROM products p
JOIN f IN p.features
WHERE f IN ("wifi", "bluetooth")
```
> ⚠️ `JOIN` trong Cosmos là **self-join trong 1 document** (item × phần tử mảng), **không** join giữa 2 container hay 2 document.

Bổ sung: `ARRAY_LENGTH(p.features)`, subquery `EXISTS(SELECT VALUE f FROM f IN p.features WHERE f = "wifi")`.

---

## 9. Theo dõi RU của query

```csharp
using FeedIterator<Product> iterator = container.GetItemQueryIterator<Product>(
    query, requestOptions: new QueryRequestOptions { PartitionKey = new PartitionKey("electronics") });

double totalRus = 0;
int count = 0;
while (iterator.HasMoreResults)
{
    FeedResponse<Product> page = await iterator.ReadNextAsync();
    totalRus += page.RequestCharge;
    count += page.Count;
}
Console.WriteLine($"{count} items, {totalRus:F2} RU");
```
> Query nhiều trang → RU phải **cộng dồn từng trang**.

### 5 chiến lược giảm RU khi query
1. **Lọc sớm** – điều kiện thu hẹp nhiều nhất.
2. **Chỉ lấy field cần** (projection).
3. **Dùng partition key** → single-partition.
4. **`TOP N`** khi không cần hết kết quả.
5. **Indexing policy** phù hợp với kiểu query.

---

## ⚠️ Bẫy đề thi
- Input từ người dùng → **parameterized query** (không nối chuỗi).
- Query tốn RU vì cross-partition → truyền `PartitionKey`. .NET không cần bật cờ cross-partition (nếu đề dùng Python thì cần `enable_cross_partition_query=True`).
- Muốn mảng chuỗi `["a","b"]` thay vì `[{"name":"a"}]` → `SELECT VALUE`.
- Lọc theo phần tử mảng → `ARRAY_CONTAINS` hoặc `JOIN x IN c.arr`.
- Phân trang hiệu quả cho Web API → **continuation token** (không phải OFFSET lớn).
- Biết `id` + PK → **point read**, không query.

## ✅ Tự kiểm tra
- [ ] Viết query tham số lọc theo category + khoảng giá, chạy single-partition.
- [ ] Viết query `SELECT VALUE` trả mảng tên.
- [ ] Viết aggregate COUNT/AVG theo category.
- [ ] Viết JOIN trên mảng `features`.
- [ ] Viết vòng lặp `HasMoreResults` / `ReadNextAsync()` cộng dồn RU.
