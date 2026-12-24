# Quiz – Azure Cosmos DB for NoSQL (40 câu)

> Phần A–C: kiến thức cơ bản (Bài 1–3). Phần D: lab/vector. Phần E: nâng cao.
> Làm hết rồi mới mở đáp án. Mục tiêu **≥ 34/40 (85%)**. Sai câu nào → quay lại bài ghi trong ngoặc.

---

## Phần A – Tổng quan (Bài 1)

**1.** Cấu hình nào được đặt ở cấp **account**?
A. Consistency level mặc định  B. Partition key  C. Indexing policy  D. TTL của item

**2.** App lưu dữ liệu theo người dùng, query chủ yếu "lấy dữ liệu của user X". Partition key tốt nhất?
A. `/isActive`  B. `/createdDate`  C. `/country`  D. `/userId`

**3.** Container đang chạy dùng partition key sai. Cách sửa?
A. Gọi `ReplaceContainerAsync` đổi partition key  B. Sửa trên Portal  C. Tạo container mới với PK mới và chuyển dữ liệu  D. Đổi indexing policy

**4.** Autoscale với max 6.000 RU/s. Throughput thấp nhất hệ thống scale xuống là?
A. 400  B. 600  C. 1.000  D. 0

**5.** Database dùng shared throughput có thể chia cho tối đa bao nhiêu container?
A. 25  B. 10  C. 5  D. Không giới hạn

**6.** Thuộc tính hệ thống nào dùng cho optimistic concurrency?
A. `_rid`  B. `_ts`  C. `_self`  D. `_etag`

**7.** Phát biểu nào **đúng** về `id`?
A. SDK tự sinh nếu bỏ trống  B. Phải duy nhất trong cả account  C. `id` + partition key xác định duy nhất 1 item trong container  D. Là số nguyên tự tăng

**8.** Thao tác nào rẻ nhất cho 1 item 1 KB?
A. Query `WHERE c.id = @id`  B. Point read  C. Upsert  D. Cross-partition query

**9.** Yếu tố nào **không** làm tăng RU?
A. Dùng parameterized query  B. Consistency Strong  C. Item lớn hơn  D. Cross-partition query

**10.** Header chứa chi phí RU của một request?
A. `x-ms-activity-id`  B. `etag`  C. `x-ms-session-token`  D. `x-ms-request-charge`

## Phần B – SDK (Bài 2)

**11.** App ASP.NET Core tạo `CosmosClient` mới trong mỗi request và bị chậm. Cách sửa?
A. Tăng RU  B. Dùng account key  C. Tạo `CosmosClient` 1 lần lúc khởi động và dùng lại  D. Đổi sang serverless

**12.** App chạy trên Azure Container Apps, yêu cầu không lưu secret. Cách xác thực?
A. Connection string trong biến môi trường  B. Managed identity + `DefaultAzureCredential` + RBAC role  C. Account key trong Key Vault  D. Resource token

**13.** Role tối thiểu để app chỉ **đọc** item?
A. Cosmos DB Built-in Data Reader  B. Cosmos DB Built-in Data Contributor  C. Owner  D. Cosmos DB Account Reader Role

**14.** `database.GetContainer("abc")` khi container `abc` không tồn tại sẽ:
A. Ném lỗi 404 ngay  B. Tự tạo container  C. Trả về null  D. Trả về handle, lỗi chỉ xảy ra khi thực hiện thao tác

**15.** Script khởi tạo chạy mỗi lần deploy, không được lỗi nếu tài nguyên đã có. Dùng?
A. `CreateDatabaseAsync`  B. `GetDatabase`  C. `CreateDatabaseIfNotExistsAsync`  D. `ReplaceThroughputAsync`

**16.** Cần **đảm bảo** item là mới, nếu trùng thì báo lỗi. Dùng?
A. `UpsertItemAsync`  B. `CreateItemAsync`  C. `ReplaceItemAsync`  D. `PatchItemAsync`

**17.** `ReplaceItemAsync` với `IfMatchEtag` nhận lỗi gì nếu item đã bị process khác sửa?
A. 412  B. 409  C. 404  D. 429

**18.** `ReadItemAsync` cho item không tồn tại sẽ?
A. Ném `CosmosException` với `StatusCode` 409  B. Không ném, trả null  C. Ném `CosmosException` với `StatusCode` 412  D. Ném `CosmosException` với `StatusCode` 404

**19.** `DeleteItemAsync` cần tham số gì?
A. Chỉ `id`  B. Chỉ partition key  C. `id` và partition key  D. `_rid`

**20.** Giá trị nào nên log kèm lỗi để gửi Azure Support?
A. `_ts`  B. `x-ms-activity-id`  C. Account key  D. `_self`

## Phần C – Query (Bài 3)

**21.** Lý do chính dùng parameterized query? (chọn 2)
A. Chống injection  B. Tự động single-partition  C. Cho phép cache query plan  D. Bỏ được index

**22.** Với .NET SDK, query không có partition key trong filter và không truyền `PartitionKey` thì?
A. Ném lỗi 400  B. Trả về rỗng  C. Chỉ chạy trên partition đầu tiên  D. SDK tự chạy cross-partition trên mọi partition

**23.** Query nào trả về `["Speaker", "Laptop"]`?
A. `SELECT p.name FROM p`  B. `SELECT * FROM p`  C. `SELECT VALUE p.name FROM p`  D. `SELECT DISTINCT p FROM p`

**24.** Lọc item có `"wifi"` trong mảng `features`?
A. `WHERE p.features = "wifi"`  B. `WHERE ARRAY_CONTAINS(p.features, "wifi")`  C. `WHERE CONTAINS(p.features, "wifi")`  D. `WHERE "wifi" IN p`

**25.** `JOIN` trong Cosmos DB for NoSQL dùng để?
A. Trải phẳng mảng bên trong 1 document  B. Join 2 document  C. Join 2 container  D. Join với Azure SQL

**26.** Web API cần trả từng trang 50 item và cho client lấy trang tiếp theo hiệu quả. Cách tốt nhất?
A. `OFFSET n LIMIT 50` với n tăng dần  B. `TOP 50` rồi lọc `id > lastId`, không cần gì thêm  C. Lấy hết rồi cắt ở app  D. `MaxItemCount = 50` + continuation token

**27.** Query nhiều trang, tổng RU tính thế nào?
A. Lấy RU trang cuối  B. RU trang đầu × số trang  C. Cộng `x-ms-request-charge` của từng trang  D. Không đo được

**28.** Cách nào **không** giúp giảm RU của query?
A. Projection chỉ lấy field cần  B. Thêm `ORDER BY` trên query cross-partition  C. `TOP N`  D. Lọc theo partition key

## Phần D – Vector search & lab

**29.** Query vector search đúng mẫu là?
A. `SELECT * FROM c ORDER BY VectorDistance(c.embedding, @v)`
B. `SELECT TOP 5 c.id, VectorDistance(c.embedding, @v) AS s FROM c ORDER BY VectorDistance(c.embedding, @v)`
C. `SELECT TOP 5 c.id FROM c WHERE c.embedding = @v`
D. `SELECT c.id FROM c ORDER BY c.embedding DESC`

**30.** Embedding 1536 chiều, dữ liệu vài triệu chunk, cần latency thấp. Vector index?
A. `flat`  B. `quantizedFlat`  C. Không cần index  D. `diskANN`

**31.** Vì sao `flat` không dùng được cho embedding 1536 chiều?
A. flat chỉ hỗ trợ euclidean  B. flat cần ≥ 1.000 vector  C. flat tối đa 505 chiều  D. flat chỉ hỗ trợ int8

**32.** Vì sao nên exclude `/embedding/*` khỏi `includedPaths` thông thường?
A. Bắt buộc, nếu không sẽ lỗi  B. Giảm RU ghi, vì index range cho mảng lớn là vô ích  C. Để vector index hoạt động nhanh hơn khi đọc  D. Để giảm kích thước item

**33.** Với `distanceFunction: cosine`, kết quả nào giống query nhất?
A. Score lớn nhất  B. Score nhỏ nhất  C. Score gần 0 nhất  D. Score âm

**34.** Change feed mặc định (latest version) **không** ghi nhận thao tác nào?
A. Insert  B. Update  C. Upsert  D. Delete

**35.** Handler change feed sinh embedding rồi update lại chính item → handler chạy liên tục. Cách sửa tốt nhất?
A. Tắt change feed  B. Tăng RU  C. Lưu hash của content, chỉ embed lại khi hash thay đổi  D. Dùng consistency Strong

## Phần E – Nâng cao

**36.** Chat app: user phải luôn thấy tin nhắn mình vừa gửi, muốn chi phí thấp. Consistency?
A. Strong  B. Session  C. Bounded Staleness  D. Eventual

**37.** `SELECT * FROM c ORDER BY c.category ASC, c.createdAt DESC` báo lỗi. Cần làm gì?
A. Thêm composite index `(category ASC, createdAt DESC)`  B. Tăng RU  C. Đổi partition key  D. Dùng `SELECT VALUE`

**38.** Cần tìm tài liệu vừa theo nghĩa vừa khớp chính xác mã lỗi "ERR-4021". Giải pháp?
A. Chỉ vector search  B. `CONTAINS` + `LOWER`  C. Tăng dimensions  D. Hybrid search: `ORDER BY RANK RRF(VectorDistance(...), FullTextScore(...))`

**39.** Lịch sử chat cần tự xoá sau 7 ngày, không tốn công viết job. Dùng?
A. Change feed + delete  B. Stored procedure chạy hằng ngày  C. TTL (`DefaultTimeToLive = 604800`)  D. Autoscale

**40.** Nhận nhiều lỗi 429 dù Metrics cho thấy tổng RU dùng chỉ 30%. Nguyên nhân khả dĩ nhất?
A. Consistency quá yếu  B. Hot partition do partition key phân bố lệch  C. Thiếu vector index  D. Client dùng singleton

---

<details>
<summary><b>📌 ĐÁP ÁN + GIẢI THÍCH (bấm để mở)</b></summary>

| # | Đáp án | Giải thích | Ôn lại |
|---|---|---|---|
| 1 | A | Account: consistency mặc định, region, network. PK/indexing/TTL ở container | Bài 1 §1 |
| 2 | D | High cardinality + khớp query chính. Boolean/ngày/quốc gia → hot partition | Bài 1 §2 |
| 3 | C | PK **không đổi được** sau khi tạo | Bài 1 §2 |
| 4 | B | Autoscale chạy 10%–100% của max → 600 | Bài 1 §3 |
| 5 | A | Tối đa 25 container | Bài 1 §3 |
| 6 | D | `_etag` đổi mỗi lần item thay đổi | Bài 1 §4 |
| 7 | C | `id` bắt buộc, do bạn tự đặt, duy nhất **trong logical partition** | Bài 1 §4 |
| 8 | B | Point read ~1 RU | Bài 1 §5 |
| 9 | A | Tham số không làm tăng RU, còn giúp cache plan | Bài 1 §5, Bài 3 §3 |
| 10 | D | `x-ms-request-charge` | Bài 2 §8 |
| 11 | C | Singleton giữ connection pool + routing cache | Bài 2 §2 |
| 12 | B | Không secret → managed identity | Bài 2 §1 |
| 13 | A | Data Reader cho data plane. "Account Reader Role" là control plane, không đọc được item | Bài 2 §1 |
| 14 | D | Không gọi mạng, không kiểm tra tồn tại | Bài 2 §3 |
| 15 | C | Idempotent | Bài 2 §4 |
| 16 | B | `CreateItemAsync` trùng → 409 | Bài 2 §5 |
| 17 | A | 412 Precondition Failed | Bài 2 §5 |
| 18 | D | 404 | Bài 2 §6 |
| 19 | C | Cần `id` + PK để định tuyến | Bài 2 §7 |
| 20 | B | Activity ID định danh request | Bài 2 §8 |
| 21 | A, C | Không tự làm single-partition, không bỏ index | Bài 3 §3 |
| 22 | D | .NET tự fan-out; riêng SDK Python phải bật `enable_cross_partition_query=True` | Bài 3 §4 |
| 23 | C | `VALUE` bỏ lớp object | Bài 3 §6 |
| 24 | B | `CONTAINS` dành cho chuỗi | Bài 3 §8 |
| 25 | A | Self-join trong document | Bài 3 §8 |
| 26 | D | OFFSET lớn càng về sau càng đắt | Bài 3 §5 |
| 27 | C | Cộng dồn từng trang | Bài 3 §9 |
| 28 | B | ORDER BY cross-partition làm **tăng** chi phí | Bài 3 §5, §9 |
| 29 | B | Có TOP, không `SELECT *`, ORDER BY VectorDistance | Lab 2 §5 |
| 30 | D | Dữ liệu lớn + latency thấp → diskANN | Lab 3 §1 |
| 31 | C | Giới hạn 505 chiều | Lab 3 §1 |
| 32 | B | Không bắt buộc nhưng giảm RU ghi rất nhiều | Lab 2 §3, Advanced §1 |
| 33 | A | Cosine: càng lớn càng giống | Lab 2 §1 |
| 34 | D | Dùng soft delete + TTL | Lab 2 §8 |
| 35 | C | So hash để dừng vòng lặp | Bài tự luyện 6 |
| 36 | B | Session = read-your-own-writes, chi phí 1× | Advanced §2 |
| 37 | A | ORDER BY nhiều field cần composite index | Advanced §1 |
| 38 | D | Từ khoá chính xác + ngữ nghĩa → hybrid RRF | Advanced §4 |
| 39 | C | 7 × 24 × 3600 = 604.800 giây | Advanced §8 |
| 40 | B | 429 khi 1 physical partition vượt phần RU của nó | Advanced §9 |

**Chấm điểm:** 36–40: sẵn sàng · 30–35: ôn lại các câu sai · < 30: học lại 01-ly-thuyet + làm lại lab.
</details>
