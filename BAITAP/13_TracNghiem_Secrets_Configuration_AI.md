# Bài tập trắc nghiệm – Manage Application Secrets and Configuration for AI Solutions

> Phạm vi (mình tự xác định): **Azure Key Vault**, **Azure App Configuration** (key-value, label, feature flag, Key Vault reference, snapshot), **managed identity / DefaultAzureCredential**, tham chiếu secret trong Functions, Container Apps, AKS; xoay vòng key; audit.
> 30 câu: **Câu 1–20 cơ bản**, **Câu 21–30 nâng cao**. Mỗi câu 1 đáp án đúng.
> Làm xong mới kéo xuống phần **Đáp án & giải thích**.
> Phần thực hành `az` nằm ở file `14_Viet_Code_az_Secrets_Configuration_AI.md`.

---

## PHẦN A – CƠ BẢN (câu 1–20)

**Câu 1.** Vì sao không nên hard-code API key của Azure OpenAI trong mã nguồn hoặc commit vào git?
A. Vì key dễ bị lộ, khó xoay vòng và khó kiểm soát truy cập
B. Vì git không lưu được chuỗi dài
C. Vì key luôn hết hạn sau 1 ngày
D. Không có lý do

**Câu 2.** Azure Key Vault quản lý những loại đối tượng nào?
A. Secrets, keys, certificates
B. Chỉ secrets
C. Chỉ VM
D. Chỉ blob

**Câu 3.** Mô hình phân quyền được khuyến nghị cho Key Vault mới là gì?
A. Vault access policy
B. Azure RBAC (`--enable-rbac-authorization true`)
C. Shared access signature
D. Không phân quyền

**Câu 4.** Role nào cho phép ứng dụng **đọc** giá trị secret (không quản lý)?
A. `Key Vault Secrets User`
B. `Key Vault Administrator`
C. `Reader`
D. `Key Vault Contributor`

**Câu 5.** Role nào cho phép tạo/sửa/xoá secret?
A. `Key Vault Secrets Officer`
B. `Key Vault Secrets User`
C. `Monitoring Reader`
D. `Cognitive Services User`

**Câu 6.** Soft delete và purge protection của Key Vault khác nhau thế nào?
A. Soft delete giữ đối tượng đã xoá trong thời gian lưu giữ để khôi phục; purge protection ngăn xoá vĩnh viễn (purge) trước khi hết thời gian đó
B. Hai tính năng giống hệt nhau
C. Purge protection xoá ngay lập tức
D. Soft delete chỉ áp dụng cho certificate

**Câu 7.** `DefaultAzureCredential` hoạt động thế nào?
A. Thử lần lượt nhiều nguồn credential (biến môi trường, workload identity, managed identity, Azure CLI/IDE…), nên cùng một mã chạy được cả ở local và trên Azure
B. Chỉ dùng API key
C. Chỉ dùng mật khẩu
D. Chỉ dùng chứng chỉ

**Câu 8.** Lợi ích chính của managed identity?
A. Ứng dụng xác thực với dịch vụ Azure mà không cần lưu secret/mật khẩu trong mã hay cấu hình
B. Tăng tốc CPU
C. Giảm kích thước image
D. Tự động tạo VNet

**Câu 9.** Azure App Configuration dùng để làm gì?
A. Lưu tập trung cấu hình không nhạy cảm và feature flag của ứng dụng
B. Lưu video
C. Chạy container
D. Quản lý DNS

**Câu 10.** Label trong App Configuration thường dùng để làm gì?
A. Phân biệt giá trị cho từng môi trường (dev/staging/prod) với cùng một key
B. Mã hoá giá trị
C. Tăng tốc độ đọc
D. Đặt TTL

**Câu 11.** Key Vault reference trong App Configuration hoạt động thế nào?
A. App Configuration lưu **URI** của secret (content type riêng), còn giá trị thật nằm ở Key Vault; ứng dụng cần quyền cả hai nơi
B. Sao chép giá trị secret sang App Configuration
C. Mã hoá bằng base64
D. Tự xoay vòng secret

**Câu 12.** Feature flag hữu ích gì cho giải pháp AI?
A. Bật/tắt hoặc triển khai dần (theo phần trăm người dùng) một model/tính năng mới mà không cần deploy lại
B. Tăng quota token
C. Mã hoá prompt
D. Tạo embedding

**Câu 13.** Sentinel key trong App Configuration dùng để làm gì?
A. Một key đặc biệt; khi giá trị đổi thì ứng dụng mới làm mới toàn bộ cấu hình, tránh làm mới từng key rời rạc
B. Chặn ghi
C. Lưu secret
D. Thay thế label

**Câu 14.** Cú pháp tham chiếu Key Vault từ app setting của Azure Functions/App Service?
A. `@Microsoft.KeyVault(SecretUri=https://<vault>.vault.azure.net/secrets/<name>/)`
B. `kv://<name>`
C. `${vault.name}`
D. `secret:<name>`

**Câu 15.** Container Apps lấy secret từ Key Vault bằng cách nào?
A. Định nghĩa secret kiểu `keyvaultref:<secret-uri>,identityref:<identity>` rồi tham chiếu bằng `secretref:` trong biến môi trường
B. Copy giá trị vào Dockerfile
C. Dùng `--env-vars` plain text
D. Không hỗ trợ

**Câu 16.** Tham chiếu secret **không** ghi version (URI không có phần version) sẽ lấy gì?
A. Phiên bản mới nhất (latest)
B. Phiên bản đầu tiên
C. Lỗi
D. Phiên bản bất kỳ

**Câu 17.** Thuộc tính nào của secret giúp phát hiện sắp hết hạn để xoay vòng?
A. `expires` (ngày hết hạn) kết hợp sự kiện Event Grid `SecretNearExpiry`
B. `color`
C. `size`
D. `region`

**Câu 18.** Azure OpenAI có hai key (key1 và key2). Mục đích?
A. Xoay vòng không gián đoạn: chuyển ứng dụng sang key2, rồi tạo lại key1, sau đó ngược lại
B. Một cho đọc, một cho ghi
C. Một cho dev, một cho prod bắt buộc
D. Không có mục đích

**Câu 19.** Cách giảm rủi ro lộ key Azure OpenAI tốt nhất là gì?
A. Chuyển sang xác thực Microsoft Entra ID (managed identity) và tắt local auth (key)
B. Gửi key qua email
C. Tăng độ dài key
D. Lưu key trong biến môi trường toàn cục của máy dev

**Câu 20.** Thiết lập mạng nào giúp hạn chế truy cập Key Vault?
A. Firewall/private endpoint, chỉ cho phép mạng và dịch vụ tin cậy
B. Mở `0.0.0.0/0`
C. Tắt TLS
D. Chia sẻ key vault qua link công khai

---

## PHẦN B – NÂNG CAO (câu 21–30)

**Câu 21.** Cách làm mới cấu hình App Configuration ở ứng dụng đang chạy?
A. Polling theo khoảng thời gian (cache expiration) với sentinel key, hoặc nhận sự kiện Event Grid (`KeyValueModified`) để làm mới gần thời gian thực
B. Chỉ restart ứng dụng
C. Không thể làm mới
D. Chỉ làm mới vào nửa đêm

**Câu 22.** Snapshot trong App Configuration có đặc tính gì?
A. Là tập key-value bất biến tại một thời điểm (theo bộ lọc key/label), dùng để triển khai và rollback tái lập được
B. Tự cập nhật theo thời gian thực
C. Chỉ chứa secret
D. Tự xoá sau 1 giờ

**Câu 23.** Ứng dụng gọi Key Vault để lấy secret trên mỗi request và gặp lỗi 429. Giải pháp?
A. Cache secret trong bộ nhớ ứng dụng (kèm TTL ngắn/làm mới định kỳ) thay vì gọi mỗi request, và retry với backoff
B. Tạo thêm nhiều vault trùng secret ngay lập tức
C. Tắt TLS
D. Tăng số luồng gọi

**Câu 24.** Với tham chiếu Key Vault không version ở App Service/Functions, khi secret đổi giá trị thì điều gì đúng?
A. Ứng dụng tự cập nhật sau một khoảng thời gian (tối đa khoảng 24 giờ) hoặc khi restart/kích hoạt làm mới; nếu cần tức thì phải ghim version mới hoặc restart
B. Cập nhật tức thì trong 1 giây
C. Không bao giờ cập nhật
D. Tự xoá ứng dụng

**Câu 25.** Tự động hoá xoay vòng secret khi sắp hết hạn, thiết kế nào hợp lý?
A. Event Grid sự kiện `SecretNearExpiry` trên Key Vault kích hoạt Azure Function tạo secret/key mới ở dịch vụ nguồn và ghi version mới vào Key Vault
B. Nhắc bằng sticky note
C. Tăng `expires` lên 100 năm
D. Tắt Key Vault

**Câu 26.** Sau khi bật purge protection cho Key Vault thì điều nào đúng?
A. Không thể tắt lại; không thể purge đối tượng/vault trước khi hết thời gian lưu giữ, và tên vault bị giữ trong thời gian đó
B. Có thể tắt bất kỳ lúc nào
C. Vault bị xoá ngay
D. Chỉ ảnh hưởng certificate

**Câu 27.** Pod trong AKS cần đọc secret từ Key Vault mà không lưu credential. Cách phù hợp?
A. Microsoft Entra Workload ID (federated identity) kết hợp Azure Key Vault provider cho Secrets Store CSI Driver hoặc gọi SDK với workload identity
B. Lưu key trong ConfigMap plain text
C. Dùng admin password của cluster
D. Chia sẻ một client secret cho mọi pod

**Câu 28.** Chiến lược cấu hình đa môi trường (dev/prod) an toàn là gì?
A. Tách store/vault theo môi trường (hoặc ít nhất tách label và RBAC), cấp quyền tối thiểu (`App Configuration Data Reader` cho app), không dùng chung secret giữa môi trường
B. Một vault chung, mọi người có quyền Owner
C. Dùng cùng key prod ở dev
D. Lưu secret trong wiki

**Câu 29.** Mã hoá dữ liệu bằng customer-managed key (CMK) trong Key Vault, yêu cầu nào là bắt buộc với vault?
A. Bật soft delete và purge protection
B. Tắt RBAC
C. Dùng SKU Free
D. Không có yêu cầu

**Câu 30.** Để phát hiện truy cập bất thường vào secret, nên làm gì?
A. Bật diagnostic settings gửi log `AuditEvent` của Key Vault vào Log Analytics, tạo cảnh báo (ví dụ nhiều lần bị từ chối, truy cập từ IP lạ)
B. Chỉ xem số lượng secret
C. Tắt logging để tiết kiệm
D. Gửi log vào kho công khai

---
---

## Đáp án & giải thích

| Câu | Đáp án | Giải thích ngắn |
|---|---|---|
| 1 | A | Hard-code gây lộ key, khó xoay vòng, khó phân quyền/audit. |
| 2 | A | Key Vault lưu secrets, keys, certificates. |
| 3 | B | RBAC là mô hình khuyến nghị hiện nay thay cho access policy. |
| 4 | A | `Key Vault Secrets User` cho phép đọc giá trị secret. |
| 5 | A | `Key Vault Secrets Officer` quản lý secret. |
| 6 | A | Soft delete cho phép khôi phục; purge protection chặn xoá vĩnh viễn sớm. |
| 7 | A | `DefaultAzureCredential` thử chuỗi credential, dùng được local và trên Azure. |
| 8 | A | Không cần lưu secret trong mã/cấu hình. |
| 9 | A | App Configuration chứa cấu hình và feature flag không nhạy cảm. |
| 10 | A | Label tách giá trị theo môi trường. |
| 11 | A | Chỉ lưu URI; giá trị ở Key Vault; app cần quyền ở cả hai. |
| 12 | A | Feature flag cho phép rollout dần mà không deploy lại. |
| 13 | A | Đổi sentinel để kích hoạt làm mới cả bộ cấu hình. |
| 14 | A | `@Microsoft.KeyVault(SecretUri=...)`. |
| 15 | A | Secret `keyvaultref` + `identityref`, rồi `secretref:` trong env var. |
| 16 | A | Không version thì dùng bản mới nhất. |
| 17 | A | `expires` + Event Grid `SecretNearExpiry`. |
| 18 | A | Hai key để xoay vòng không downtime. |
| 19 | A | Entra ID/managed identity và tắt local auth. |
| 20 | A | Firewall/private endpoint, cho phép trusted services. |
| 21 | A | Polling + sentinel hoặc đẩy sự kiện qua Event Grid. |
| 22 | A | Snapshot bất biến, dùng để tái lập và rollback. |
| 23 | A | Cache secret, retry với backoff. |
| 24 | A | Không version thì cập nhật chậm (tối đa khoảng 24h) hoặc khi restart; cần tức thì thì ghim version/restart. |
| 25 | A | Event Grid + Function tự động tạo bản mới và ghi vào Key Vault. |
| 26 | A | Purge protection không tắt được và giữ tên vault/đối tượng trong thời gian lưu giữ. |
| 27 | A | Workload ID + CSI driver/SDK, không lưu credential. |
| 28 | A | Tách môi trường, RBAC tối thiểu, không dùng chung secret. |
| 29 | A | CMK đòi hỏi soft delete và purge protection. |
| 30 | A | Bật diagnostic `AuditEvent` vào Log Analytics và tạo cảnh báo. |
