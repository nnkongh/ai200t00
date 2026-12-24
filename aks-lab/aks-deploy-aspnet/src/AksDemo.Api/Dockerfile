# ---- Giai đoạn 1: build (image SDK lớn, chỉ dùng để biên dịch) ----
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
# Copy csproj trước để Docker cache bước restore khi code đổi mà package không đổi
COPY AksDemo.Api.csproj .
RUN dotnet restore
COPY . .
RUN rm -rf bin obj && dotnet publish -c Release -o /app/publish -p:UseAppHost=false

# ---- Giai đoạn 2: runtime (image nhỏ, không có SDK) ----
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app

# Phiên bản đóng dấu vào image: docker build --build-arg APP_VERSION=1.0.1 ...
ARG APP_VERSION=1.0.0
ENV APP_VERSION=${APP_VERSION} \
    ASPNETCORE_HTTP_PORTS=8080

COPY --from=build /app/publish .

# Chạy bằng user không phải root (image .NET có sẵn biến APP_UID, giá trị số)
USER $APP_UID
EXPOSE 8080
ENTRYPOINT ["dotnet", "AksDemo.Api.dll"]
