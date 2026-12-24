# AKS + ASP.NET — project học Kubernetes trên Azure


```
aks-deploy-aspnet/
├─ src/AksDemo.Api/        ứng dụng ASP.NET + Dockerfile
├─ k8s/                    manifest Kubernetes (đọc kỹ chú thích trong từng file)
│   ├─ namespace.yaml      Namespace
│   ├─ configmap.yaml      ConfigMap  (cấu hình không nhạy cảm)
│   ├─ secret.example.yaml Secret     (chỉ là ví dụ cấu trúc, không có giá trị thật)
│   ├─ deployment.yaml     Deployment (replicas, rolling update, probes, resources)
│   ├─ service.yaml        Service    (LoadBalancer)
│   └─ hpa.yaml            HorizontalPodAutoscaler
└─ scripts/
    ├─ deploy.ps1          tạo ACR + AKS, build image, triển khai
    └─ cleanup.ps1         xoá toàn bộ resource group
```

## Endpoint → khái niệm

| Endpoint | Khái niệm minh hoạ |
|---|---|
| `GET /` | Phiên bản + tên pod → quan sát **load balancing** và **rolling update** |
| `GET /healthz` | **Liveness probe** (fail → container bị restart) |
| `GET /readyz` | **Readiness probe** (fail → pod bị rút khỏi Service, không restart) |
| `GET /api/config` | **ConfigMap** và **Secret** qua biến môi trường (secret không bao giờ bị in ra) |
| `GET /api/whoami` | **Downward API**: pod tự biết namespace, node, IP của mình |
| `GET /api/load?seconds=N` | Đốt CPU để kích hoạt **HPA** (tự scale) |
| `POST /api/admin/unhealthy` · `unready` · `reset` | Giả lập sự cố để xem probe phản ứng (chỉ để học) |

---
 Triển khai lên AKS (có tốn tiền)
Yêu cầu: `az` (đã `az login`, chọn đúng subscription), `kubectl`.

### Cách nhanh
```powershell
az login
az account set --subscription "<tên hoặc id subscription>"
.\scripts\deploy.ps1 -AcrName acraksaspnet<số-ngẫu-nhiên>
```
`AcrName` phải duy nhất toàn cầu, chỉ chữ thường và số. Nếu báo SKU VM không có ở region, thêm `-NodeVmSize Standard_D2s_v6` hoặc đổi `-Location`.

Bài thực hành 

Đặt `IP` = EXTERNAL-IP của service. Các lệnh `kubectl` thêm `-n aks-demo` (hoặc `kubectl config set-context --current --namespace aks-demo`).

**Lab 1 — Quan sát cơ bản**
`kubectl get pods -o wide`, `kubectl describe pod <tên>`, `kubectl logs <tên>`. Gọi `curl.exe http://IP/` nhiều lần: trường `pod` đổi qua lại giữa 2 pod → đó là cân bằng tải của Service.

**Lab 2 — Scale thủ công & tự phục hồi**
`kubectl scale deployment aks-aspnet --replicas=4`. Rồi xoá một pod: `kubectl delete pod <tên>` → Deployment tạo pod thay thế ngay. *Câu hỏi: ai chịu trách nhiệm tạo lại pod — Deployment hay ReplicaSet?* (`kubectl get rs`)

**Lab 3 — ConfigMap**
Sửa `App__Greeting` trong `configmap.yaml`, `kubectl apply`, gọi `/api/config` → **chưa đổi**. Vì sao? (biến môi trường chỉ nạp lúc container khởi động). Chạy `kubectl rollout restart deployment/aks-aspnet` rồi thử lại.

**Lab 4 — Secret**
`kubectl get secret aks-aspnet-secret -n aks-demo -o yaml` rồi giải mã base64 giá trị `App__ApiKey`. Kết luận: Secret mặc định **không phải** mã hoá an toàn → ai có quyền đọc secret là đọc được. Tìm hiểu Azure Key Vault + Secrets Store CSI Driver.

**Lab 5 — Downward API**
`curl.exe http://IP/api/whoami` → thấy node và IP của pod. So sánh với `kubectl get pods -o wide`.

**Lab 6 — Liveness probe**
Chọn một pod: `kubectl port-forward pod/<tên> 9000:8080`, ở terminal khác `curl.exe -X POST http://localhost:9000/api/admin/unhealthy`. Quan sát `kubectl get pods -w` → cột **RESTARTS** tăng. `kubectl describe pod` → mục Events ghi *Liveness probe failed*.

**Lab 7 — Readiness probe**
Làm tương tự với `/api/admin/unready`. Lần này pod **không restart** nhưng biến mất khỏi `kubectl get endpoints aks-aspnet`; `curl.exe http://IP/` không còn rơi vào pod đó. Gọi `/api/admin/reset` để khôi phục.

**Lab 8 — Rolling update & rollback**
```powershell
az acr build -r $ACR -t aks-aspnet:1.1.0 --build-arg APP_VERSION=1.1.0 src\AksDemo.Api
kubectl set image deployment/aks-aspnet api="$ACR.azurecr.io/aks-aspnet:1.1.0" -n aks-demo
kubectl rollout status deployment/aks-aspnet -n aks-demo
```
Trong lúc đó chạy vòng lặp `while ($true) { (Invoke-RestMethod http://IP/).version; Start-Sleep -Milliseconds 500 }` → thấy phiên bản chuyển dần từ 1.0.0 sang 1.1.0 **không gián đoạn** (nhờ `maxUnavailable: 0` + readiness probe). Rollback: `kubectl rollout undo deployment/aks-aspnet`; xem lịch sử: `kubectl rollout history ...`.

**Lab 9 — Autoscaling (HPA)**
`kubectl get hpa -w` ở một terminal. Ở terminal khác tạo tải:
```powershell
kubectl run load --rm -it --restart=Never --image=busybox -n aks-demo -- /bin/sh -c "while true; do wget -q -O- 'http://aks-aspnet/api/load?seconds=5'; done"
```
CPU vượt 50% so với `requests` → số pod tăng (tối đa 5). Dừng tải (Ctrl+C) và chờ ~1–5 phút để scale xuống. *Câu hỏi: vì sao HPA không hoạt động nếu bỏ `resources.requests.cpu`?*

**Lab 10 — Giới hạn tài nguyên**
Hạ `limits.memory` xuống rất thấp (vd. `20Mi`), apply, quan sát `kubectl describe pod` → `OOMKilled`. Đặt lại giá trị cũ.

**Lab 11 — Gỡ lỗi**
Đổi tên image thành tag không tồn tại → `ImagePullBackOff`; dùng `kubectl describe pod` và `kubectl get events --sort-by=.lastTimestamp` để tìm nguyên nhân. Sửa lại và rollout.

**Lab 12 (nâng cao)** — Thêm **Ingress** (add-on `application-routing` của AKS), **Azure Monitor / Container Insights** để xem log và metric, **Key Vault** cho secret, `readOnlyRootFilesystem: true` cho container, **PodDisruptionBudget**.

---

## Câu hỏi tự kiểm tra
1. Khác nhau giữa liveness và readiness probe? Khi nào dùng cái nào?
2. `requests` khác `limits` thế nào? Điều gì xảy ra khi vượt từng loại?
3. Vì sao pod cần chạy với user không phải root?
4. Service chọn pod bằng cơ chế nào? Điều gì xảy ra nếu `selector` không khớp nhãn của pod?
5. `maxSurge: 1, maxUnavailable: 0` đảm bảo điều gì trong rolling update?
6. Secret trong Kubernetes có thật sự "bí mật"? Làm sao tăng độ an toàn?

## Lỗi thường gặp
| Triệu chứng | Nguyên nhân hay gặp |
|---|---|
| `ImagePullBackOff` | Sai tên/tag image; chưa `--attach-acr`; chưa build image |
| `CrashLoopBackOff` | App thoát ngay lúc khởi động → `kubectl logs <pod> --previous` |
| `EXTERNAL-IP <pending>` | Chờ 1–2 phút; hết quota IP công khai của subscription |
| `Pending` mãi | Node không đủ CPU/RAM theo `requests` → `describe pod` xem Events |
| HPA hiện `<unknown>` | Thiếu `requests.cpu`, hoặc metrics-server chưa sẵn sàng |
| Script PowerShell báo lỗi chuỗi/ký tự lạ | File phải lưu UTF-8 **có BOM** khi chạy bằng Windows PowerShell 5.1 (đã xử lý sẵn) |
