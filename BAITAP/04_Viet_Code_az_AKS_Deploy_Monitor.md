# Bài tập viết code `az` / `kubectl` – Deploy and Monitor Applications on AKS

> Tự viết lệnh cho từng bài, chạy thử trên subscription lab. Lời giải mẫu ở cuối file, làm trước rồi mới xem.
> Chi phí: AKS và Log Analytics tính tiền, nhớ chạy Bài 10 để dọn dẹp khi xong.

Gợi ý biến (Bash):

```bash
RG=rg-aks-lab
LOC=southeastasia
AKS=aks-lab
ACR=acraks$RANDOM          # tên ACR duy nhất toàn cầu
WS=law-aks-lab             # Log Analytics workspace
```

---

## Bài 0 – Chuẩn bị
1. Tạo resource group.
2. Tạo ACR (SKU Basic) và build image từ thư mục có Dockerfile (tag `web:v1`).
3. Tạo Log Analytics workspace.

## Bài 1 – Tạo cluster AKS có tích hợp ACR và monitoring
Viết **một lệnh** tạo cluster AKS: 2 node, managed identity, tự sinh SSH key, attach ACR, bật addon `monitoring` dùng workspace ở Bài 0.
Sau đó lấy credentials và kiểm tra node bằng `kubectl`.

## Bài 2 – Deploy ứng dụng
Viết manifest `deploy.yaml` (hoặc dùng lệnh `kubectl create`) gồm:
1. Deployment `web` 3 replica, image `<acr>.azurecr.io/web:v1`, port 80, `requests` cpu 100m / mem 128Mi, `limits` cpu 250m / mem 256Mi.
2. Service `web-svc` kiểu `LoadBalancer`, port 80.
3. Apply, chờ rollout xong, lấy EXTERNAL-IP.

## Bài 3 – Probes
Bổ sung vào Deployment:
1. `readinessProbe` HTTP GET `/` port 80, `initialDelaySeconds: 5`.
2. `livenessProbe` HTTP GET `/` port 80, `initialDelaySeconds: 15`, `periodSeconds: 10`.
Apply lại và xác nhận pod `READY 1/1`.

## Bài 4 – Rolling update và rollback
1. Build image `web:v2` rồi cập nhật Deployment sang v2 bằng `kubectl set image`.
2. Theo dõi rollout.
3. Cố tình đặt image sai (`web:does-not-exist`), quan sát pod lỗi, rồi quay về revision trước.
4. Xem lịch sử rollout.

## Bài 5 – ConfigMap và Secret
1. Tạo ConfigMap `web-config` (`APP_MODE=prod`) và Secret `web-secret` (`DB_PASSWORD=...`).
2. Inject cả hai vào Deployment làm biến môi trường (`envFrom` hoặc `valueFrom`).

## Bài 6 – Autoscaling
1. Tạo HPA cho `web`: min 2, max 8, target CPU 60%.
2. Bật cluster autoscaler cho node pool (min 1, max 4) bằng `az`.
3. Kiểm tra HPA bằng `kubectl get hpa`.

## Bài 7 – Troubleshooting
Cho 3 tình huống, viết lệnh bạn dùng để chẩn đoán từng cái:
1. Pod `CrashLoopBackOff`.
2. Pod `ImagePullBackOff`.
3. Service không có endpoint (curl không vào được).

## Bài 8 – Monitoring bằng Container Insights
1. Xác nhận addon monitoring đã bật.
2. Xem CPU/memory của node và pod bằng `kubectl top`.
3. Viết KQL lấy 20 dòng log gần nhất của pod tên bắt đầu bằng `web` từ bảng `ContainerLogV2` và chạy bằng `az monitor log-analytics query`.
4. Viết KQL đếm số pod theo `PodStatus` từ bảng `KubePodInventory`.

## Bài 9 – Prometheus managed, Grafana và Alert
1. Tạo Azure Monitor workspace và Azure Managed Grafana.
2. Bật `azure-monitor-metrics` cho cluster, liên kết cả hai.
3. Tạo action group gửi email, rồi metric alert khi `node_cpu_usage_percentage` trung bình > 80% trong 5 phút.

## Bài 10 – Dọn dẹp
Xoá toàn bộ tài nguyên lab, không chờ hoàn tất.

---
---

## Lời giải mẫu

<details>
<summary>Bài 0</summary>

```bash
az group create -n $RG -l $LOC
az acr create -n $ACR -g $RG --sku Basic
az acr build -r $ACR -t web:v1 .       # chạy trong thư mục có Dockerfile
az monitor log-analytics workspace create -g $RG -n $WS -l $LOC
```
</details>

<details>
<summary>Bài 1</summary>

```bash
WS_ID=$(az monitor log-analytics workspace show -g $RG -n $WS --query id -o tsv)

az aks create -g $RG -n $AKS -l $LOC \
  --node-count 2 --enable-managed-identity --generate-ssh-keys \
  --attach-acr $ACR \
  --enable-addons monitoring --workspace-resource-id $WS_ID

az aks get-credentials -g $RG -n $AKS
kubectl get nodes
```
</details>

<details>
<summary>Bài 2</summary>

```yaml
# deploy.yaml  (thay <acr> bằng tên ACR thật)
apiVersion: apps/v1
kind: Deployment
metadata:
  name: web
spec:
  replicas: 3
  selector:
    matchLabels:
      app: web
  template:
    metadata:
      labels:
        app: web
    spec:
      containers:
      - name: web
        image: <acr>.azurecr.io/web:v1
        ports:
        - containerPort: 80
        resources:
          requests: { cpu: 100m, memory: 128Mi }
          limits:   { cpu: 250m, memory: 256Mi }
---
apiVersion: v1
kind: Service
metadata:
  name: web-svc
spec:
  type: LoadBalancer
  selector:
    app: web
  ports:
  - port: 80
    targetPort: 80
```

```bash
kubectl apply -f deploy.yaml
kubectl rollout status deployment/web
kubectl get svc web-svc --watch      # đợi EXTERNAL-IP
```
</details>

<details>
<summary>Bài 3</summary>

Thêm vào dưới `ports:` của container:

```yaml
        readinessProbe:
          httpGet: { path: /, port: 80 }
          initialDelaySeconds: 5
        livenessProbe:
          httpGet: { path: /, port: 80 }
          initialDelaySeconds: 15
          periodSeconds: 10
```

```bash
kubectl apply -f deploy.yaml
kubectl get pods -l app=web
```
Nếu app không trả 200 ở `/` thì đổi path cho đúng endpoint health của app.
</details>

<details>
<summary>Bài 4</summary>

```bash
az acr build -r $ACR -t web:v2 .
kubectl set image deployment/web web=$ACR.azurecr.io/web:v2
kubectl rollout status deployment/web

kubectl set image deployment/web web=$ACR.azurecr.io/web:does-not-exist
kubectl get pods -l app=web          # thấy ImagePullBackOff / ErrImagePull
kubectl rollout undo deployment/web
kubectl rollout history deployment/web
```
</details>

<details>
<summary>Bài 5</summary>

```bash
kubectl create configmap web-config --from-literal=APP_MODE=prod
kubectl create secret generic web-secret --from-literal=DB_PASSWORD='Passw0rd123'
```

Trong container của Deployment:

```yaml
        envFrom:
        - configMapRef: { name: web-config }
        env:
        - name: DB_PASSWORD
          valueFrom:
            secretKeyRef: { name: web-secret, key: DB_PASSWORD }
```

```bash
kubectl apply -f deploy.yaml
```
</details>

<details>
<summary>Bài 6</summary>

```bash
kubectl autoscale deployment web --cpu-percent=60 --min=2 --max=8
kubectl get hpa

az aks nodepool update -g $RG --cluster-name $AKS -n nodepool1 \
  --enable-cluster-autoscaler --min-count 1 --max-count 4
```
Tên node pool mặc định thường là `nodepool1`; kiểm tra bằng `az aks nodepool list -g $RG --cluster-name $AKS -o table`.
</details>

<details>
<summary>Bài 7</summary>

```bash
# 1. CrashLoopBackOff
kubectl describe pod <pod>
kubectl logs <pod> --previous

# 2. ImagePullBackOff
kubectl describe pod <pod>                    # xem phần Events: tên image, lỗi auth/not found
az aks check-acr -g $RG -n $AKS --acr $ACR.azurecr.io
az acr repository show-tags -n $ACR --repository web

# 3. Service không có endpoint
kubectl get svc web-svc -o wide
kubectl get endpoints web-svc
kubectl get pods --show-labels                # so label với selector của Service
kubectl describe pod <pod>                    # readiness probe có fail không
```
Với mọi tình huống, `kubectl get events --sort-by=.metadata.creationTimestamp` cũng hữu ích.
</details>

<details>
<summary>Bài 8</summary>

```bash
az aks show -g $RG -n $AKS --query addonProfiles.omsagent.enabled
kubectl top nodes
kubectl top pods

WS_CUSTOMER_ID=$(az monitor log-analytics workspace show -g $RG -n $WS --query customerId -o tsv)

az monitor log-analytics query -w $WS_CUSTOMER_ID --analytics-query \
  "ContainerLogV2 | where PodName startswith 'web' | order by TimeGenerated desc | take 20"

az monitor log-analytics query -w $WS_CUSTOMER_ID --analytics-query \
  "KubePodInventory | where TimeGenerated > ago(15m) | summarize arg_max(TimeGenerated, *) by Name | summarize count() by PodStatus"
```
Dữ liệu cần vài phút sau khi bật addon mới xuất hiện.
</details>

<details>
<summary>Bài 9</summary>

```bash
az extension add --name amg --upgrade

az monitor account create -n amw-aks-lab -g $RG -l $LOC
az grafana create -n grafana-aks-lab -g $RG

AMW_ID=$(az monitor account show -n amw-aks-lab -g $RG --query id -o tsv)
GRAFANA_ID=$(az grafana show -n grafana-aks-lab -g $RG --query id -o tsv)

az aks update -g $RG -n $AKS --enable-azure-monitor-metrics \
  --azure-monitor-workspace-resource-id $AMW_ID \
  --grafana-resource-id $GRAFANA_ID

az monitor action-group create -n ag-aks-lab -g $RG --short-name aksag \
  --action email admin you@example.com

AKS_ID=$(az aks show -g $RG -n $AKS --query id -o tsv)
AG_ID=$(az monitor action-group show -n ag-aks-lab -g $RG --query id -o tsv)

az monitor metrics alert create -n alert-node-cpu -g $RG --scopes $AKS_ID \
  --condition "avg node_cpu_usage_percentage > 80" \
  --window-size 5m --evaluation-frequency 1m \
  --action $AG_ID --description "Node CPU > 80%"
```
Thay `you@example.com` bằng email của bạn. Tên metric và tham số `--grafana-resource-id` có thể thay đổi theo phiên bản CLI; kiểm tra bằng `az monitor metrics list-definitions --resource $AKS_ID`.
</details>

<details>
<summary>Bài 10</summary>

```bash
az group delete -n $RG --yes --no-wait
```
Cluster AKS còn tạo resource group phụ `MC_...`; nó bị xoá cùng khi xoá cluster.
</details>
