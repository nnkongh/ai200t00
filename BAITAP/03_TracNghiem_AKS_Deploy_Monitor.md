# Bài tập trắc nghiệm – Deploy and Monitor Applications on Azure Kubernetes Service (AKS)

> 20 câu, mỗi câu 1 đáp án đúng. Làm xong mới kéo xuống phần **Đáp án & giải thích**.
> Phần thực hành viết lệnh `az` / `kubectl` nằm ở file `04_Viet_Code_az_AKS_Deploy_Monitor.md`.

---

**Câu 1.** Lệnh nào tải credentials để `kubectl` kết nối tới cluster AKS?
A. `az aks connect -n <cluster> -g <rg>`
B. `az aks get-credentials -n <cluster> -g <rg>`
C. `kubectl login aks`
D. `az aks kubeconfig create`

**Câu 2.** Cách tích hợp để node AKS kéo được image từ ACR mà không cần imagePullSecret là gì?
A. `--attach-acr <acr-name>` khi tạo/cập nhật cluster
B. Bật admin user của ACR và dán mật khẩu vào Deployment
C. Để ACR public
D. Copy image sang Docker Hub

**Câu 3.** Pod đang ở trạng thái `ImagePullBackOff`. Nguyên nhân thường gặp nhất?
A. Thiếu resource requests
B. Sai tên/tag image hoặc cluster không có quyền kéo từ registry
C. Liveness probe thất bại
D. Service sai selector

**Câu 4.** Pod ở trạng thái `CrashLoopBackOff`, cách đầu tiên để xem lý do container thoát là gì?
A. `kubectl logs <pod> --previous`
B. `kubectl delete pod <pod>`
C. `az aks show`
D. `kubectl get nodes`

**Câu 5.** Loại Service nào tạo Azure Load Balancer + public IP để expose app ra Internet?
A. ClusterIP
B. NodePort
C. LoadBalancer
D. ExternalName

**Câu 6.** Service không route được traffic tới pod. Kiểm tra gì đầu tiên?
A. Selector của Service có khớp label của pod không (`kubectl get endpoints`)
B. Kích thước node
C. Region của cluster
D. Tier của ACR

**Câu 7.** Lệnh nào theo dõi tiến trình rolling update của Deployment?
A. `kubectl rollout status deployment/<name>`
B. `kubectl get rollout`
C. `kubectl watch deployment`
D. `kubectl describe cluster`

**Câu 8.** Bản cập nhật bị lỗi, muốn quay về revision trước, dùng lệnh nào?
A. `kubectl rollout undo deployment/<name>`
B. `kubectl rollback deployment/<name>`
C. `kubectl delete deployment/<name>`
D. `az aks rollback`

**Câu 9.** Readiness probe thất bại thì điều gì xảy ra?
A. Container bị restart
B. Pod bị loại khỏi endpoints của Service (không nhận traffic) nhưng không bị restart
C. Node bị cordon
D. Deployment bị xoá

**Câu 10.** Liveness probe thất bại liên tục thì điều gì xảy ra?
A. Pod bị loại khỏi Service nhưng giữ nguyên container
B. kubelet restart container
C. Cluster scale thêm node
D. Không có gì xảy ra

**Câu 11.** Horizontal Pod Autoscaler (HPA) theo CPU yêu cầu điều kiện gì ở pod?
A. Pod phải khai báo `resources.requests.cpu`
B. Pod phải chạy trên node GPU
C. Pod phải dùng hostNetwork
D. Pod phải có sidecar

**Câu 12.** Cluster autoscaler khác HPA ở điểm nào?
A. Cluster autoscaler thêm/bớt **node**, HPA thêm/bớt **pod replica**
B. Cluster autoscaler thêm/bớt pod, HPA thêm/bớt node
C. Giống hệt nhau
D. Cluster autoscaler chỉ dùng cho Windows node

**Câu 13.** Pod ở trạng thái `Pending` với sự kiện `Insufficient cpu`. Giải pháp phù hợp?
A. Giảm requests hoặc thêm node (scale node pool / bật cluster autoscaler)
B. Đổi Service sang NodePort
C. Xoá ConfigMap
D. Tắt liveness probe

**Câu 14.** Container Insights được bật cho AKS bằng cách nào?
A. `az aks enable-addons -a monitoring -n <cluster> -g <rg>`
B. `az aks monitor enable-insights`
C. Cài Prometheus bằng tay trong namespace default
D. Bật Defender for Cloud

**Câu 15.** Container Insights lưu dữ liệu log/inventory vào đâu?
A. Azure Storage blob
B. Log Analytics workspace
C. Azure Cosmos DB
D. Event Hubs mặc định

**Câu 16.** Bảng Log Analytics nào chứa stdout/stderr của container (schema mới)?
A. `ContainerLogV2`
B. `AzureActivity`
C. `Heartbeat`
D. `KubeAudit`

**Câu 17.** Dịch vụ nào dùng để thu thập Prometheus metrics được quản lý trên AKS?
A. Azure Monitor managed service for Prometheus (bật bằng `--enable-azure-monitor-metrics`)
B. Azure Backup
C. Azure Advisor
D. Azure Policy

**Câu 18.** Công cụ nào hiển thị dashboard từ Prometheus metrics được quản lý bởi Azure?
A. Azure Managed Grafana
B. Azure DevOps Boards
C. Azure Bastion
D. Power Apps

**Câu 19.** Lệnh nào xem CPU/memory hiện tại của pod?
A. `kubectl top pods`
B. `kubectl usage pods`
C. `kubectl stats pods`
D. `kubectl get cpu`

**Câu 20.** Muốn được cảnh báo khi CPU node trung bình vượt 80% trong 5 phút, nên dùng gì?
A. Azure Monitor metric alert rule trên cluster (ví dụ metric `node_cpu_usage_percentage`)
B. Chỉ cần xem dashboard hằng ngày
C. `kubectl alert`
D. Network Security Group

---
---

## Đáp án & giải thích

| Câu | Đáp án | Giải thích ngắn |
|---|---|---|
| 1 | B | `az aks get-credentials` ghi context vào `~/.kube/config`. |
| 2 | A | `--attach-acr` gán role `AcrPull` cho kubelet identity của cluster trên ACR. |
| 3 | B | Sai tên/tag image, image không tồn tại hoặc thiếu quyền pull. Xem `kubectl describe pod`. |
| 4 | A | `--previous` đọc log của container lần chạy trước khi bị restart. |
| 5 | C | `type: LoadBalancer` tạo Azure Load Balancer và public IP. |
| 6 | A | Selector phải khớp label pod; `kubectl get endpoints <svc>` rỗng nghĩa là không khớp hoặc pod chưa ready. |
| 7 | A | `kubectl rollout status deployment/<name>`. |
| 8 | A | `kubectl rollout undo deployment/<name>` (có thể thêm `--to-revision`). |
| 9 | B | Readiness chỉ điều khiển việc nhận traffic, không restart container. |
| 10 | B | Liveness thất bại thì kubelet kill và restart container. |
| 11 | A | HPA tính % theo `requests`; thiếu requests thì HPA không tính được utilization. |
| 12 | A | HPA scale pod; cluster autoscaler scale node khi có pod Pending do thiếu tài nguyên. |
| 13 | A | Pending do thiếu CPU: giảm requests hoặc thêm node. |
| 14 | A | `az aks enable-addons -a monitoring` (có thể kèm `--workspace-resource-id`). |
| 15 | B | Container Insights ghi vào Log Analytics workspace. |
| 16 | A | `ContainerLogV2` chứa log stdout/stderr của container. |
| 17 | A | Bật bằng `az aks update --enable-azure-monitor-metrics`, dữ liệu vào Azure Monitor workspace. |
| 18 | A | Azure Managed Grafana kết nối với Azure Monitor workspace. |
| 19 | A | `kubectl top pods` (cần metrics-server, AKS có sẵn). |
| 20 | A | Metric alert rule trên cluster, kèm action group để gửi thông báo. |
