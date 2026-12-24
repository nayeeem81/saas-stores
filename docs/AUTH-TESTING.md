# Multi-Tenant Authentication & Store Onboarding Verification Runbook

This document defines the post-deployment verification procedures and verified test results for **User Sign-In / Logout**, **Root Portal (`tenetors.com`) → Subdomain Storefront (`{slug}.tenetors.com`) Redirect**, and **New Store & User Registration** (including asynchronous outbox email verification, dynamic SSL/Nginx provisioning via `python-provisioner`, and automatic default theme/page seeding).

* **Related Documentation:** [Documentation Home](README.md) • [Deployment & Operations Runbook](DEPLOYMENT.md) • [Middleware Pipeline & Security Architecture](MIDDLEWARE_PIPELINE-v3.md) • [Domain Models & Database Architecture](DOMAIN-MODELS.md)

---

## 1. Environment & Stack Readiness

Verify all containers in `saas-stores` and `certificate-provisioner` are healthy before executing tests:

```powershell
docker ps -a --format "table {{.Names}}\t{{.Status}}"
```

| Container Name | Expected Status | Purpose |
| :--- | :--- | :--- |
| `saas-sqlserver` | `Up (healthy)` | SQL Server 2022 (`IdentityDatabase`, `CloneTenantDatabase`, `LogDatabase`) |
| `saas-db-migrator` | `Exited (0)` | Applies EF Core migration bundles and seeds the Root Portal (`tenetors.com`) + 4 subdomain storefronts (`tenant1`, `tenant2`, `finearts`, `lifestyles`) |
| `saas-dotnet-webapp` | `Up` | Multi-tenant .NET 8 storefront, authentication host, and `TenantProvisioningService` client |
| `saas-outbox-worker` | `Up` | Polls `LogDatabase.dbo.EmailOutboxMessages` every 30 seconds and dispatches SMTP emails |
| `saas-logging-api` | `Up` | Centralized application logging service |
| `saas-nginx` | `Up` | Reverse proxy terminating HTTPS (`443`) and routing root, subdomain, and custom tenant domains |
| `python-provisioner` | `Up (healthy)` | FastAPI service generating tenant Nginx server blocks (`/etc/nginx/conf.d/tenants/*.conf`) and SSL/TLS certificates |

---

## 2. User Roles

Each tenant store supports three distinct store-level roles alongside the platform `GlobalAdmin` role:

* **Admin (Store Owner):** Full store ownership, dashboard access, staff invitation (`TenantInvitation`), custom domain setup, catalog configuration, and page/theme settings.
* **Manager (Store Staff):** Operational store access (managing products, inventory, and customer orders) without owner-level administrative privileges.
* **Member (Buyer / Customer):** Storefront shopping, cart/checkout, and personal account/order history.

---

## 3. Use Case 1: Root Portal & Subdomain Sign-In / Logout Verification (Seed Data)

**Objective:** Verify that seeded users can sign in either from the **Root Portal (`https://tenetors.com`)**—automatically redirecting store owners to `https://{slug}.tenetors.com`—or directly on their store subdomain, display the `<email> ▾` dropdown, and log out cleanly.

### Verified Seeded Tenant Endpoints (`ROOT_DOMAIN=tenetors.com`)
* **Root Portal:** `https://tenetors.com` — `admin@system.com` (`GlobalAdmin` / Root `Admin` — stays on `https://tenetors.com`) (**Passed**)
* **Tenant 1 (`Tenant 1 Collections`):** `https://tenant1.tenetors.com` — `tenant1.admin@test.com` (redirects from `tenetors.com` -> `https://tenant1.tenetors.com`) (**Passed**)
* **Tenant 2 (`Tenant 2 Crafts`):** `https://tenant2.tenetors.com` — `tenant2.admin@test.com` (**Passed**)
* **Tenant 3 (`Arts`):** `https://finearts.tenetors.com` — `finearts@test.com` (**Passed**)
* **Tenant 4 (`LifeStyles`):** `https://lifestyles.tenetors.com` — `lifestyles@test.com` (**Passed**)

### Execution Steps
1. Open an Incognito/InPrivate browser window (`Ctrl + Shift + N`) and navigate to `https://tenetors.com`.
2. Click **Log in** (`/Auth/Login`) and sign in with `tenant1.admin@test.com` (`Focus@1nm`).
3. Confirm the browser URL automatically redirects from `https://tenetors.com` to **`https://tenant1.tenetors.com`** and displays **`tenant1.admin@test.com ▾`** in the top-left header.
4. Refresh the page (`F5`) to confirm session persistence via tenant-scoped HTTP-only cookies (`.App.AccessToken.<TenantId>` and `.App.RefreshToken.<TenantId>`).
5. Open the user dropdown and click **Log out** (`POST /Auth/Logout`), confirming the header reverts to **`Account: Log in / Register`**.

### Verification Results
* [x] Root Portal login (`admin@system.com`) authenticates and remains on `https://tenetors.com`.
* [x] Store Owner login on `https://tenetors.com` mints the target store JWT, sets the `.tenetors.com` cookie, and redirects to `https://{slug}.tenetors.com`.
* [x] Direct login at `https://{slug}.tenetors.com` authenticates with host-scoped cookies.
* [x] `TenantValidationMiddleware` blocks cross-tenant token replay (`403 Forbidden`) across separate tenant domains.

---

## 4. Use Case 2: New Store & User Registration (`tenetors.com` -> `{slug}.tenetors.com`)

**Objective:** Verify that a new store owner registers on `https://tenetors.com`, receives and verifies their email via `saas-outbox-worker`, triggers `ITenantProvisioningService.ProvisionTenantAsync` during `/Auth/VerifyLink`, and signs in on `tenetors.com` to land directly on `https://{slug}.tenetors.com` with their default `TenantTheme`, 8 `Page` records, and `<email> ▾` dropdown active immediately.

### Execution Steps
1. Stream outbox worker and provisioner logs in PowerShell:
   ```powershell
   docker logs -f saas-outbox-worker
   docker logs -f python-provisioner | Select-String -NotMatch "/health"
   ```
2. Navigate to `https://tenetors.com`.
3. Submit **Store Name** (`Demo Shop`), **Account Name (User)** (`demoshop`), **Email Address**, **Password**, and **Re-Password**.
4. Confirm redirect to `/Auth/VerifyEmailSent` and delivery of the verification email by `saas-outbox-worker` within **30 seconds**.
5. Click **Verify Email** in the email (`/Auth/VerifyLink`), confirming redirect to `/Auth/VerifyComplete` and `201 Created` from `python-provisioner`.
6. *(Local Dev Only)* Map `127.0.0.1 demoshop.tenetors.com` in Windows `hosts`, flush DNS, and reload Nginx (`docker exec saas-nginx nginx -s reload`). *(In production, wildcard DNS `*.tenetors.com` handles this automatically.)*
7. Click **Log in** on `https://tenetors.com` and sign in with the newly registered credentials.
8. Confirm automatic redirect to **`https://demoshop.tenetors.com`** with `Demo Shop` branding and the **`demoshop ▾` dropdown** active immediately on first login.

### Verification Results
* [x] `AccountService.CreateApplicationUserAccount` creates `ApplicationUser`, `Tenant` (`HostType.Subdomain`, `Host = "demoshop"`, `IsActive = true`), `TenantUserRole` (`TenantRole = "Admin"`, `IsActive = true`), default `TenantTheme`, and 8 default `Page` records in `CloneTenantDatabase`.
* [x] `saas-outbox-worker` delivers the verification email via SMTP within 30 seconds.
* [x] `AccountService.CompleteEmailVerification` triggers `ITenantProvisioningService.ProvisionTenantAsync` (`POST /provision-tenant` -> `201 Created`).
* [x] Signing in on `https://tenetors.com` redirects directly to `https://demoshop.tenetors.com` with the Admin dropdown menu active.

---

## 5. Operational Notes & Troubleshooting

| Issue / Behavior | Cause | Resolution |
| :--- | :--- | :--- |
| **`DNS_PROBE_FINISHED_NXDOMAIN` on new subdomain locally** | Windows `hosts` lacks the new `{slug}.tenetors.com` entry or browser cached negative DNS | Add `127.0.0.1 {slug}.tenetors.com` to `hosts`, run `ipconfig /flushdns`, and clear `edge://net-internals/#dns` / `chrome://net-internals/#dns` |
| **New tenant `.conf` not active until reload** | `python-provisioner` writes `.conf` to shared volume without signaling `saas-nginx` | Run `docker exec saas-nginx nginx -s reload` after provisioning a new tenant locally |
| **`502 Bad Gateway` after rebuilding `dotnet-webapp`** | `saas-nginx` cached the previous container IP on `shared-platform-net` | Run `docker restart saas-nginx` |
