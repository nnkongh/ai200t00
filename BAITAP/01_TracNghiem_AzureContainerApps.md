# Bài tập trắc nghiệm – Deploy and Manage Apps on Azure Container Apps

> 20 câu, mỗi câu 1 đáp án đúng. Làm xong mới kéo xuống phần **Đáp án & giải thích**.
> Phần thực hành viết lệnh `az` nằm ở file `02_Viet_Code_az_AzureContainerApps.md`.

---

**Câu 1.** Thành phần nào là ranh giới dùng chung (mạng, Log Analytics) cho nhiều container app?
A. Revision
B. Container Apps environment
C. Replica
D. Resource group

**Câu 2.** Lệnh nào tạo một Container Apps environment?
A. `az containerapp create-env`
B. `az containerapp environment new`
C. `az containerapp env create`
D. `az containerapp up --env-only`

**Câu 3.** Muốn app nhận request từ Internet, cấu hình ingress nào đúng?
A. `--ingress internal`
B. `--ingress external`
C. `--ingress public-lb`
D. Không cần ingress, app tự có public IP

**Câu 4.** Tham số `--target-port` của `az containerapp create` dùng để làm gì?
A. Cổng public mà client gọi tới (luôn là 80/443)
B. Cổng container đang lắng nghe, ingress chuyển traffic vào đó
C. Cổng của Log Analytics
D. Cổng Dapr sidecar

**Câu 5.** Chế độ revision mặc định của một container app là gì?
A. Multiple
B. Single
C. Labels
D. Blue-green

**Câu 6.** Để chia traffic 80/20 giữa hai revision, bạn cần làm gì trước tiên?
A. Bật Dapr
B. Chuyển sang revision mode `multiple`
C. Tăng `--min-replicas` lên 2
D. Tạo thêm một environment mới

**Câu 7.** Lệnh nào đặt tỉ lệ traffic cho các revision?
A. `az containerapp revision split`
B. `az containerapp ingress traffic set --revision-weight ...`
C. `az containerapp update --traffic ...`
D. `az containerapp traffic weight`

**Câu 8.** Thay đổi nào sau đây **tạo revision mới**?
A. Đổi trọng số traffic
B. Thêm/sửa secret
C. Đổi image hoặc biến môi trường trong container template
D. Bật/tắt ingress

**Câu 9.** Muốn app scale về 0 replica khi không có traffic, đặt gì?
A. `--min-replicas 0`
B. `--max-replicas 0`
C. `--cpu 0`
D. `--scale-to-zero true`

**Câu 10.** Scale rule `http` với `concurrentRequests = 50` nghĩa là gì?
A. Mỗi replica tối đa xử lý 50 CPU-giây
B. Thêm replica khi số request đồng thời trên mỗi replica vượt khoảng 50
C. App tối đa 50 replica
D. Chặn client sau 50 request

**Câu 11.** Container Apps dùng công nghệ nào cho scaling theo sự kiện (queue, Kafka, cron…)?
A. HPA thuần của Kubernetes
B. KEDA
C. Azure Autoscale cho VM
D. Logic Apps

**Câu 12.** Cách đúng để truyền mật khẩu vào biến môi trường mà không để plain text?
A. `--env-vars "PASS=abc123"`
B. Tạo secret bằng `az containerapp secret set`, rồi `--set-env-vars "PASS=secretref:ten-secret"`
C. Ghi vào Dockerfile bằng `ENV`
D. Đặt vào tag của resource group

**Câu 13.** Cách ưu tiên (an toàn nhất) để Container App kéo image từ Azure Container Registry là gì?
A. Bật admin user và dán username/password vào env var
B. Dùng managed identity với quyền `AcrPull`
C. Để registry public anonymous
D. Nhúng token vào image

**Câu 14.** Sau khi chạy `az containerapp secret set` để đổi giá trị secret, điều gì đúng?
A. Revision đang chạy tự động đọc giá trị mới ngay lập tức
B. Cần tạo revision mới hoặc restart revision để replica nhận giá trị mới
C. Phải xoá app rồi tạo lại
D. Secret chỉ đổi được qua portal

**Câu 15.** Container Apps **job** loại trigger nào chạy theo lịch cron?
A. Manual
B. Schedule
C. Event
D. Http

**Câu 16.** Sidecar container trong cùng một container app khác init container ở điểm nào?
A. Sidecar chạy song song cùng app suốt vòng đời replica; init container chạy xong rồi mới khởi động app
B. Sidecar chạy trước và thoát; init container chạy cùng app
C. Cả hai giống hệt nhau
D. Sidecar chỉ dùng được với Dapr

**Câu 17.** Lệnh nào bật Dapr cho app đã tồn tại?
A. `az containerapp dapr enable --dapr-app-id myapp --dapr-app-port 3000`
B. `az dapr init --app myapp`
C. `az containerapp update --dapr true`
D. `az containerapp env dapr enable`

**Câu 18.** Muốn xem log console của app theo thời gian thực từ CLI, dùng lệnh nào?
A. `az containerapp logs show -n <app> -g <rg> --follow`
B. `az monitor activity-log list --follow`
C. `docker logs <app>`
D. `az containerapp revision logs --tail`

**Câu 19.** Bind custom domain kèm managed certificate dùng lệnh nào (đã trỏ DNS xong)?
A. `az containerapp domain add`
B. `az containerapp hostname bind --hostname <domain> --environment <env> --validation-method CNAME`
C. `az network dns record-set add`
D. `az containerapp ssl upload`

**Câu 20.** Muốn deploy nhanh từ source code/thư mục có Dockerfile, tự tạo ACR, environment, app trong một lệnh, dùng?
A. `az containerapp up --source .`
B. `az containerapp deploy-all`
C. `az acr build --auto-deploy`
D. `az webapp up`

---
---

## Đáp án & giải thích

| Câu | Đáp án | Giải thích ngắn |
|---|---|---|
| 1 | B | Environment là ranh giới an toàn: chung VNet và Log Analytics cho nhiều app. |
| 2 | C | `az containerapp env create -n <env> -g <rg> -l <region>`. |
| 3 | B | `external` = nhận traffic từ Internet; `internal` = chỉ trong VNet/environment. |
| 4 | B | Là cổng container lắng nghe; client luôn vào qua 80/443 của ingress. |
| 5 | B | Mặc định `single`: chỉ 1 revision active, revision mới thay thế revision cũ. |
| 6 | B | Traffic splitting cần `az containerapp revision set-mode --mode multiple`. |
| 7 | B | `az containerapp ingress traffic set -n <app> -g <rg> --revision-weight app--v1=80 app--v2=20`. |
| 8 | C | Thay đổi *revision-scope* (template: image, env var, scale, resource…) tạo revision mới. Traffic weight, secret, ingress là *application-scope* nên không tạo revision. |
| 9 | A | `--min-replicas 0` (cũng là giá trị mặc định); `--max-replicas` tối thiểu là 1. |
| 10 | B | Rule HTTP scale theo số request đồng thời trên mỗi replica. |
| 11 | B | Container Apps dùng KEDA cho các scaler theo sự kiện. |
| 12 | B | Secret lưu ở cấp app, tham chiếu bằng `secretref:`. Không để plain text trong env/Dockerfile. |
| 13 | B | Managed identity + role `AcrPull`, không cần quản lý mật khẩu. |
| 14 | B | Secret đổi không tự cập nhật replica đang chạy; cần revision mới hoặc `az containerapp revision restart`. |
| 15 | B | `--trigger-type Schedule --cron-expression "..."`. Các loại khác: Manual, Event. |
| 16 | A | Init container chạy tuần tự và hoàn thành trước app; sidecar chạy cùng suốt vòng đời. |
| 17 | A | `az containerapp dapr enable` với `--dapr-app-id` và `--dapr-app-port`. |
| 18 | A | `az containerapp logs show ... --follow` (console log); system log dùng `--type system`. |
| 19 | B | `az containerapp hostname bind` hỗ trợ managed certificate; validation CNAME hoặc HTTP. |
| 20 | A | `az containerapp up` tự tạo/dùng resource cần thiết và build từ `--source`. |
