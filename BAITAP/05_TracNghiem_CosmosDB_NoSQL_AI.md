# Bài tập trắc nghiệm – Develop AI Solutions with Azure Cosmos DB for NoSQL

> 30 câu: **Câu 1–20 cơ bản**, **Câu 21–30 nâng cao**. Mỗi câu 1 đáp án đúng.
> Làm xong mới kéo xuống phần **Đáp án & giải thích**.
> Phần thực hành viết lệnh `az` nằm ở file `06_Viet_Code_az_CosmosDB_NoSQL_AI.md`.

---

## PHẦN A – CƠ BẢN (câu 1–20)

**Câu 1.** Ngôn ngữ truy vấn chính của Azure Cosmos DB for NoSQL là gì?
A. MongoDB query language
B. Cú pháp giống SQL trên dữ liệu JSON
C. Gremlin
D. KQL

**Câu 2.** Đơn vị đo chi phí xử lý (đọc/ghi/query) trong Cosmos DB là gì?
A. DTU
B. Request Unit (RU)
C. vCore
D. IOPS

**Câu 3.** Tiêu chí nào là tốt nhất khi chọn partition key?
A. Giá trị ít thay đổi, chỉ có vài giá trị
B. Cardinality cao, phân phối request và dữ liệu đều
C. Luôn dùng `/id`
D. Luôn dùng timestamp

**Câu 4.** Hàm nào dùng để tính độ tương đồng giữa hai vector trong truy vấn NoSQL?
A. `ARRAY_CONTAINS`
B. `VectorDistance`
C. `ST_DISTANCE`
D. `CosineSim`

**Câu 5.** Các loại vector index được hỗ trợ trong Cosmos DB for NoSQL là gì?
A. `hash`, `range`, `spatial`
B. `flat`, `quantizedFlat`, `diskANN`
C. `hnsw`, `ivf`, `pq`
D. `btree`, `bitmap`

**Câu 6.** Container policy nào khai báo path, kiểu dữ liệu, số chiều và hàm khoảng cách của vector?
A. Indexing policy
B. Vector embedding policy
C. Conflict resolution policy
D. Unique key policy

**Câu 7.** Hàm khoảng cách nào được hỗ trợ cho vector?
A. `cosine`, `dotproduct`, `euclidean`
B. `hamming`, `jaccard`
C. `manhattan` duy nhất
D. `levenshtein`

**Câu 8.** Trước khi dùng vector search trên một account Cosmos DB mới, cần làm gì?
A. Không cần gì, luôn bật sẵn
B. Bật capability `EnableNoSQLVectorSearch` cho account
C. Nâng lên tier Premium
D. Bật Synapse Link

**Câu 9.** Mẫu RAG (Retrieval-Augmented Generation) hoạt động theo trình tự nào?
A. Gọi LLM, sau đó mới tìm dữ liệu
B. Tạo embedding cho câu hỏi, truy xuất tài liệu liên quan từ DB, đưa vào prompt, rồi gọi LLM
C. Fine-tune model mỗi lần có câu hỏi
D. Chỉ dùng cache của LLM

**Câu 10.** Model embedding nào của Azure OpenAI thường dùng để tạo vector (mặc định 1536 chiều)?
A. `gpt-4o`
B. `text-embedding-3-small`
C. `whisper`
D. `dall-e-3`

**Câu 11.** Với ứng dụng chatbot lưu lịch sử hội thoại trong Cosmos DB, partition key hợp lý nhất là?
A. `/messageId`
B. `/sessionId` (hoặc `/userId`)
C. `/timestamp`
D. Một giá trị cố định

**Câu 12.** Cosmos DB có bao nhiêu mức consistency và mức mặc định khi tạo account là gì?
A. 3 mức, mặc định Strong
B. 5 mức, mặc định Session
C. 5 mức, mặc định Eventual
D. 2 mức, mặc định Bounded staleness

**Câu 13.** Muốn tự động xoá dữ liệu cache/chat cũ sau một khoảng thời gian, dùng tính năng nào?
A. Change feed
B. Time to Live (TTL)
C. Stored procedure
D. Unique key

**Câu 14.** Change feed thường được dùng trong ứng dụng AI để làm gì?
A. Tự động tạo embedding khi có document mới/cập nhật (ví dụ qua Azure Functions trigger)
B. Thay thế indexing policy
C. Tăng RU/s
D. Mã hoá dữ liệu

**Câu 15.** Cách xác thực khuyến nghị cho ứng dụng truy cập data plane của Cosmos DB là gì?
A. Primary key đặt trong code
B. Microsoft Entra ID (managed identity) cùng RBAC, ví dụ role `Cosmos DB Built-in Data Contributor`
C. Chia sẻ connection string qua email
D. Tắt xác thực

**Câu 16.** Để tìm kiếm full-text trong truy vấn NoSQL, dùng hàm nào?
A. `CONTAINS` duy nhất
B. `FullTextContains` (cần full text policy và full text index)
C. `LIKE '%x%'` là cách duy nhất
D. `MATCH`

**Câu 17.** Chế độ capacity nào phù hợp cho môi trường dev/test hoặc tải thưa, khó dự đoán?
A. Serverless
B. Dedicated gateway
C. Multi-region write bắt buộc
D. Reserved capacity 3 năm

**Câu 18.** Semantic cache cho LLM trong Cosmos DB hoạt động thế nào?
A. Lưu embedding của prompt kèm câu trả lời; prompt mới gần giống (VectorDistance trong ngưỡng) thì trả lại câu trả lời cũ, không gọi LLM
B. Lưu key chính xác của prompt dạng chuỗi và chỉ khớp tuyệt đối
C. Cache phía trình duyệt
D. Tăng context window của LLM

**Câu 19.** Truy vấn vector search cần mệnh đề nào để giới hạn số kết quả và tránh quét tốn RU?
A. `SELECT TOP N ... ORDER BY VectorDistance(...)`
B. `GROUP BY`
C. `JOIN` với chính nó
D. `OFFSET 0 LIMIT 100000`

**Câu 20.** Thao tác nào rẻ nhất (thường ~1 RU cho item 1 KB)?
A. Cross-partition query không filter
B. Point read theo `id` và partition key
C. Query có `ORDER BY` trên mọi path
D. Full scan

---

## PHẦN B – NÂNG CAO (câu 21–30)

**Câu 21.** Hybrid search kết hợp vector và full-text trong NoSQL dùng cú pháp nào?
A. `ORDER BY RANK RRF(VectorDistance(c.embedding, @q), FullTextScore(c.content, "từ khoá"))`
B. `ORDER BY VectorDistance + FullTextScore`
C. `UNION` hai truy vấn bằng tay
D. `GROUP BY RRF`

**Câu 22.** Dataset có hàng trăm nghìn đến hàng triệu vector, cần độ trễ thấp và RU hợp lý. Vector index nào phù hợp nhất?
A. `flat`
B. `diskANN`
C. Không cần vector index
D. `range`

**Câu 23.** Ứng dụng multi-tenant thực hiện vector search, mỗi truy vấn chỉ cần dữ liệu của một tenant. Cách tối ưu RU là gì?
A. Truy vấn cross-partition không filter, rồi lọc ở ứng dụng
B. Thêm `WHERE c.tenantId = @tenant` và dùng `tenantId` (hoặc hierarchical partition key chứa tenantId) làm partition key để query nằm trong ít partition
C. Tạo một account riêng cho mỗi câu hỏi
D. Tăng chiều vector

**Câu 24.** Hierarchical partition key (tối đa 3 cấp, ví dụ `/tenantId`, `/userId`, `/sessionId`) giải quyết bài toán nào?
A. Cho phép transaction giữa các account
B. Tránh hot partition và giới hạn 20 GB của logical partition khi một giá trị key (như tenant lớn) có quá nhiều dữ liệu
C. Thay thế indexing policy
D. Giảm số chiều vector

**Câu 25.** Giới hạn nào đúng với một logical partition?
A. Tối đa 20 GB dữ liệu
B. Không giới hạn dung lượng
C. Tối đa 1 TB
D. Tối đa 1 GB

**Câu 26.** SDK nhận lỗi HTTP 429 (Request rate too large). Xử lý đúng là gì?
A. Bỏ qua lỗi
B. Dựa vào `retry-after` để retry (SDK có retry mặc định), đồng thời xem xét tăng RU/s, bật autoscale hoặc giảm chi phí query
C. Đổi sang Strong consistency
D. Xoá container

**Câu 27.** Về indexing policy cho container có thuộc tính vector `/embedding`, khuyến nghị là gì?
A. Để vector trong `includedPaths` mặc định cùng mọi path khác
B. Thêm `/embedding/*` vào `excludedPaths` của range index và chỉ khai báo trong `vectorIndexes`, để giảm RU ghi và độ trễ
C. Xoá toàn bộ index
D. Dùng `indexingMode: none` cho mọi container

**Câu 28.** Query vector dùng `cosine` trả về score. Nhận định nào đúng?
A. Score càng thấp càng giống
B. Với cosine, score càng cao càng tương đồng; kết quả nên sắp xếp theo `ORDER BY VectorDistance(...)` để lấy các item gần nhất trước
C. Score luôn bằng 0
D. Score không có ý nghĩa

**Câu 29.** Account multi-region write, hai region ghi cùng một item gây xung đột. Chính sách mặc định giải quyết xung đột là gì?
A. Xoá item
B. Last Write Wins (LWW) dựa trên `_ts` (hoặc path tuỳ chỉnh)
C. Luôn giữ bản ở region đọc
D. Từ chối cả hai

**Câu 30.** Yêu cầu bảo mật: chỉ dùng Entra ID, không cho dùng key. Cấu hình nào đúng?
A. Đặt `disableLocalAuth = true` cho account, gán SQL role assignment (data plane) cho identity của ứng dụng
B. Xoay key hằng ngày
C. Chỉ dùng read-only key
D. Mở firewall cho mọi IP

---
---

## Đáp án & giải thích

| Câu | Đáp án | Giải thích ngắn |
|---|---|---|
| 1 | B | NoSQL API dùng cú pháp SQL trên JSON. |
| 2 | B | RU gộp chi phí CPU, bộ nhớ, IOPS cho mỗi thao tác. |
| 3 | B | Cardinality cao và phân phối đều tránh hot partition. |
| 4 | B | `VectorDistance(c.embedding, @queryVector)`. |
| 5 | B | `flat`, `quantizedFlat`, `diskANN`. |
| 6 | B | Vector embedding policy khai báo path, dataType, dimensions, distanceFunction. |
| 7 | A | `cosine`, `dotproduct`, `euclidean`. |
| 8 | B | Bật capability `EnableNoSQLVectorSearch` trên account. |
| 9 | B | Embedding câu hỏi, retrieve, augment prompt, generate. |
| 10 | B | `text-embedding-3-small` (1536 chiều mặc định); `text-embedding-3-large` là 3072. |
| 11 | B | Truy vấn lịch sử thường theo phiên/người dùng nên phân vùng theo `sessionId` hoặc `userId`. |
| 12 | B | Strong, Bounded staleness, Session, Consistent prefix, Eventual; mặc định Session. |
| 13 | B | TTL (`defaultTimeToLive` ở container, hoặc `ttl` ở item). |
| 14 | A | Change feed kích hoạt pipeline tạo/cập nhật embedding. |
| 15 | B | Managed identity + RBAC, tránh dùng key trong code. |
| 16 | B | `FullTextContains`, `FullTextScore` cần full text policy và full text index. |
| 17 | A | Serverless trả tiền theo RU tiêu thụ, phù hợp tải thưa. |
| 18 | A | So khớp ngữ nghĩa bằng VectorDistance với ngưỡng, bỏ qua gọi LLM nếu trúng cache. |
| 19 | A | Vector search cần `TOP N` cùng `ORDER BY VectorDistance`. |
| 20 | B | Point read là thao tác rẻ nhất. |
| 21 | A | `ORDER BY RANK RRF(...)` dùng Reciprocal Rank Fusion kết hợp các điểm số. |
| 22 | B | diskANN dành cho quy mô lớn, độ trễ thấp. `flat` là brute force, chỉ hợp dữ liệu nhỏ. |
| 23 | B | Filter theo partition key giới hạn phạm vi query, giảm RU. |
| 24 | B | Hierarchical partition key chia nhỏ tenant lớn thành nhiều logical partition. |
| 25 | A | Một logical partition tối đa 20 GB. |
| 26 | B | Tôn trọng `retry-after`, tăng RU/autoscale hoặc tối ưu query. |
| 27 | B | Exclude path vector khỏi range index, chỉ index bằng vector index. |
| 28 | B | Cosine: càng cao càng giống; `ORDER BY VectorDistance` trả item gần nhất trước. |
| 29 | B | Mặc định LWW dựa trên `_ts`. |
| 30 | A | Tắt local auth và dùng data plane RBAC (`az cosmosdb sql role assignment`). |
