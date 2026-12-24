using System.Diagnostics;

// =============================================================================
// AKS Demo API — ứng dụng nhỏ để học Kubernetes trên AKS.
// Mỗi endpoint minh hoạ một khái niệm (xem README.md):
//   /               -> thông tin pod/phiên bản (rolling update, load balancing)
//   /healthz        -> liveness probe
//   /readyz         -> readiness probe
//   /api/config     -> ConfigMap + Secret được "tiêm" vào qua biến môi trường
//   /api/whoami     -> Downward API (tên pod, namespace, node, IP)
//   /api/load       -> đốt CPU để kích hoạt HorizontalPodAutoscaler
//   /api/admin/*    -> giả lập sự cố để xem probe hoạt động (CHỈ DÙNG ĐỂ HỌC)
// =============================================================================

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddSingleton<AppState>();
builder.Services.ConfigureHttpJsonOptions(o => o.SerializerOptions.WriteIndented = true);

var app = builder.Build();

var startedAt = DateTimeOffset.UtcNow;
// APP_VERSION được "đóng dấu" vào image lúc build (xem Dockerfile).
var version = app.Configuration["APP_VERSION"] ?? "dev";

// Khi pod bị xoá/rolling update, Kubernetes gửi SIGTERM. .NET tắt êm (graceful shutdown).
app.Lifetime.ApplicationStopping.Register(() =>
    app.Logger.LogInformation("Nhận tín hiệu tắt (SIGTERM) tại pod {Pod}, đang dừng...", Environment.MachineName));

app.MapGet("/", () => Results.Ok(new
{
    app = "aks-aspnet-demo",
    version,
    pod = Environment.MachineName, // trong container, hostname chính là tên pod
    startedAt,
    uptimeSeconds = (long)(DateTimeOffset.UtcNow - startedAt).TotalSeconds
}));

// ---- Probes ----------------------------------------------------------------
// Liveness: "tiến trình còn sống không?" — fail thì kubelet KHỞI ĐỘNG LẠI container.
app.MapGet("/healthz", (AppState s) =>
    s.Healthy ? Results.Ok("Healthy") : Results.StatusCode(StatusCodes.Status503ServiceUnavailable));

// Readiness: "sẵn sàng nhận traffic chưa?" — fail thì pod bị RÚT khỏi Service (không restart).i
app.MapGet("/readyz", (AppState s) =>
    s.Ready ? Results.Ok("Ready") : Results.StatusCode(StatusCodes.Status503ServiceUnavailable));

// ---- Cấu hình --------------------------------------------------------------
// Biến môi trường "App__Greeting" được ASP.NET Core đọc thành khoá "App:Greeting".
app.MapGet("/api/config", (IConfiguration cfg) =>
{
    var apiKey = cfg["App:ApiKey"];
    return Results.Ok(new
    {
        greeting = cfg["App:Greeting"] ?? "(chưa cấu hình ConfigMap)",
        environment = cfg["App:Environment"] ?? app.Environment.EnvironmentName,
        // Không bao giờ trả giá trị secret ra ngoài — chỉ cho biết nó có tồn tại.
        apiKey = string.IsNullOrEmpty(apiKey) ? "(chưa có Secret)" : $"đã đặt ({apiKey.Length} ký tự)"
    });
});

// ---- Downward API ----------------------------------------------------------
// Các biến POD_NAMESPACE, POD_IP, NODE_NAME được k8s tiêm vào (xem k8s/deployment.yaml).
app.MapGet("/api/whoami", (IConfiguration cfg) => Results.Ok(new
{
    pod = Environment.MachineName,
    @namespace = cfg["POD_NAMESPACE"] ?? "(không chạy trong k8s)",
    node = cfg["NODE_NAME"] ?? "(không chạy trong k8s)",
    podIp = cfg["POD_IP"] ?? "(không chạy trong k8s)"
}));

// ---- Tạo tải CPU để thử HPA ------------------------------------------------
app.MapGet("/api/load", async (int? seconds, HttpContext ctx) =>
{
    var secs = Math.Clamp(seconds ?? 10, 1, 60);
    var end = Stopwatch.GetTimestamp() + secs * Stopwatch.Frequency;
    var ct = ctx.RequestAborted;

    var workers = Enumerable.Range(0, Environment.ProcessorCount).Select(_ => Task.Run(() =>
    {
        double x = 0;
        while (Stopwatch.GetTimestamp() < end && !ct.IsCancellationRequested)
            x += Math.Sqrt(Random.Shared.NextDouble());
        return x;
    }));
    await Task.WhenAll(workers);

    return Results.Ok(new { burnedSeconds = secs, pod = Environment.MachineName });
});

// ---- Giả lập sự cố (chỉ để học!) -------------------------------------------
var admin = app.MapGroup("/api/admin");
admin.MapPost("/unhealthy", (AppState s) => { s.Healthy = false; return Results.Ok("healthz sẽ trả 503 -> liveness probe sẽ restart container"); });
admin.MapPost("/unready", (AppState s) => { s.Ready = false; return Results.Ok("readyz sẽ trả 503 -> pod bị rút khỏi Service"); });
admin.MapPost("/reset", (AppState s) => { s.Healthy = true; s.Ready = true; return Results.Ok("đã khôi phục"); });

app.Run();

public class AppState
{
    public volatile bool Healthy = true;
    public volatile bool Ready = true;
}
