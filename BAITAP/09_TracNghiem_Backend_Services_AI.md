# Bài tập trắc nghiệm – Integrate Backend Services for AI Solutions

> Phạm vi bộ bài tập này (mình tự xác định): tích hợp dịch vụ backend quanh ứng dụng AI trên Azure gồm **API Management làm AI gateway**, **Azure Functions**, **Service Bus / Event Grid / Event Hubs**, **Key Vault**, **managed identity**, **Azure OpenAI**, **Application Insights**.
> 30 câu: **Câu 1–20 cơ bản**, **Câu 21–30 nâng cao**. Mỗi câu 1 đáp án đúng.
> Làm xong mới kéo xuống phần **Đáp án & giải thích**.
> Phần thực hành `az` nằm ở file `10_Viet_Code_az_Backend_Services_AI.md`.

---

## PHẦN A – CƠ BẢN (câu 1–20)

**Câu 1.** Vai trò chính của Azure API Management (APIM) trong kiến trúc AI là gì?
A. Lưu trữ vector
B. Cổng (gateway) đứng trước các backend, áp dụng xác thực, giới hạn tốc độ, ghi log, định tuyến bằng policy
C. Huấn luyện model
D. Chạy container

**Câu 2.** Policy nào của APIM giới hạn số token mỗi phút cho các API Azure OpenAI?
A. `rate-limit`
B. `azure-openai-token-limit` (hoặc `llm-token-limit` cho API LLM nói chung)
C. `ip-filter`
D. `set-header`

**Câu 3.** Policy nào xuất metric về lượng token sử dụng sang Application Insights?
A. `azure-openai-emit-token-metric` (hoặc `llm-emit-token-metric`)
B. `log-to-eventhub` duy nhất
C. `trace`
D. `cache-store`

**Câu 4.** Cách an toàn nhất để APIM gọi Azure OpenAI mà không lưu API key là gì?
A. Hard-code key trong policy
B. Managed identity của APIM kèm policy `authentication-managed-identity` (resource `https://cognitiveservices.azure.com`)
C. Gửi key qua query string
D. Cho phép anonymous

**Câu 5.** Role RBAC nào cho phép một identity gọi (inference) Azure OpenAI?
A. `Reader`
B. `Cognitive Services OpenAI User`
C. `Owner`
D. `Storage Blob Data Reader`

**Câu 6.** Trigger nào KHÔNG phải là trigger phổ biến của Azure Functions?
A. HTTP
B. Service Bus queue/topic
C. Timer
D. Photoshop

**Câu 7.** Khác biệt đúng giữa Azure Service Bus và Azure Storage Queue?
A. Service Bus hỗ trợ topics/subscriptions, sessions, dead-letter queue, transactions; Storage Queue đơn giản và rẻ hơn
B. Storage Queue hỗ trợ topics, Service Bus thì không
C. Hai dịch vụ giống hệt nhau
D. Service Bus không có dead-letter

**Câu 8.** Dead-letter queue (DLQ) dùng để làm gì?
A. Lưu message không xử lý được (quá số lần giao hoặc hết hạn) để điều tra, không làm tắc queue chính
B. Tăng tốc xử lý
C. Mã hoá message
D. Nén message

**Câu 9.** Azure Event Grid phù hợp nhất cho tình huống nào?
A. Phản ứng với sự kiện (ví dụ blob mới được tạo) và định tuyến tới Function/Service Bus
B. Lưu CSDL quan hệ
C. Streaming hàng triệu sự kiện/giây để phân tích
D. Chạy batch ML

**Câu 10.** Azure Event Hubs phù hợp nhất cho tình huống nào?
A. Thu nhận luồng dữ liệu/telemetry với thông lượng rất cao
B. Gửi email
C. Lưu secret
D. Host website tĩnh

**Câu 11.** Dịch vụ nào lưu secret như API key, connection string một cách an toàn?
A. Azure Key Vault
B. Azure Table Storage
C. Azure CDN
D. Azure Advisor

**Câu 12.** Cách tham chiếu secret Key Vault từ app setting của Function App?
A. `@Microsoft.KeyVault(SecretUri=https://<vault>.vault.azure.net/secrets/<name>/)`
B. `keyvault://<name>`
C. `$(secret.name)`
D. Không thể tham chiếu

**Câu 13.** Sự khác nhau giữa system-assigned và user-assigned managed identity?
A. System-assigned gắn vòng đời với một resource; user-assigned là resource độc lập, dùng chung được cho nhiều resource
B. User-assigned chỉ dùng cho VM
C. System-assigned dùng được cho nhiều resource
D. Hai loại giống hệt

**Câu 14.** Lời gọi LLM mất rất lâu. Mẫu thiết kế API hợp lý là gì?
A. Giữ kết nối HTTP mở vài phút
B. Nhận yêu cầu, đẩy vào queue, trả `202 Accepted` kèm URL kiểm tra trạng thái, worker xử lý bất đồng bộ
C. Tăng timeout vô hạn
D. Chạy trên trình duyệt

**Câu 15.** Azure OpenAI trả HTTP 429. Client nên làm gì?
A. Gửi lại ngay lập tức liên tục
B. Tôn trọng header `Retry-After`, dùng exponential backoff kèm jitter
C. Bỏ qua mọi lỗi
D. Đổi sang HTTP 1.0

**Câu 16.** Application Insights giúp gì cho ứng dụng AI nhiều dịch vụ?
A. Distributed tracing, log, metric, truy vết lỗi và độ trễ xuyên các dịch vụ
B. Lưu vector
C. Build container
D. Quản lý DNS

**Câu 17.** Durable Functions phù hợp nhất cho nhu cầu nào?
A. Điều phối quy trình nhiều bước có trạng thái (chaining, fan-out/fan-in, chờ phê duyệt của con người)
B. Phục vụ file tĩnh
C. Lưu trữ blob
D. Quản lý secret

**Câu 18.** Giới hạn tốc độ theo từng subscription key của client trong APIM dùng policy nào?
A. `rate-limit-by-key` hoặc `quota-by-key`
B. `mock-response`
C. `rewrite-uri`
D. `validate-jwt` duy nhất

**Câu 19.** Service Bus giao message theo "at-least-once". Hệ quả thiết kế?
A. Handler phải idempotent vì một message có thể được xử lý nhiều lần
B. Không cần quan tâm
C. Message không bao giờ trùng
D. Chỉ giao tối đa một lần

**Câu 20.** Mục đích của APIM "product" và "subscription key"?
A. Nhóm API và cấp key cho từng client/đội để kiểm soát truy cập, hạn mức
B. Mã hoá đĩa
C. Tạo VNet
D. Cấp chứng chỉ TLS

---

## PHẦN B – NÂNG CAO (câu 21–30)

**Câu 21.** Cần phân tải qua nhiều deployment Azure OpenAI (ví dụ nhiều region) và failover khi hết quota. Cách làm trong APIM?
A. Một backend duy nhất
B. Tạo backend pool (load-balanced) gồm nhiều backend với priority/weight và cấu hình circuit breaker cho từng backend
C. Dùng DNS round-robin ngoài APIM
D. Nhân bản APIM thủ công

**Câu 22.** Circuit breaker của backend APIM hoạt động thế nào với lỗi 429/5xx từ Azure OpenAI?
A. Ngắt (trip) backend tạm thời khi vượt ngưỡng lỗi trong khoảng thời gian, tôn trọng `Retry-After` để chuyển sang backend khác trong pool
B. Xoá backend vĩnh viễn
C. Chỉ ghi log
D. Tăng quota tự động

**Câu 23.** Với `azure-openai-token-limit`, thuộc tính `estimate-prompt-tokens` ảnh hưởng gì?
A. `true`: APIM ước tính token prompt ngay khi nhận request để chặn sớm, trước khi gọi backend; `false`: chỉ tính theo usage trả về từ backend sau khi hoàn tất
B. Đổi model
C. Nén prompt
D. Tắt giới hạn

**Câu 24.** Cần xử lý message của cùng một cuộc hội thoại theo đúng thứ tự, trong khi vẫn xử lý song song nhiều hội thoại. Dùng gì?
A. Service Bus sessions (SessionId = conversationId)
B. Một Function instance duy nhất
C. Storage Queue
D. Xáo trộn thứ tự

**Câu 25.** Message độc (poison) liên tục làm Function lỗi. Cấu hình nào đúng?
A. Đặt `maxDeliveryCount` hợp lý để sau khi vượt số lần giao message vào DLQ, và có quy trình xử lý/replay DLQ
B. Đặt `maxDeliveryCount` vô hạn
C. Xoá queue
D. Bỏ qua lỗi trong code

**Câu 26.** Yêu cầu bảo mật: Azure OpenAI chỉ được truy cập qua mạng riêng. Cấu hình nào đúng?
A. Tắt public network access trên Azure OpenAI, tạo private endpoint (group `account`) và dùng VNet integration cho APIM/Functions để đi vào private endpoint
B. Mở firewall `0.0.0.0/0`
C. Dùng key dài hơn
D. Tắt TLS

**Câu 27.** Event Grid giao sự kiện tới handler theo đặc tính nào?
A. At-least-once, có retry theo chính sách và có thể cấu hình dead-letter ra blob storage
B. Exactly-once tuyệt đối
C. At-most-once, không retry
D. Chỉ giao khi handler rảnh

**Câu 28.** Quy tắc nào bắt buộc với code orchestrator của Durable Functions?
A. Phải deterministic: không gọi trực tiếp thời gian hiện tại, random, I/O; đưa các việc đó vào activity function (orchestrator được replay)
B. Phải dùng nhiều thread
C. Phải gọi HTTP trực tiếp
D. Phải ghi đĩa cục bộ

**Câu 29.** Với semantic caching của APIM cho Azure OpenAI, tăng `score-threshold` (khoảng cách thấp hơn, khắt khe hơn) dẫn tới điều gì?
A. Ít trúng cache hơn nhưng câu trả lời trùng khớp ngữ nghĩa chính xác hơn; ngưỡng quá lỏng có thể trả lời sai cho câu hỏi chỉ gần giống
B. Luôn trúng cache
C. Tắt cache
D. Đổi model embedding

**Câu 30.** Về logging prompt/completion qua APIM để audit, thực hành tốt là gì?
A. Log toàn bộ prompt/response nguyên văn, không giới hạn, kể cả dữ liệu cá nhân
B. Chỉ log metadata và token usage mặc định; nếu cần log nội dung thì lấy mẫu, che dữ liệu nhạy cảm, giới hạn quyền truy cập, kết hợp kiểm duyệt nội dung (ví dụ policy `llm-content-safety`)
C. Tắt hoàn toàn mọi log
D. Gửi log lên dịch vụ công khai

---
---

## Đáp án & giải thích

| Câu | Đáp án | Giải thích ngắn |
|---|---|---|
| 1 | B | APIM là gateway: xác thực, giới hạn, log, định tuyến bằng policy. |
| 2 | B | `azure-openai-token-limit` / `llm-token-limit` đặt `tokens-per-minute` theo `counter-key`. |
| 3 | A | `azure-openai-emit-token-metric` / `llm-emit-token-metric` đẩy metric token sang App Insights. |
| 4 | B | Managed identity + `authentication-managed-identity`, không cần lưu key. |
| 5 | B | `Cognitive Services OpenAI User` cho phép gọi inference. |
| 6 | D | HTTP, Service Bus, Timer, Event Grid, Queue… là trigger thật. |
| 7 | A | Service Bus giàu tính năng hơn (topic, session, DLQ, transaction). |
| 8 | A | DLQ giữ message lỗi/hết hạn để điều tra mà không chặn queue chính. |
| 9 | A | Event Grid là dịch vụ định tuyến sự kiện phản ứng (reactive). |
| 10 | A | Event Hubs dành cho streaming thông lượng lớn. |
| 11 | A | Key Vault lưu secret, key, certificate. |
| 12 | A | Cú pháp `@Microsoft.KeyVault(SecretUri=...)` (Function app cần identity có quyền đọc secret). |
| 13 | A | System-assigned gắn vòng đời resource; user-assigned dùng lại được. |
| 14 | B | Mẫu async request-reply: 202 + status endpoint + queue. |
| 15 | B | Dùng `Retry-After`, backoff luỹ thừa kèm jitter. |
| 16 | A | App Insights/Azure Monitor cho tracing và telemetry xuyên dịch vụ. |
| 17 | A | Durable Functions cho workflow có trạng thái: chaining, fan-out/fan-in, human interaction. |
| 18 | A | `rate-limit-by-key` / `quota-by-key`. |
| 19 | A | At-least-once nên handler phải idempotent. |
| 20 | A | Product gom API; subscription key cấp quyền và hạn mức theo client. |
| 21 | B | Backend pool + priority/weight + circuit breaker. |
| 22 | A | Breaker ngắt backend tạm thời khi vượt ngưỡng lỗi; pool chuyển sang backend khác. |
| 23 | A | `estimate-prompt-tokens=true` chặn sớm dựa trên ước tính; `false` dùng usage thật từ phản hồi. |
| 24 | A | Sessions giữ FIFO trong từng session, song song giữa các session. |
| 25 | A | Giới hạn `maxDeliveryCount` rồi vào DLQ, kèm quy trình replay. |
| 26 | A | Tắt public access + private endpoint + VNet integration. |
| 27 | A | At-least-once, có retry và dead-letter vào blob. |
| 28 | A | Orchestrator được replay nên phải deterministic. |
| 29 | A | Ngưỡng khắt khe hơn: ít hit hơn nhưng chính xác hơn; lỏng thì rủi ro trả sai. |
| 30 | B | Ưu tiên metadata, lấy mẫu, che dữ liệu nhạy cảm, phân quyền, kết hợp content safety. |
