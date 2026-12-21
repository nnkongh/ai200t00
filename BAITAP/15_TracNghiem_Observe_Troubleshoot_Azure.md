# Bài tập trắc nghiệm – Observe and Troubleshoot Apps on Azure

> Phạm vi (mình tự xác định): **Azure Monitor, Log Analytics (KQL), Application Insights (OpenTelemetry), alert, diagnostic settings**, quan sát và xử lý sự cố cho **Container Apps / AKS / Functions / Azure OpenAI**.
> 30 câu: **Câu 1–20 cơ bản**, **Câu 21–30 nâng cao**. Mỗi câu 1 đáp án đúng.
> Làm xong mới kéo xuống phần **Đáp án & giải thích**.
> Phần thực hành `az` nằm ở file `16_Viet_Code_az_Observe_Troubleshoot_Azure.md`.

---

## PHẦN A – CƠ BẢN (câu 1–20)

**Câu 1.** Ba loại tín hiệu chính của observability là gì?
A. Logs, metrics, traces
B. CPU, RAM, ổ đĩa
C. Dev, test, prod
D. Alerts, tickets, emails

**Câu 2.** Ngôn ngữ truy vấn của Log Analytics là gì?
A. SQL thuần
B. KQL (Kusto Query Language)
C. GraphQL
D. XPath

**Câu 3.** Application Insights kiểu "workspace-based" nghĩa là gì?
A. Dữ liệu được lưu trong một Log Analytics workspace, dùng chung với log của dịch vụ khác
B. Dữ liệu lưu trên máy dev
C. Không lưu dữ liệu
D. Chỉ lưu metric

**Câu 4.** Truy vấn KQL nào đếm request thất bại trong 1 giờ qua (workspace-based)?
A. `AppRequests | where TimeGenerated > ago(1h) and Success == false | count`
B. `SELECT COUNT(*) FROM requests`
C. `AppRequests.count(failed)`
D. `show failed requests 1h`

**Câu 5.** Toán tử KQL nào dùng để tổng hợp theo khoảng thời gian (time series)?
A. `summarize count() by bin(TimeGenerated, 5m)`
B. `sort by`
C. `project-away`
D. `take 5`

**Câu 6.** Metrics khác logs ở điểm nào?
A. Metrics là số liệu dạng chuỗi thời gian, nhẹ, gần thời gian thực; logs là bản ghi sự kiện chi tiết, truy vấn linh hoạt hơn
B. Metrics lưu văn bản dài, logs lưu số
C. Hai loại giống hệt nhau
D. Logs không truy vấn được

**Câu 7.** Action group trong Azure Monitor là gì?
A. Nhóm hành động (email, SMS, webhook, Function…) được kích hoạt khi cảnh báo xảy ra
B. Nhóm VM
C. Nhóm người dùng AD
D. Nhóm subnet

**Câu 8.** Khác biệt giữa metric alert và log search alert?
A. Metric alert đánh giá chỉ số số học theo thời gian; log search alert chạy truy vấn KQL định kỳ và cảnh báo theo kết quả
B. Hai loại giống nhau
C. Log search alert không dùng được KQL
D. Metric alert chỉ cho VM

**Câu 9.** Diagnostic settings dùng để làm gì?
A. Gửi resource logs và metrics của một tài nguyên Azure tới Log Analytics, Storage hoặc Event Hubs
B. Đổi tên tài nguyên
C. Tạo VNet
D. Mã hoá đĩa

**Câu 10.** Application Map trong Application Insights cho thấy gì?
A. Sơ đồ các thành phần/dependency của ứng dụng cùng tỉ lệ lỗi và độ trễ giữa chúng
B. Bản đồ địa lý của datacenter
C. Sơ đồ mạng vật lý
D. Cây thư mục mã nguồn

**Câu 11.** Làm sao liên kết log và trace của nhiều dịch vụ cho cùng một yêu cầu?
A. Truyền và ghi nhận trace context (W3C `traceparent`, `operation_Id`/trace id) xuyên các dịch vụ
B. Dùng cùng tên biến
C. Dùng cùng IP
D. Không thể

**Câu 12.** Sampling trong Application Insights dùng để làm gì?
A. Giảm khối lượng telemetry (và chi phí) bằng cách chỉ giữ một tỉ lệ dữ liệu, vẫn giữ tính nhất quán trong cùng operation
B. Tăng tốc độ CPU
C. Mã hoá telemetry
D. Xoá lỗi

**Câu 13.** Cách khuyến nghị để thu thập telemetry cho app Python/Node/.NET gửi tới Application Insights?
A. Azure Monitor OpenTelemetry Distro (OpenTelemetry) với connection string
B. Tự gửi HTTP thủ công bằng curl
C. Chỉ dùng log file
D. In ra console

**Câu 14.** Live Metrics giúp gì?
A. Xem số liệu và lỗi gần thời gian thực (độ trễ khoảng 1 giây) khi triển khai/sự cố
B. Xem dữ liệu 1 năm trước
C. Chỉ xem chi phí
D. Chỉ xem log hệ điều hành

**Câu 15.** Availability test (web test) dùng để làm gì?
A. Thăm dò chủ động endpoint từ nhiều vị trí để phát hiện app ngừng phục vụ trước khi người dùng báo
B. Test unit
C. Test bảo mật
D. Test giao diện

**Câu 16.** Console log của Azure Container Apps nằm trong bảng nào của Log Analytics (khi dùng Log Analytics)?
A. `ContainerAppConsoleLogs_CL`
B. `AppExceptions`
C. `Heartbeat`
D. `SigninLogs`

**Câu 17.** Pod ở AKS khởi động lại liên tục (`CrashLoopBackOff`). Công cụ nào xem log lần chạy trước?
A. `kubectl logs <pod> --previous`
B. `az account show`
C. `kubectl get nodes`
D. `az aks list`

**Câu 18.** Activity Log của Azure ghi lại gì?
A. Các thao tác trên mặt phẳng điều khiển (control plane) như tạo/sửa/xoá tài nguyên
B. Request HTTP của ứng dụng
C. Câu lệnh SQL
D. Dữ liệu trong blob

**Câu 19.** API trả về nhiều lỗi HTTP 5xx. Hướng điều tra đầu tiên hợp lý là gì?
A. Truy vấn `AppRequests` theo `ResultCode`, đối chiếu `AppExceptions` và `AppDependencies` theo `OperationId` để tìm nguyên nhân gốc
B. Khởi động lại mọi thứ ngay
C. Xoá resource group
D. Bỏ qua

**Câu 20.** Azure OpenAI trả nhiều lỗi 429. Metric/log nào hữu ích?
A. Metric yêu cầu theo mã trạng thái (StatusCode) và usage token, kèm resource logs gửi vào Log Analytics
B. Chỉ xem dung lượng đĩa
C. Chỉ xem số VM
D. Không có dữ liệu nào

---

## PHẦN B – NÂNG CAO (câu 21–30)

**Câu 21.** Vì sao nên dùng `percentile(duration, 95)` thay vì chỉ `avg(duration)` khi đánh giá độ trễ?
A. Trung bình che giấu đuôi chậm; p95/p99 phản ánh trải nghiệm của nhóm người dùng chậm nhất
B. `avg` bị cấm
C. `percentile` nhanh hơn
D. Không khác nhau

**Câu 22.** Tìm dependency chậm nhất trong các request chậm, nên làm gì?
A. Join `AppRequests` với `AppDependencies` theo `OperationId` rồi tổng hợp thời gian dependency
B. Chỉ nhìn CPU máy chủ
C. Xoá index
D. Tăng số replica rồi bỏ qua

**Câu 23.** Kiểm soát chi phí log của Log Analytics, biện pháp nào hợp lý?
A. Daily cap, giảm thời gian lưu giữ bảng không quan trọng, sampling telemetry, lọc dữ liệu trước khi nạp (DCR transformation), chọn gói bảng phù hợp
B. Ghi mọi thứ ở mức debug vĩnh viễn
C. Tắt toàn bộ giám sát
D. Tăng retention lên tối đa cho mọi bảng

**Câu 24.** Cần tắt tạm cảnh báo trong giờ bảo trì có kế hoạch, nên dùng?
A. Alert processing rules (suppression) có lịch
B. Xoá alert rồi tạo lại
C. Tắt toàn bộ subscription
D. Đổi tên action group

**Câu 25.** Để giảm "alert fatigue", cách làm nào đúng?
A. Đặt mức severity hợp lý, gộp/aggregate theo cửa sổ thời gian, dùng ngưỡng động, bật auto-resolve và chỉ cảnh báo khi cần hành động
B. Gửi mọi cảnh báo tới mọi người
C. Đặt ngưỡng cực thấp
D. Tắt action group

**Câu 26.** Container App có độ trễ cao ở request đầu sau thời gian rảnh. Nguyên nhân/giải pháp?
A. Scale-to-zero gây cold start; đặt `min-replicas ≥ 1`, và kiểm tra `ContainerAppSystemLogs_CL` về việc khởi tạo replica/pull image
B. Do DNS luôn lỗi
C. Do quá nhiều replica
D. Không thể khắc phục

**Câu 27.** Muốn theo dõi lời gọi LLM trong trace (model, số token, độ trễ), nên làm gì?
A. Instrument bằng OpenTelemetry và ghi các thuộc tính theo quy ước GenAI (ví dụ `gen_ai.*`), tránh ghi nội dung nhạy cảm nguyên văn
B. Chỉ log prompt đầy đủ gồm dữ liệu cá nhân
C. Không cần theo dõi
D. Chỉ dùng ping

**Câu 28.** Data Collection Rule (DCR) với transformation cho phép gì?
A. Lọc, đổi cột hoặc loại bỏ dữ liệu ngay trước khi lưu vào Log Analytics để giảm chi phí và che dữ liệu nhạy cảm
B. Tạo VM
C. Mã hoá đĩa
D. Quản lý DNS

**Câu 29.** SLI/SLO và error budget dùng để làm gì?
A. Định nghĩa chỉ số chất lượng (SLI), mục tiêu (SLO) và mức lỗi cho phép (error budget) làm cơ sở cảnh báo và quyết định phát hành
B. Tính tiền
C. Tạo user
D. Nén log

**Câu 30.** Một lần triển khai ARM/Bicep thất bại. Cách xác định lỗi cụ thể?
A. Xem deployment operations (`az deployment operation group list`) hoặc Activity Log để biết tài nguyên và thông điệp lỗi
B. Chạy lại vô hạn
C. Xoá subscription
D. Chỉ xem log ứng dụng

---
---

## Đáp án & giải thích

| Câu | Đáp án | Giải thích ngắn |
|---|---|---|
| 1 | A | Logs, metrics, traces. |
| 2 | B | KQL. |
| 3 | A | Dữ liệu nằm trong Log Analytics workspace, truy vấn chung được. |
| 4 | A | Dùng bảng `AppRequests` với `Success == false`. |
| 5 | A | `summarize ... by bin(TimeGenerated, 5m)`. |
| 6 | A | Metrics: số liệu chuỗi thời gian nhẹ; logs: sự kiện chi tiết. |
| 7 | A | Action group định nghĩa hành động khi cảnh báo. |
| 8 | A | Metric alert theo số liệu; log search alert theo truy vấn KQL. |
| 9 | A | Diagnostic settings chuyển resource logs/metrics đi nơi lưu. |
| 10 | A | Application Map hiển thị phụ thuộc, lỗi, độ trễ. |
| 11 | A | Propagate W3C trace context (`traceparent`). |
| 12 | A | Sampling giảm khối lượng telemetry. |
| 13 | A | Azure Monitor OpenTelemetry Distro. |
| 14 | A | Live Metrics: gần thời gian thực. |
| 15 | A | Availability test thăm dò chủ động. |
| 16 | A | `ContainerAppConsoleLogs_CL` (và `ContainerAppSystemLogs_CL` cho system log). |
| 17 | A | `kubectl logs --previous`. |
| 18 | A | Activity Log ghi thao tác control plane. |
| 19 | A | Đối chiếu requests, exceptions, dependencies theo `OperationId`. |
| 20 | A | Metric theo StatusCode, usage token, resource logs vào Log Analytics. |
| 21 | A | Trung bình che đuôi chậm; dùng percentile. |
| 22 | A | Join theo `OperationId`, tổng hợp thời gian dependency. |
| 23 | A | Daily cap, retention, sampling, DCR transformation, gói bảng. |
| 24 | A | Alert processing rules có lịch/suppression. |
| 25 | A | Severity, aggregation, ngưỡng động, auto-resolve, chỉ cảnh báo khi cần hành động. |
| 26 | A | Cold start do scale-to-zero; đặt `min-replicas ≥ 1` và xem system logs. |
| 27 | A | OpenTelemetry với thuộc tính `gen_ai.*`; tránh ghi nội dung nhạy cảm. |
| 28 | A | DCR transformation lọc/biến đổi dữ liệu trước khi lưu. |
| 29 | A | SLI/SLO/error budget làm căn cứ cảnh báo và phát hành. |
| 30 | A | `az deployment operation group list` hoặc Activity Log cho lỗi chi tiết. |
