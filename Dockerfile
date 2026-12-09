# 1 image chứa cả API (.NET 8) và app React đã build (phục vụ ở /hoc-tieng-trung/)

FROM node:20-alpine AS web
WORKDIR /web
COPY frontend/ ./
RUN npm ci && npm run build

FROM mcr.microsoft.com/dotnet/sdk:8.0 AS api
WORKDIR /src
COPY backend/src/HanLo.Core/HanLo.Core.csproj src/HanLo.Core/
COPY backend/src/HanLo.Api/HanLo.Api.csproj src/HanLo.Api/
RUN dotnet restore src/HanLo.Api/HanLo.Api.csproj
COPY backend/src/ src/
RUN dotnet publish src/HanLo.Api/HanLo.Api.csproj -c Release -o /out --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:8.0
WORKDIR /app
COPY --from=api /out ./
COPY --from=web /web/app/dist ./wwwroot/hoc-tieng-trung
COPY frontend/app/src/data ./data
RUN mkdir -p /app/db && chown app /app/db
ENV ASPNETCORE_URLS=http://+:8080 \
    Content__DataDir=/app/data \
    ConnectionStrings__Sqlite="Data Source=/app/db/hanlo.db"
USER app
EXPOSE 8080
ENTRYPOINT ["dotnet", "HanLo.Api.dll"]
