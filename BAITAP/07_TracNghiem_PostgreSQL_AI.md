# Bài tập trắc nghiệm – Develop AI Solutions with Azure Database for PostgreSQL

> 30 câu: **Câu 1–20 cơ bản**, **Câu 21–30 nâng cao**. Mỗi câu 1 đáp án đúng.
> Làm xong mới kéo xuống phần **Đáp án & giải thích**.
> Phần thực hành viết lệnh `az` nằm ở file `08_Viet_Code_az_PostgreSQL_AI.md`.

---

## PHẦN A – CƠ BẢN (câu 1–20)

**Câu 1.** Extension nào thêm kiểu dữ liệu vector và tìm kiếm tương đồng vào PostgreSQL?
A. `pg_trgm`
B. `pgvector` (tên extension `vector`)
C. `postgis`
D. `hstore`

**Câu 2.** Trên Azure Database for PostgreSQL flexible server, trước khi `CREATE EXTENSION vector` cần làm gì?
A. Không cần gì
B. Thêm `vector` vào server parameter `azure.extensions` (allowlist)
C. Nâng lên tier Burstable
D. Tắt SSL

**Câu 3.** Câu lệnh SQL nào bật pgvector trong một database?
A. `INSTALL vector;`
B. `CREATE EXTENSION vector;`
C. `ENABLE EXTENSION vector;`
D. `LOAD vector;`

**Câu 4.** Toán tử nào tính **cosine distance** trong pgvector?
A. `<->`
B. `<=>`
C. `<#>`
D. `<@>`

**Câu 5.** Toán tử `<->` trong pgvector là gì?
A. Cosine distance
B. L2 (Euclidean) distance
C. Inner product âm
D. Hamming distance

**Câu 6.** Khai báo cột lưu embedding 1536 chiều đúng cú pháp?
A. `embedding vector(1536)`
B. `embedding float[1536]::vector`
C. `embedding embedding(1536)`
D. `embedding text(1536)`

**Câu 7.** pgvector hỗ trợ các loại chỉ mục xấp xỉ (ANN) nào?
A. `btree` và `hash`
B. `ivfflat` và `hnsw`
C. `gin` và `gist` duy nhất
D. `brin`

**Câu 8.** Khác biệt đúng giữa HNSW và IVFFlat?
A. HNSW thường cho cân bằng tốc độ và độ chính xác (recall) tốt hơn, build chậm hơn và tốn bộ nhớ hơn; IVFFlat cần có dữ liệu trước khi build để tạo cluster tốt
B. IVFFlat luôn chính xác tuyệt đối
C. HNSW chỉ dùng cho dữ liệu text
D. Hai loại giống hệt nhau

**Câu 9.** Extension `azure_ai` dùng để làm gì?
A. Sao lưu database
B. Gọi dịch vụ Azure AI (Azure OpenAI, Azure AI Language…) trực tiếp từ SQL
C. Tạo VNet
D. Giám sát CPU

**Câu 10.** Hàm nào trong `azure_ai` tạo embedding bằng Azure OpenAI ngay trong SQL?
A. `azure_openai.create_embeddings(deployment_name, input)`
B. `azure_ai.embed()`
C. `openai.embed_text()`
D. `pg_embed()`

**Câu 11.** Cấu hình endpoint Azure OpenAI cho `azure_ai` bằng cách nào?
A. `SELECT azure_ai.set_setting('azure_openai.endpoint', 'https://<tên>.openai.azure.com');`
B. Sửa file `postgresql.conf` trực tiếp
C. Biến môi trường trên client
D. `ALTER TABLE ... SET endpoint`

**Câu 12.** Trình tự đúng của RAG với PostgreSQL là gì?
A. Gọi LLM, sau đó mới truy vấn DB
B. Tạo embedding cho câu hỏi, truy vấn k tài liệu gần nhất bằng `ORDER BY embedding <=> $1 LIMIT k`, đưa vào prompt, gọi LLM
C. Fine-tune model cho mỗi câu hỏi
D. `SELECT *` toàn bộ bảng đưa vào prompt

**Câu 13.** Muốn có độ tương đồng cosine (càng cao càng giống) từ toán tử cosine distance, tính thế nào?
A. `embedding <=> q`
B. `1 - (embedding <=> q)`
C. `-(embedding <=> q) * 2`
D. `embedding <-> q`

**Câu 14.** Truy vấn vector search điển hình dùng index cần có mệnh đề nào?
A. `ORDER BY embedding <=> $1 LIMIT k`
B. `GROUP BY embedding`
C. `DISTINCT embedding`
D. `HAVING embedding > $1`

**Câu 15.** Tìm kiếm full-text trong PostgreSQL dùng những thành phần nào?
A. `tsvector`, `tsquery` và chỉ mục GIN
B. `LIKE '%x%'` là cách duy nhất
C. `jsonb_path_ops`
D. `pg_stat_statements`

**Câu 16.** Cách xác thực khuyến nghị thay vì chỉ dùng mật khẩu?
A. Dùng chung tài khoản admin cho mọi app
B. Microsoft Entra ID authentication
C. Tắt SSL
D. Hard-code mật khẩu trong mã

**Câu 17.** Để cho client từ Internet kết nối server PostgreSQL (kiểu public access), cần cấu hình gì?
A. Firewall rule cho dải IP của client
B. Không cần gì
C. Mở port 22
D. Cài agent

**Câu 18.** Vì sao phải chia văn bản dài thành các chunk trước khi tạo embedding?
A. Model embedding có giới hạn token đầu vào, và chunk nhỏ cho kết quả truy xuất sát nghĩa hơn
B. Để tăng kích thước dữ liệu
C. PostgreSQL không lưu được text dài
D. Bắt buộc bởi pgvector

**Câu 19.** Khi chèn vector có số chiều khác với khai báo cột `vector(1536)`, điều gì xảy ra?
A. PostgreSQL tự cắt hoặc đệm cho khớp
B. Lỗi: số chiều không khớp
C. Lưu bình thường nhưng bỏ qua index
D. Tự đổi kiểu cột

**Câu 20.** Model embedding và số chiều cột phải như thế nào?
A. Số chiều cột phải khớp số chiều đầu ra của model (ví dụ `text-embedding-3-small` mặc định 1536)
B. Cột luôn là 3 chiều
C. Không liên quan
D. Cột phải lớn gấp đôi

---

## PHẦN B – NÂNG CAO (câu 21–30)

**Câu 21.** Muốn tăng recall khi truy vấn qua HNSW index, điều chỉnh tham số nào ở thời điểm truy vấn?
A. `hnsw.ef_search` (tăng lên)
B. `work_mem` giảm xuống
C. `ivfflat.probes`
D. `max_connections`

**Câu 22.** Với IVFFlat, khuyến nghị chọn `lists` và `probes` thế nào?
A. `lists` xấp xỉ `rows/1000` (tới 1 triệu hàng) hoặc `sqrt(rows)` (trên 1 triệu), `probes` xấp xỉ `sqrt(lists)` làm điểm bắt đầu
B. `lists = 1`, `probes = 1000`
C. `lists` luôn bằng 100000
D. Không cần chỉnh

**Câu 23.** Embedding 3072 chiều (ví dụ `text-embedding-3-large` mặc định) không thể lập index HNSW/IVFFlat trực tiếp trên kiểu `vector` (giới hạn 2000 chiều có index). Giải pháp phù hợp?
A. Bỏ index, quét toàn bộ bảng
B. Rút gọn chiều khi tạo embedding (tham số `dimensions` của model), hoặc dùng `halfvec` (index tới 4000 chiều), hoặc index trên biểu thức đã ép kiểu
C. Đổi sang kiểu `text`
D. Chia vector thành nhiều hàng

**Câu 24.** Hybrid search (vector + full-text) trong SQL thường kết hợp kết quả bằng kỹ thuật nào?
A. Reciprocal Rank Fusion: tính `1/(k + rank)` cho từng danh sách rồi cộng điểm
B. Cộng trực tiếp cosine distance và `ts_rank` mà không chuẩn hoá
C. `UNION ALL` và lấy dòng đầu
D. `GROUP BY embedding`

**Câu 25.** Truy vấn vector có `WHERE tenant_id = 5` với HNSW index, đôi khi trả về ít hơn `LIMIT` kết quả vì filter áp dụng sau khi quét index. Cách giảm vấn đề?
A. Bật iterative index scan (pgvector 0.8+: `hnsw.iterative_scan`), dùng partial index hoặc partitioning theo tenant, hoặc tăng `hnsw.ef_search`
B. Tắt index
C. Tăng `max_connections`
D. Dùng `DISTINCT`

**Câu 26.** Với tập vector rất lớn (hàng chục triệu+), hạn chế chính của HNSW trong pgvector là gì, và giải pháp trên Azure?
A. HNSW tốn nhiều bộ nhớ; có thể dùng extension `pg_diskann` (DiskANN) có index lưu trên đĩa, tiết kiệm bộ nhớ hơn
B. HNSW không dùng được trên Azure
C. HNSW luôn nhanh hơn mọi phương án
D. Chỉ có cách là shard thủ công

**Câu 27.** Để rút ngắn thời gian build HNSW index trên bảng lớn, nên điều chỉnh gì?
A. Tăng `maintenance_work_mem` đủ chứa đồ thị và tăng `max_parallel_maintenance_workers`
B. Giảm `shared_buffers` về 0
C. Tắt autovacuum vĩnh viễn
D. Tăng `statement_timeout` về 1 giây

**Câu 28.** Ứng dụng dùng Entra ID để kết nối PostgreSQL. "Mật khẩu" truyền vào driver là gì?
A. Mật khẩu admin
B. Access token Microsoft Entra, lấy bằng `az account get-access-token --resource-type oss-rdbms` hoặc managed identity
C. Khoá API của OpenAI
D. Chuỗi rỗng

**Câu 29.** Truy vấn vector chạy chậm. Bạn cần xác nhận có dùng index hay không. Làm gì?
A. `EXPLAIN (ANALYZE, BUFFERS)` truy vấn, và kiểm tra operator class của index khớp toán tử (ví dụ `vector_cosine_ops` với `<=>`)
B. Khởi động lại server
C. Tăng số replica đọc
D. Xoá và tạo lại bảng

**Câu 30.** Về bảo mật khi dùng `azure_ai` với Azure OpenAI, cách làm tốt là gì?
A. Lưu API key trong `azure_ai.set_setting` mở cho mọi user
B. Ưu tiên managed identity; nếu dùng key thì chỉ role quản trị cài đặt (`azure_ai_settings_manager`) được xem/sửa, và cấp quyền hạn chế cho các user khác
C. In key ra log để dễ debug
D. Dùng chung một key cho mọi môi trường và commit vào git

---
---

## Đáp án & giải thích

| Câu | Đáp án | Giải thích ngắn |
|---|---|---|
| 1 | B | Extension `vector` của pgvector cung cấp kiểu `vector` và toán tử khoảng cách. |
| 2 | B | Azure yêu cầu allowlist extension qua `azure.extensions` trước khi `CREATE EXTENSION`. |
| 3 | B | `CREATE EXTENSION vector;` (sau khi đã allowlist). |
| 4 | B | `<=>` cosine distance. |
| 5 | B | `<->` L2; `<#>` là inner product âm; `<=>` cosine. |
| 6 | A | `vector(1536)`. |
| 7 | B | `ivfflat` và `hnsw`. |
| 8 | A | HNSW cho recall/tốc độ tốt hơn, đổi lại build chậm và tốn RAM; IVFFlat cần dữ liệu trước khi build. |
| 9 | B | `azure_ai` tích hợp Azure OpenAI, Azure AI Language… vào SQL. |
| 10 | A | `azure_openai.create_embeddings('<deployment>', 'text')`. |
| 11 | A | `azure_ai.set_setting('azure_openai.endpoint', ...)` và `azure_openai.subscription_key` (nếu dùng key). |
| 12 | B | Embedding câu hỏi, retrieve top-k, augment prompt, generate. |
| 13 | B | Cosine similarity = `1 - cosine distance`. |
| 14 | A | `ORDER BY embedding <=> $1 LIMIT k` mới dùng được ANN index. |
| 15 | A | `tsvector`/`tsquery` kèm GIN index. |
| 16 | B | Entra ID giảm rủi ro lộ mật khẩu, quản lý tập trung. |
| 17 | A | Public access cần firewall rule; hoặc dùng private access (VNet). |
| 18 | A | Giới hạn token đầu vào và độ chính xác truy xuất. |
| 19 | B | pgvector báo lỗi "expected N dimensions, not M". |
| 20 | A | Số chiều cột phải bằng số chiều output của model. |
| 21 | A | Tăng `hnsw.ef_search` để tăng recall, đổi lại chậm hơn. |
| 22 | A | Quy tắc khởi điểm từ tài liệu pgvector. |
| 23 | B | Index trên `vector` giới hạn 2000 chiều. Giảm chiều qua tham số `dimensions` của model hoặc dùng `halfvec` (tới 4000 chiều). |
| 24 | A | RRF dùng thứ hạng nên tránh phải chuẩn hoá hai thang điểm khác nhau. |
| 25 | A | Filter áp sau khi quét index nên có thể thiếu kết quả; iterative scan, partial index hoặc partition giúp ích. |
| 26 | A | `pg_diskann` giảm áp lực bộ nhớ cho tập rất lớn. |
| 27 | A | `maintenance_work_mem` đủ lớn và parallel maintenance workers tăng tốc build. |
| 28 | B | Token Entra (`--resource-type oss-rdbms`) dùng làm mật khẩu. |
| 29 | A | `EXPLAIN ANALYZE` cho thấy Index Scan hay Seq Scan; operator class phải khớp toán tử. |
| 30 | B | Ưu tiên managed identity; giới hạn quyền xem/sửa cài đặt chứa key. |
