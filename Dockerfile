# ─── Stage 1: build ───────────────────────────────────────────────────────────
FROM mcr.microsoft.com/dotnet/sdk:9.0-alpine AS build
WORKDIR /src

# Copy solution and project files first to leverage layer cache
COPY src/RuralHealthcare.Core/RuralHealthcare.Core.csproj               src/RuralHealthcare.Core/
COPY src/RuralHealthcare.Infrastructure/RuralHealthcare.Infrastructure.csproj  src/RuralHealthcare.Infrastructure/
COPY src/RuralHealthcare.Services/RuralHealthcare.Services.csproj        src/RuralHealthcare.Services/
COPY src/RuralHealthcare.Web/RuralHealthcare.Web.csproj                  src/RuralHealthcare.Web/

RUN dotnet restore src/RuralHealthcare.Web/RuralHealthcare.Web.csproj --locked-mode 2>/dev/null \
    || dotnet restore src/RuralHealthcare.Web/RuralHealthcare.Web.csproj

# Copy everything else and publish
COPY src/ src/
RUN dotnet publish src/RuralHealthcare.Web/RuralHealthcare.Web.csproj \
      --configuration Release \
      --no-restore \
      --output /app/publish

# ─── Stage 2: runtime ─────────────────────────────────────────────────────────
FROM mcr.microsoft.com/dotnet/aspnet:9.0-alpine AS runtime

# Create non-root user
RUN addgroup -g 1001 appgroup && adduser -u 1001 -G appgroup -D appuser

WORKDIR /app

# Copy published output
COPY --from=build --chown=appuser:appgroup /app/publish .

# Drop privileges
USER appuser

# Health check
HEALTHCHECK --interval=30s --timeout=10s --start-period=40s --retries=3 \
  CMD wget -qO- http://localhost:5000/health 2>/dev/null || exit 1

EXPOSE 5000
ENV ASPNETCORE_URLS=http://+:5000

ENTRYPOINT ["dotnet", "RuralHealthcare.Web.dll"]
