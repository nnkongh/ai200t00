# Bài tập trắc nghiệm – Enhance AI Solutions with Azure Managed Redis

> 30 câu: **Câu 1–20 cơ bản**, **Câu 21–30 nâng cao**. Mỗi câu 1 đáp án đúng.
> Làm xong mới kéo xuống phần **Đáp án & giải thích**.
> Phần thực hành `az` nằm ở file `12_Viet_Code_az_Azure_Managed_Redis_AI.md`.
> Lưu ý: Azure Managed Redis là dịch vụ mới, tên tham số/tính năng còn thay đổi. Hãy đối chiếu tài liệu Microsoft Learn mới nhất khi thấy khác biệt.

---

## PHẦN A – CƠ BẢN (câu 1–20)

**Câu 1.** Azure Managed Redis là gì?
A. CSDL quan hệ trên đĩa
B. Dịch vụ Redis in-memory được quản lý trên Azure, dựa trên Redis Enterprise
C. Dịch vụ hàng đợi
D. Dịch vụ lưu trữ blob

**Câu 2.** Trong ứng dụng AI, Redis thường được dùng cho mục đích nào sau đây?
A. Cache phản hồi LLM, semantic cache, vector search, bộ nhớ hội thoại/phiên, rate limiting
B. Huấn luyện model
C. Lưu video lớn
D. Chạy container

**Câu 3.** Các nhóm SKU (tier) của Azure Managed Redis là gì?
A. Free, Shared, Dedicated
B. Memory Optimized, Balanced, Compute Optimized, Flash Optimized
C. Basic, Standard, Premium duy nhất
D. Hot, Cool, Archive

**Câu 4.** Module nào cung cấp Redis Query Engine (tìm kiếm, vector search)?
A. RedisBloom
B. RediSearch
C. RedisTimeSeries
D. RedisGraph

**Câu 5.** Module (ví dụ RediSearch) cần được cấu hình vào thời điểm nào?
A. Có thể thêm bất cứ lúc nào bằng `MODULE LOAD`
B. Khi tạo instance (không thêm được sau khi đã tạo)
C. Chỉ khi xoá instance
D. Không cần module

**Câu 6.** Lệnh Redis nào tạo index tìm kiếm/vector?
A. `FT.CREATE`
B. `INDEX.NEW`
C. `CREATE INDEX`
D. `VEC.ADD`

**Câu 7.** Các thuật toán vector index cơ bản trong Redis Query Engine?
A. `FLAT` và `HNSW`
B. `IVF` và `PQ`
C. `BTREE`
D. `LSH` duy nhất

**Câu 8.** Các metric khoảng cách vector được hỗ trợ?
A. `COSINE`, `L2`, `IP`
B. `JACCARD`
C. `HAMMING` duy nhất
D. `MANHATTAN` duy nhất

**Câu 9.** Cú pháp truy vấn KNN nào đúng?
A. `FT.SEARCH idx "*=>[KNN 5 @embedding $vec AS score]" PARAMS 2 vec <blob> SORTBY score DIALECT 2`
B. `FT.SEARCH idx "KNN 5 embedding"`
C. `GET idx KNN 5`
D. `SELECT TOP 5 FROM idx`

**Câu 10.** Vector được lưu trong Redis Hash dưới dạng nào?
A. Chuỗi JSON dạng text bắt buộc
B. Blob nhị phân (ví dụ mảng `float32` đóng gói bytes) hoặc mảng số trong JSON
C. Ảnh PNG
D. Không thể lưu vector

**Câu 11.** Semantic cache cho LLM hoạt động thế nào?
A. Chỉ khớp chuỗi prompt giống hệt từng ký tự
B. Lưu embedding của prompt và câu trả lời; prompt mới có độ tương đồng vượt ngưỡng thì trả câu trả lời đã lưu, không gọi LLM
C. Tăng kích thước context của LLM
D. Nén model

**Câu 12.** Lệnh nào đặt thời gian sống cho một key?
A. `EXPIRE key seconds`
B. `LIFETIME key`
C. `DELAY key`
D. `TTLSET key`

**Câu 13.** Cấu trúc dữ liệu nào phù hợp để lưu lịch sử hội thoại theo thứ tự thời gian?
A. Redis Streams hoặc List (kèm TTL cho phiên)
B. HyperLogLog
C. Bitmap
D. Geo

**Câu 14.** Mẫu cache-aside nghĩa là gì?
A. Ứng dụng kiểm tra cache trước; nếu miss thì đọc từ nguồn chính (DB/LLM), ghi lại vào cache rồi trả về
B. Luôn ghi cache trước, không bao giờ đọc nguồn
C. Cache tự động đồng bộ ngược về DB
D. Không dùng TTL

**Câu 15.** Cách xác thực với Azure Managed Redis là gì?
A. Chỉ anonymous
B. Access key hoặc Microsoft Entra ID
C. Chỉ chứng chỉ máy khách
D. Chỉ IP allowlist

**Câu 16.** Cổng TLS mặc định để kết nối Azure Managed Redis là?
A. 6379
B. 10000
C. 443
D. 1433

**Câu 17.** Rate limiting đơn giản theo người dùng bằng Redis dùng cặp lệnh nào?
A. `INCR key` kết hợp `EXPIRE key window`
B. `FLUSHALL`
C. `SUBSCRIBE`
D. `MULTI` không có lệnh nào khác

**Câu 18.** Pub/Sub của Redis phù hợp nhất cho việc gì?
A. Thông báo thời gian thực giữa các thành phần (không lưu trữ bền; subscriber offline sẽ bỏ lỡ)
B. Lưu trữ lâu dài
C. Truy vấn SQL
D. Huấn luyện embedding

**Câu 19.** Vì sao không nên dùng lệnh `KEYS *` ở môi trường production?
A. Nó chặn server khi quét toàn bộ keyspace; dùng `SCAN` thay thế
B. Nó xoá dữ liệu
C. Nó mã hoá dữ liệu
D. Nó không tồn tại

**Câu 20.** RedisJSON (module JSON) phù hợp khi nào?
A. Lưu và truy vấn tài liệu JSON lồng nhau, cập nhật từng phần bằng path
B. Chỉ lưu số nguyên
C. Chỉ lưu ảnh
D. Thay thế TLS

---

## PHẦN B – NÂNG CAO (câu 21–30)

**Câu 21.** Về clustering policy, điều nào đúng?
A. `OSSCluster` luôn bắt buộc cho RediSearch
B. `EnterpriseCluster` (một endpoint, proxy ẩn phân mảnh) hỗ trợ client không nhận biết cluster và là lựa chọn cần thiết cho các module như RediSearch; `OSSCluster` cần client hỗ trợ Redis Cluster API
C. Hai policy hoàn toàn như nhau
D. Clustering policy đổi được hằng giây

**Câu 22.** Với HNSW, tăng `EF_RUNTIME` thì kết quả?
A. Recall cao hơn nhưng độ trễ truy vấn tăng
B. Recall thấp hơn và nhanh hơn
C. Không ảnh hưởng
D. Index bị xoá

**Câu 23.** Ước lượng bộ nhớ cho 1 triệu vector `float32` 1536 chiều (chưa tính overhead index/metadata) xấp xỉ bao nhiêu?
A. ~6 MB
B. ~6 GB (1.000.000 × 1536 × 4 bytes)
C. ~600 GB
D. ~60 KB

**Câu 24.** Truy vấn vector chỉ trong dữ liệu của một tenant. Cách đúng trong Redis Query Engine?
A. Lọc ứng dụng sau khi lấy toàn bộ
B. Hybrid query: `(@tenant:{acme})=>[KNN 5 @embedding $vec AS score]` với `tenant` là trường TAG trong schema
C. Tạo một cluster cho mỗi truy vấn
D. Không thể

**Câu 25.** Triển khai semantic cache an toàn, điều nào quan trọng?
A. Dùng ngưỡng tương đồng cực lỏng cho nhiều lần trúng
B. Cô lập theo người dùng/tenant (tiền tố key hoặc trường filter), đặt TTL và ngưỡng khoảng cách hợp lý, có cơ chế vô hiệu hoá khi dữ liệu nguồn thay đổi
C. Cache cả dữ liệu cá nhân dùng chung cho mọi người
D. Không bao giờ đặt TTL

**Câu 26.** Active geo-replication của Azure Managed Redis cho phép gì và có ràng buộc nào?
A. Nhiều instance ở các region khác nhau cùng nhận ghi (active-active) và tự đồng bộ; yêu cầu EnterpriseCluster và eviction policy `NoEviction`
B. Chỉ đọc ở region phụ
C. Sao lưu sang blob
D. Mã hoá dữ liệu

**Câu 27.** Eviction policy `NoEviction` có nghĩa là gì khi bộ nhớ đầy?
A. Tự xoá key cũ nhất
B. Từ chối thao tác ghi mới (lỗi OOM) thay vì xoá dữ liệu
C. Tự thêm RAM
D. Xoá toàn bộ DB

**Câu 28.** Redis dùng làm kho vector chính hay chỉ là lớp tăng tốc? Nhận định nào hợp lý?
A. Luôn là nguồn dữ liệu duy nhất, không cần persistence
B. Thường dùng làm lớp tăng tốc/truy xuất độ trễ thấp; nếu cần độ bền, bật persistence (RDB/AOF) và vẫn nên có nguồn dữ liệu gốc để dựng lại index
C. Không bao giờ lưu được vector
D. Chỉ dùng cho file tĩnh

**Câu 29.** Cách tối ưu throughput khi ứng dụng gửi nhiều lệnh nhỏ?
A. Mở một kết nối mới cho mỗi lệnh
B. Dùng connection pooling/multiplexing và pipeline/batch lệnh để giảm số vòng round-trip
C. Tăng `maxmemory` về 0
D. Tắt TLS

**Câu 30.** Cấu hình bảo mật tốt nhất cho instance dùng bởi dịch vụ chạy trên Azure?
A. Dùng access key chung, mở public access
B. Dùng Microsoft Entra ID (managed identity), tắt xác thực bằng access key nếu có thể, dùng private endpoint, bắt buộc TLS
C. Chia sẻ key qua chat
D. Tắt TLS để nhanh hơn

---
---

## Đáp án & giải thích

| Câu | Đáp án | Giải thích ngắn |
|---|---|---|
| 1 | B | Azure Managed Redis là Redis in-memory được quản lý, dựa trên Redis Enterprise. |
| 2 | A | Cache, semantic cache, vector search, bộ nhớ phiên, rate limiting đều là use case phổ biến. |
| 3 | B | Memory Optimized, Balanced, Compute Optimized, Flash Optimized. |
| 4 | B | RediSearch (Redis Query Engine) cho tìm kiếm và vector search. |
| 5 | B | Module chọn lúc tạo instance; không thêm sau được. |
| 6 | A | `FT.CREATE` định nghĩa schema và index. |
| 7 | A | `FLAT` (brute-force, chính xác) và `HNSW` (xấp xỉ, nhanh). |
| 8 | A | `COSINE`, `L2`, `IP`. |
| 9 | A | `*=>[KNN k @field $vec AS alias]` kèm `PARAMS` và `DIALECT 2`. |
| 10 | B | Hash lưu blob bytes `float32`; JSON lưu mảng số. |
| 11 | B | So khớp ngữ nghĩa bằng vector similarity với ngưỡng. |
| 12 | A | `EXPIRE key seconds` (hoặc `SET key val EX seconds`). |
| 13 | A | Streams/List giữ thứ tự, kèm TTL cho phiên. |
| 14 | A | Kiểm tra cache, miss thì lấy từ nguồn rồi ghi lại cache. |
| 15 | B | Access key hoặc Entra ID. |
| 16 | B | Azure Managed Redis dùng cổng 10000 (TLS). |
| 17 | A | `INCR` + `EXPIRE` (hoặc script Lua) tạo cửa sổ đếm. |
| 18 | A | Pub/Sub không bền: subscriber offline bỏ lỡ tin. |
| 19 | A | `KEYS` chặn server; dùng `SCAN`. |
| 20 | A | RedisJSON lưu/cập nhật JSON lồng nhau theo path. |
| 21 | B | EnterpriseCluster: một endpoint, client thường dùng được; cần cho RediSearch. OSSCluster cần client cluster-aware. |
| 22 | A | `EF_RUNTIME` lớn: recall cao hơn, chậm hơn. |
| 23 | B | 1.000.000 × 1536 × 4 B ≈ 6,1 GB, chưa gồm overhead. |
| 24 | B | Dùng trường TAG và hybrid query kết hợp KNN. |
| 25 | B | Cô lập tenant, TTL, ngưỡng hợp lý và vô hiệu hoá cache khi dữ liệu đổi. |
| 26 | A | Active-active qua geo-replication; yêu cầu EnterpriseCluster và `NoEviction`. |
| 27 | B | `NoEviction`: ghi mới bị từ chối khi đầy bộ nhớ. |
| 28 | B | Redis thường là lớp truy xuất nhanh; cần bền thì bật persistence và giữ nguồn gốc. |
| 29 | B | Pooling/multiplexing và pipeline giảm round-trip. |
| 30 | B | Entra ID + private endpoint + TLS, hạn chế dùng access key. |
