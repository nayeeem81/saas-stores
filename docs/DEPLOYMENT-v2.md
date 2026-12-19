# Multi-Tenant SaaS Platform — Deployment & Operations Runbook

## 1. Architecture Overview

The platform runs across two decoupled Docker Compose repositories connected via an external Docker bridge network and external persistent volumes:

* **Shared Network:** `shared-platform-net`
* **Shared External Volumes:**
  * `tenant_nginx_conf` — Dynamic Nginx virtual host configurations per tenant.
  * `certbot_certs` — SSL/TLS certificates generated per tenant.
  * `certbot_webroot` — ACME HTTP-01 challenge webroot directory.
* **Stack 1 (`certificate-provisioner`):**
  * `python-provisioner` — FastAPI service (`port 8000`) that generates SSL certificates and tenant Nginx routing configs.
* **Stack 2 (`saas-stores` — 6 Services):**
  1. `sqlserver` (`saas-sqlserver`) — SQL Server 2022 (`port 1433`, persisted via `sqlserver_data`).
  2. `db-migrator` (`saas-db-migrator`) — One-shot container executing EF Core migration bundles (`/app/migrate-identity`, `/app/migrate-tenant`, `/app/migrate-log`) and database seeding (`--seed-only`).
  3. `dotnet-webapp` (`saas-dotnet-webapp`) — Multi-tenant .NET 8 storefront and admin web application (`port 8080`).
  4. `outbox-worker` (`saas-outbox-worker`) — .NET 8 background service polling `LogDatabase.EmailOutboxMessages` every 30 seconds and sending emails via MailKit SMTP with retry tracking.
  5. `logging-api` (`saas-logging-api`) — .NET 8 logging API connected to `LogDatabase` (`port 8080`).
  6. `nginx` (`saas-nginx`) — Reverse proxy terminating HTTP (`80`) and HTTPS (`443`) and routing requests by tenant `Host` header.

---

## 2. Database & EF Core DbContext Separation

| DbContext | Target Database (`ENV`) | Migration Bundle | Tables & Responsibilities |
| :--- | :--- | :--- | :--- |
| `IdentityAppDbContext` | `IDENTITY_DB_NAME` (`IdentityDatabase`) | `/app/migrate-identity` | ASP.NET Identity users/roles, `Tenants`, `TenantThemes`, `TenantUserRoles`, `TenantInvitations`, `TenantSmtpServers`, `ApplicationUserRefreshTokens` |
| `TenantDbContext` | `TENANT_DB_NAME` (`TenantDatabase`) | `/app/migrate-tenant` | Multi-tenant storefront data (`Pages`, `Panels`, `Posts`, `Products`, `ProductImageFiles`, `ProductComments`, `AdminPosts`, `AdminPostComments`, `AdminImageFiles`, `AllowedValues`) |
| `LogDbContext` | `LOG_DB_NAME` (`LogDatabase`) | `/app/migrate-log` | Operational logs & async email outbox (`ExceptionLogs`, `EmailOutboxMessages`) |

> **Background Worker Note:** `LogDbContext.ApplyBaseMetaData()` safely bypasses HTTP tenant metadata assignment when `_tenantSetter == null`, allowing `saas-outbox-worker` and `saas-logging-api` to update `LogDatabase` without a web request context while preserving original `MyTenantId` values.

---

## 3. Environment Configuration Checklist

### 3.1 `saas-stores/.env`
```env
# Application & Domain
ASPNETCORE_ENVIRONMENT=Development
ROOT_DOMAIN=local

MSSQL_IMAGE=mcr.microsoft.com/mssql/server:2022-latest
MCR_REGISTRY=mcr.microsoft.com

# SQL Server Databases
IDENTITY_DB_NAME=IdentityDatabase
TENANT_DB_NAME=TenantDatabase
LOG_DB_NAME=LogDatabase
SQL_PASSWORD=StrongPassword!123

# Shared Internal API Key (must match certificate-provisioner/.env)
INTERNAL_API_KEY=change-this-to-a-strong-shared-secret

# Outbox Email Worker SMTP Settings
SMTP_SENDER_NAME=SI Lab Admin
SMTP_SENDER_EMAIL=your-sender@gmail.com
SMTP_SERVER=smtp.gmail.com
SMTP_PORT=587
SMTP_USERNAME=your-sender@gmail.com
SMTP_PASSWORD=your-16-char-app-password
```

### 3.2 `certificate-provisioner/.env`
```env
ENVIRONMENT=development
INTERNAL_API_KEY=change-this-to-a-strong-shared-secret
CERTBOT_EMAIL=admin@yourdomain.com
DOTNET_UPSTREAM=http://dotnet-webapp:8080
```

> **Important:** `SMTP_SERVER` must be the SMTP hostname (`smtp.gmail.com`), not a web URL (`https://gmail.com`), and `INTERNAL_API_KEY` must match identically across both `.env` files.

---

## 4. Phase 1: Full Teardown (Reset to State Zero)

Run this sequence in **PowerShell** whenever resetting the environment, clearing database volumes, or performing a clean rebuild from scratch:

```powershell
# 1. Tear down saas-stores (containers, local volumes, and images)
cd C:\VisualStudioPyProjects\multi-tenant-saas-stores\saas-stores
docker compose down -v --rmi all

# 2. Tear down certificate-provisioner
cd C:\VisualStudioPyProjects\multi-tenant-saas-stores\certificate-provisioner\certificate-provisioner
docker compose down -v --rmi all

# 3. Force-remove any remaining containers, shared volumes, and network
docker ps -aq | ForEach-Object { docker rm -f $_ }
docker volume rm tenant_nginx_conf certbot_certs certbot_webroot saas-stores_sqlserver_data -f 2>$null
docker network rm shared-platform-net 2>$null
docker system prune -a -f

# 4. Verify State Zero (all three commands should return empty output)
docker ps -a
docker images
docker volume ls
```

---

## 5. Phase 2: Regenerating EF Core Migrations (CLI Workflow)

> **Important:** Because the solution uses the XML-based `.slnx` format (`MultiTenantStoreSolution.slnx`), generate migrations via the `dotnet ef` CLI in PowerShell rather than Visual Studio Package Manager Console (`Add-Migration`), which throws a `FrameworkName` constructor error on `.slnx` files.

```powershell
cd C:\VisualStudioPyProjects\multi-tenant-saas-stores\saas-stores

# 1. Remove existing Migrations folder
Remove-Item -Path ".\Main.Infrastructure\Migrations" -Recurse -Force -ErrorAction SilentlyContinue

# 2. Ensure dotnet-ef 8.0.11 is installed globally
dotnet tool install --global dotnet-ef --version 8.0.11

# 3. Generate initial migrations for all 3 DbContexts
dotnet ef migrations add InitialCreateIdentity1 `
  --context Main.Infrastructure.DatabaseContext.IdentityAppDbContext `
  --project Main.Infrastructure/Lib.Store.Data.Infrastructure.csproj `
  --startup-project Main.WebAppCore/WebApp.SaasStore.csproj

dotnet ef migrations add InitialCreateTenant1 `
  --context Main.Infrastructure.DatabaseContext.TenantDbContext `
  --project Main.Infrastructure/Lib.Store.Data.Infrastructure.csproj `
  --startup-project Main.WebAppCore/WebApp.SaasStore.csproj

dotnet ef migrations add InitialCreateLog1 `
  --context Main.Infrastructure.DatabaseContext.LogDbContext `
  --project Main.Infrastructure/Lib.Store.Data.Infrastructure.csproj `
  --startup-project Main.WebAppCore/WebApp.SaasStore.csproj
```

Confirm that `Main.Infrastructure\Migrations` contains all 6 generated files (`*_InitialCreateIdentity1.cs`, `IdentityAppDbContextModelSnapshot.cs`, `*_InitialCreateTenant1.cs`, `TenantDbContextModelSnapshot.cs`, `*_InitialCreateLog1.cs`, and `LogDbContextModelSnapshot.cs`).

---

## 6. Phase 3: Build & Launch Both Stacks

### 6.1 Initialize Shared Network & External Volumes
```powershell
docker network create shared-platform-net
docker volume create tenant_nginx_conf
docker volume create certbot_certs
docker volume create certbot_webroot
```

### 6.2 Build & Start Stacks in Dependency Order
Start `certificate-provisioner` first so SSL/Nginx provisioning endpoints are ready when `saas-db-migrator` runs initial tenant seeding:

```powershell
# 1. Start certificate-provisioner
cd C:\VisualStudioPyProjects\multi-tenant-saas-stores\certificate-provisioner\certificate-provisioner
docker compose up -d --build

# 2. Start all 6 services in saas-stores
# Sequence: sqlserver (healthy) -> db-migrator (exits 0) -> dotnet-webapp + outbox-worker + logging-api -> nginx
cd C:\VisualStudioPyProjects\multi-tenant-saas-stores\saas-stores
docker compose up -d --build

# 3. Reload Nginx to load newly provisioned tenant virtual hosts
docker exec saas-nginx nginx -s reload
```

---

## 7. Phase 4: Local DNS Mapping & Health Verification

### 7.1 Map Local Tenant Domains (Windows Hosts File)
Run PowerShell **as Administrator** to map initial `.local` tenant domains to `127.0.0.1`:

```powershell
$hostsPath = "$env:SystemRoot\System32\drivers\etc\hosts"
$domains = @("tenant1.local", "tenant2.local", "finearts.local", "lifestyles.local")
$content = Get-Content -Path $hostsPath -Raw

foreach ($domain in $domains) {
    if ($content -match "(?m)^\s*127\.0\.0\.1\s+.*\b$([regex]::Escape($domain))\b") {
        Write-Host "[OK] Already mapped: $domain" -ForegroundColor Green
    } else {
        Add-Content -Path $hostsPath -Value "`r`n127.0.0.1 $domain"
        Write-Host "[ADDED] Mapped 127.0.0.1 -> $domain" -ForegroundColor Cyan
    }
}

ipconfig /flushdns | Out-Null
Select-String -Path $hostsPath -Pattern "\.local"
```

### 7.2 Verify Container Health & Service Logs
```powershell
# Confirm all 6 runtime containers are Up and saas-db-migrator Exited (0)
docker ps -a

# Confirm migrations and tenant SSL provisioning succeeded
docker logs saas-db-migrator --tail 30

# Confirm Outbox Email Worker is polling LogDatabase
docker logs saas-outbox-worker --tail 15

# Confirm Logging API and WebApp started cleanly
docker logs saas-logging-api --tail 15
docker logs saas-dotnet-webapp --tail 25
```

### 7.3 Host Serilog File Persistence
Serilog daily rolling logs are persisted on the host in isolated subfolders mapped to `/app/Logs` inside each container (excluded from Git via `logs/` in `.gitignore`):
* `saas-stores/logs/webapp/`
* `saas-stores/logs/worker/`
* `saas-stores/logs/logging-api/`

---

## 8. Quick Troubleshooting & Production VM Checklist

| Symptom / Requirement | Resolution |
| :--- | :--- |
| **`Add-Migration` throws `FrameworkName` error in PMC** | Use `dotnet ef migrations add` in PowerShell CLI (Section 5) due to `.slnx` solution format. |
| **New tenant SSL or domain route returns 404/default page** | Run `docker exec saas-nginx nginx -s reload` and flush local DNS (`ipconfig /flushdns`). |
| **`outbox-worker` fails SMTP connection** | Verify `SMTP_SERVER=smtp.gmail.com`, `SMTP_PORT=587`, and a valid 16-character Gmail App Password. |
| **Preparing for Ubuntu Linux / Production VM** | Set `ASPNETCORE_ENVIRONMENT=Production`, `ENVIRONMENT=production`, a real `ROOT_DOMAIN`, a valid `CERTBOT_EMAIL`, a strong `Jwt__Key`, and rotate `INTERNAL_API_KEY` across both `.env` files. |
