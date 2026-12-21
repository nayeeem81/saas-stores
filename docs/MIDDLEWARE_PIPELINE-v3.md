# Multi-Tenant ASP.NET Core 8.0 Architecture, Middleware Pipeline & Dependency Injection Specification

This document provides a complete, file-by-file technical reference for the ASP.NET Core 8.0 request pipeline, custom multi-tenant middlewares, request-scoped dependent services, and Clean Architecture Dependency Injection (DI) registration modules (`Main.WebAppCore`, `Main.Infrastructure`, and `Main.Services`).

---

## Table of Contents

1. [End-to-End Architecture & Middleware Execution Order](#1-end-to-end-architecture--middleware-execution-order)
2. [Core Pipeline Rules & Security Boundaries](#2-core-pipeline-rules--security-boundaries)
3. [Custom Middlewares & Authorization Handlers (`Main.WebAppCore/Middlewares/`)](#3-custom-middlewares--authorization-handlers-mainwebappcoremiddlewares)
4. [Dependent Services & HTTP Context Extensions (`Main.WebAppCore/DependentServices/`)](#4-dependent-services--http-context-extensions-mainwebappcoredependentservices)
5. [Clean Architecture DI Composition (`Main.Infrastructure` & `Main.Services`)](#5-clean-architecture-di-composition-maininfrastructure--mainservices)
6. [Token Rotation & Cookie Isolation Lifecycle](#6-token-rotation--cookie-isolation-lifecycle)
7. [Code Audit Observations & Hardening Recommendations](#7-code-audit-observations--hardening-recommendations)

---

## 1. End-to-End Architecture & Middleware Execution Order

In `Main.WebAppCore/Program.cs`, incoming HTTP requests traverse Nginx reverse proxy and enter Kestrel in a strict top-to-bottom sequence. Every middleware is ordered to guarantee that **tenant identity is resolved before session, localization, token rotation, authentication, authorization, or antiforgery evaluation occurs**.

```text
Incoming HTTPS Request (e.g., https://tenant1.local)
  │
  ▼
[1] Nginx Reverse Proxy (saas-nginx)
  │   Terminates TLS, injects X-Forwarded-For, X-Forwarded-Host, X-Forwarded-Proto
  ▼
[2] UseForwardedHeaders (Program.cs)
  │   Rewrites Request.Host from internal container name to external tenant domain
  ▼
[3] TenantResolverMiddleware
  │   Extracts domain slug -> looks up TenantDataModel & TenantThemeModel (IMemoryCache)
  │   Populates scoped ITenantSetter (ResolvedTenantId, CurrentTenant) & HttpContext.Items["TenantId"]
  ▼
[4] TenantLoggingMiddleware
  │   Pushes TenantId into Serilog LogContext and records request duration (Stopwatch)
  ▼
[5] Exception Handling Boundary
  │   Development: UseDeveloperExceptionPage + UseMigrationsEndPoint
  │   Production:  GlobalExceptionHandlingMiddleware (redacts headers, logs to LogDbContext, redirects)
  ▼
[6] UseStatusCodePages & Conditional UseHttpsRedirection
  │   Skipped inside Docker (DOTNET_RUNNING_IN_CONTAINER == "true") since Nginx handles TLS
  ▼
[7] UseCors
  │   Evaluates cross-origin headers before static files and routing
  ▼
[8] UseWebOptimizer & UseStaticFiles
  │   Compiles LESS and serves static assets without session/auth overhead
  ▼
[9] UseRouting
  │   Matches controller/area route endpoints
  ▼
[10] TenantSessionMiddleware ──► UseSession
  │   Isolates session cookie per tenant: .Session.{ResolvedTenantId}
  ▼
[11] UseCustomLocalization
  │   Applies culture/localization settings
  ▼
[12] TokenRefreshMiddleware
  │   Checks .App.AccessToken.{TenantId}; if expired, rotates .App.RefreshToken.{TenantId}
  │   Writes new cookies & stores new JWT in HttpContext.Items["JwtBearer:Token"]
  ▼
[13] UseAuthentication (JwtBearer "Bearer")
  │   OnMessageReceived reads .App.AccessToken.{TenantId} and validates via ITokenService
  ▼
[14] TenantValidationMiddleware
  │   Blocks cross-tenant requests (403 Forbidden) if JWT TenantId != ResolvedTenantId
  ▼
[15] UseAuthorization (ApplicationUserRoleMiddleware)
  │   Evaluates policies: TenantAdmin, TenantContentManager, TenantMember
  ▼
[16] UseAntiforgery (TenantAntiforgeryOptionMiddleware)
  │   Validates tenant-scoped .AspNetCore.Antiforgery.{TenantId} & X-XSRF-TOKEN header
  ▼
[17] UseOutputCache ──► MapControllers / MapControllerRoute
      Executes MVC Controllers / Areas with EF Core Global Query Filters active
```

---

## 2. Core Pipeline Rules & Security Boundaries

| Pipeline Rule | Implementation Location | Architectural Rationale |
| :--- | :--- | :--- |
| **Forwarded Headers First** | `Program.cs` (`UseForwardedHeaders`) | Kestrel runs behind Nginx on `http://+:8080`. Clearing `KnownNetworks` and `KnownProxies` ensures Kestrel trusts `X-Forwarded-Host` and `X-Forwarded-For` from the Docker bridge network (`shared-platform-net`). |
| **Tenant Resolution Before Session & Auth** | `TenantResolverMiddleware` | Session cookie names (`.Session.{tenantId}`), JWT cookie names (`.App.AccessToken.{tenantId}`), antiforgery cookies, and EF Core `HasQueryFilter` all depend on `ITenantSetter.ResolvedTenantId`. |
| **Silent Refresh Before `UseAuthentication`** | `TokenRefreshMiddleware` | Allows expired access tokens to be rotated transparently using `.App.RefreshToken.{tenantId}` *before* `JwtBearer` challenges the request with `401 Unauthorized`. |
| **Cross-Tenant Guard After `UseAuthentication`** | `TenantValidationMiddleware` | Once `HttpContext.User` is populated, immediately compares the JWT `TenantId` claim against `ITenantSetter.ResolvedTenantId` and returns `403 Forbidden` on mismatch. |
| **Global Antiforgery Auto-Validation** | `Program.cs` (`AutoValidateAntiforgeryTokenAttribute`) | Automatically enforces CSRF validation on all unsafe HTTP methods (`POST`, `PUT`, `DELETE`, `PATCH`) across MVC controllers without manual `[ValidateAntiForgeryToken]` attributes on every action. |

---

## 3. Custom Middlewares & Authorization Handlers (`Main.WebAppCore/Middlewares/`)

### 3.1 `TenantResolverMiddleware`
* **File:** `Main.WebAppCore/Middlewares/TenantResolverMiddleware.cs`
* **Purpose:** Resolves the active tenant and theme on every incoming request and stores them in the request-scoped `ITenantSetter` and `HttpContext.Items["TenantId"]`.
* **Key Behavior:**
  * Calls `TenantResolutionExtensions.TryResolveTenantAsync` to extract and cache (`1 hour`) the `TenantDataModel` matching `context.Request.Host.Host`.
  * Fetches and caches (`tenanttheme_{ResolvedTenantId}`) the tenant's `TenantThemeModel`, falling back to a default font stack and empty logo path when no custom theme record exists.

```csharp
if (resolvedTenant != null)
{
    tenantSetter.ResolvedTenantId = resolvedTenant.ResolvedTenantId;
    tenantSetter.CurrentTenant = resolvedTenant;
    tenantSetter.CurrentTenant.ResolvedTenantId = resolvedTenant.ResolvedTenantId;
    tenantSetter.CurrentTenant.StoreType = resolvedTenant.StoreType;
    context.Items["TenantId"] = resolvedTenant.ResolvedTenantId;
    ...
}
await _next(context);
```

---

### 3.2 `TenantLoggingMiddleware`
* **File:** `Main.WebAppCore/Middlewares/TenantLoggingMiddleware.cs`
* **Purpose:** Enriches all downstream Serilog log entries with the active `TenantId` and measures end-to-end request execution time.
* **Key Behavior:**
  * Reads `context.Items["TenantId"]` (defaulting to `"Unknown-Tenant"` for unresolved hosts).
  * Wraps `_next(context)` inside `LogContext.PushProperty("TenantId", tenantId)` and logs HTTP method, path, response status code, and elapsed milliseconds in a `finally` block.

---

### 3.3 `GlobalExceptionHandlingMiddleware` & `ExceptionLoggingMiddleware`
* **Files:**
  * `Main.WebAppCore/Middlewares/GlobalExceptionHandlingMiddleware.cs`
  * `Main.WebAppCore/Middlewares/ExceptionLoggingMiddleware.cs`
* **Purpose:** Acts as the centralized production error boundary, persisting structured exception diagnostics to `LogDatabase` (`LogDbContext`) while showing safe user-friendly error pages.
* **Key Behavior:**
  * Maps 10+ specific .NET and EF Core exception types (`ArgumentException`, `KeyNotFoundException`, `TimeoutException`, `HttpRequestException`, `FileNotFoundException`, `IOException`, `DbUpdateConcurrencyException`, `DbUpdateException`, `InvalidOperationException`) to standardized error codes and HTTP status codes.
  * Extracts real client IP via `X-Forwarded-For` (`GetClientIpAddress`), reads seekable request bodies, and **strips sensitive headers** (`Authorization`, `Cookie`, `X-Api-Key`, `X-Access-Token`, `X-Secret-Token`, `Password`) before JSON serialization.
  * Persists the record via `IExceptionLoggingService.LogExceptionAsync(..., source: "MVC_WEB_APP")` and redirects the browser to `/Home/Error?errorCode={errorCode}&statusCode={statusCode}`.

---

### 3.4 `TenantSessionMiddleware`
* **File:** `Main.WebAppCore/Middlewares/TenantSessionMiddleware.cs`
* **Purpose:** Partitions ASP.NET Core session cookies per tenant so a user logged into multiple stores in the same browser never shares session state across tenants.
* **Key Behavior:**
  * Sets `Cookie.Name = $".Session.{tenantId}"`, locks `Cookie.Domain` to `context.Request.Host.Host`, enforces `HttpOnly = true`, `SameSite = SameSiteMode.Lax`, and a 30-minute `IdleTimeout`.

---

### 3.5 `TokenRefreshMiddleware`
* **File:** `Main.WebAppCore/Middlewares/TokenRefreshMiddleware.cs`
* **Purpose:** Intercepts expired or missing access token cookies before `UseAuthentication()` and performs silent refresh-token rotation.
* **Key Behavior:**
  * Bypasses `/Account/Login`, `/Auth/Login`, `/Account/Logout`, and `/Auth/Logout`.
  * Checks `.App.AccessToken.{ResolvedTenantId}` and validates it via `ITokenService.ValidateAndDecryptToken`.
  * If invalid or expired, reads `.App.RefreshToken.{ResolvedTenantId}`, calls `tokenService.RotateRefreshTokenAsync(..., 15, 7)` (15-minute access JWT, 7-day refresh token), appends updated cookies via `AuthorizationExtensions.AddTenantRefreshHeaderToken`, and stores the fresh JWT in `context.Items["JwtBearer:Token"]`.

---

### 3.6 `AuthenticationMiddleware`
* **File:** `Main.WebAppCore/Middlewares/AuthenticationMiddleware.cs`
* **Purpose:** Configures JWT Bearer authentication (`"Bearer"`) to authenticate users from tenant-scoped `HttpOnly` cookies rather than `Authorization` headers.
* **Key Behavior:**
  * Sets `RoleClaimType = "UserRole"`, `NameClaimType = "UserName"`, and `ClockSkew = TimeSpan.Zero`.
  * Hooks `JwtBearerEvents.OnMessageReceived` to read `.App.AccessToken.{tenantSetter.ResolvedTenantId}`, validate it with `ITokenService.ValidateAndDecryptToken`, assign `context.Principal`, and call `context.Success()`.

---

### 3.7 `TenantValidationMiddleware`
* **File:** `Main.WebAppCore/Middlewares/TenantValidationMiddleware.cs`
* **Purpose:** Prevents cross-tenant token replay or horizontal privilege escalation.
* **Key Behavior:**
  * Runs immediately after `UseAuthentication()`. If `context.User.Identity?.IsAuthenticated == true`, verifies that the `"TenantId"` claim inside the JWT matches `ITenantSetter.ResolvedTenantId`. On mismatch, short-circuits the pipeline with `403 Forbidden` (`"Cross-tenant identity access denied."`).

---

### 3.8 `TenantAuthorizationMiddleware`, `ApplicationUserRoleMiddleware` & `TenantRoleRequirementMiddleware`
* **Files:**
  * `Main.WebAppCore/Middlewares/TenantAuthorizationMiddleware.cs`
  * `Main.WebAppCore/Middlewares/ApplicationUserRoleMiddleware.cs`
  * `Main.WebAppCore/Middlewares/TenantRoleRequirementMiddleware.cs`
* **Purpose:** Enforces tenant-scoped role-based authorization policies across controllers and Razor views.
* **Policies Registered:**
  * `"TenantAdmin"` -> requires `AllowedRole = "Admin"`
  * `"TenantContentManager"` -> requires `AllowedRole = "ContentManager"`
  * `"TenantMember"` -> requires `AllowedRole = "Member"`
* **Validation Logic (`ApplicationUserRoleMiddleware`):** Grants `context.Succeed(requirement)` **only** when the authenticated user's JWT `"TenantId"` claim matches `_tenantSetter.ResolvedTenantId` **and** their `"UserRole"` claim matches `requirement.AllowedRole`.

---

### 3.9 `TenantAntiforgeryOptionMiddleware`
* **File:** `Main.WebAppCore/Middlewares/TenantAntiforgeryOptionMiddleware.cs`
* **Purpose:** Isolates CSRF/Antiforgery cookies per tenant via `IConfigureOptions<AntiforgeryOptions>`.
* **Key Behavior:**
  * Configures `Cookie.Name = $".AspNetCore.Antiforgery.{tenantId}"`, `Cookie.Domain = context.Request.Host.Host`, `HeaderName = "X-XSRF-TOKEN"`, and `SameSite = SameSiteMode.Lax` (safe for multi-tab navigation).

---

### 3.10 `SerilogMiddleware` & `TenantAssetResolver`
* **Files:**
  * `Main.WebAppCore/Middlewares/SerilogMiddleware.cs`
  * `Main.WebAppCore/Middlewares/TenantAssetResolverMiddleware.cs`
* **Key Behavior:**
  * **`AddSerilogConfiguration`:** Configures 4 Serilog sinks—colored Console output plus 3 daily rolling file streams under `/app/Logs` (`application-log-.txt`, `errors-log-.txt`, and `exceptions-log-.json` via `CompactJsonFormatter`) with 30-day retention and `Application`, `Environment`, `ThreadId`, and `MachineName` enrichers.
  * **`TenantAssetResolver`:** Resolves tenant logo paths from `_tenantSetter.CurrentTenant.TenantThemeModel?.LogoRelativeFilePath` (falling back to `"~/favicon.ico"`).

---

## 4. Dependent Services & HTTP Context Extensions (`Main.WebAppCore/DependentServices/`)

| File | Class / Interface | Responsibility & Isolation Mechanism |
| :--- | :--- | :--- |
| **`ResolvedTenantSetter.cs`** | `ResolvedTenantSetter : ITenantSetter` | Request-scoped single source of truth holding `ResolvedTenantId`, `CurrentTenant`, `User`, `HttpContextUserId`, `HttpContextTenantRole`, and audit metadata builders (`CreateMetaData`, `UpdateMetaData`, `DeleteMetaData`) stamped with `Bangladesh Standard Time` and `AppSettings.Current.EnumCountry`. |
| **`TenantResolutionExtensions.cs`** | `TenantResolutionExtensions` | Extracts the tenant slug from `HttpContext.Request.Host.Host` (`ResolveFromDomain`, `ResolveFromSubdomain`, `RemoveResevedWord` for `"www"`) and queries `ITenancyService.FindHostAsync` backed by a 1-hour `IMemoryCache` entry (`tenant_{tenantHost}`). |
| **`RoutePathExtensions.cs`** | `ReutePathExtensions` | Supports subdirectory tenant routing (`/kaiassociates/...`) by extracting the first path segment, storing it in `HttpContext.Items["TenantSubDirectoryName"]`, shifting `Request.PathBase` to `/{tenantName}`, and trimming `Request.Path` so standard MVC routes work unchanged. |
| **`MemoryCacheService.cs`** | `TenantCacheService : ITenantCacheService` | Prevents cross-tenant and cross-user cache collisions by automatically suffixing every cache key as `"{baseKey}:{ResolvedTenantId}:{HttpContextUserId}"` with sliding expiration protection. |
| **`LocalStorageService.cs`** | `LocalStorageService : IStorageService` | Implements two-stage file uploads under `wwwroot`: stages uploads in `TenantFileSessionRoot/{Products|AdminAds}` with `{tenantId}-{Type}-{userId}-{Guid}-{fileName}`, promotes committed files to `TenantProducts` / `TenantAdminAds`, and saves logos to `TenantLogos`. |
| **`ClaimsPrincipleExtensions.cs`** | `ClaimsPrincipalExtension` | Provides `IsInTenantRole(Guid currentTenantId, string expectedRole)`—grants immediate bypass to `"GlobalAdmin"` and otherwise verifies the exact composite claim `"TenantRole" == "{userId}:{tenantId}:{role}"`. |
| **`TokenExtensions.cs`** | `TenantSafetyCheckExtensions` | Helper `CheckContamination(resolvedTenantId, context)` verifying that an authenticated user's `"TenantId"` claim matches the active tenant context. |
| **`AppSettings.cs`** | `AppSettings` | Static holder (`AppSettings.Current`) populated at startup from `MyAppSettings` (`ConfigurationSettings`). |

---

## 5. Clean Architecture DI Composition (`Main.Infrastructure` & `Main.Services`)

`Program.cs` delegates all data, repository, email, and domain service registrations to modular extension methods so `Main.WebAppCore` remains decoupled from EF Core implementation details:

### 5.1 Database & Identity Registration (`Main.Infrastructure/RegisterDatabase.cs`)
* **`AddDatabase(IConfiguration)`** registers three isolated SQL Server `DbContext` instances with lazy-loading proxies enabled:
  1. **`IdentityAppDbContext`** (`IdentityAppConnection`) — Configured with ASP.NET Core Identity (`ApplicationUser`, `IdentityRole`), password complexity, lockout rules, unique email enforcement, `RequireConfirmedEmail`, and a **2-hour** `DataProtectionTokenProviderOptions` lifespan for email confirmation and password reset tokens.
  2. **`TenantDbContext`** (`TenantConnection`) — Enforces `IMustHaveTenant` global query filters (`HasQueryFilter`) using `ITenantSetter.ResolvedTenantId`.
  3. **`LogDbContext`** (`LogConnection`) — Stores `ExceptionLogs` and `EmailOutboxMessages` in `LogDatabase`.
  4. **`IUnitOfWork` (`UnitOfWork`)** — Registered as scoped for transactional persistence.

### 5.2 Repository & Crosscutting Registration (`Main.Infrastructure/RegisterRepositoryExtensions.cs`)
* **`AddRepository(IConfiguration)`** registers scoped repositories (`IApplicationUserRepository`, `ITenantRepository`, `ITenantInvitationRepository`, `ITenantUserRepository`, `IAdminPostRepository`, `IProductRepository`, `IPageRepository`, `IPanelRepository`, `ITokenRepository`, `IThemeRepository`, `IPagePanelSettingsRepository`, `IEmailOutboxRepository`) alongside `ITokenService` (`TokenService`).

### 5.3 Email & Domain Services (`RegisterEmailService.cs` & `Main.Services/RegisterServices.cs`)
* **`AddEmailService(IConfiguration)`** configures `FluentEmail` with the SMTP sender (`SmtpSettings:Server`, `Port`, `Username`, `Password`, `SenderEmail`, `SenderName`) and registers `IEmailSenderService` (`EmailSenderService`).
* **`AddService(IConfiguration)`** registers all scoped domain business services (`ITenancyService`, `IAccountService`, `IAdminPostService`, `IProductService`, `IPageService`, `IThemeService`).

---

## 6. Token Rotation & Cookie Isolation Lifecycle

```text
Browser                          WebApp Pipeline                              TokenService / DB
  │                                     │                                             │
  │── GET /Admin/Dashboard ────────────►│                                             │
  │   Cookies:                          │                                             │
  │   .App.AccessToken.{T1} (expired)   │                                             │
  │   .App.RefreshToken.{T1} (valid)    │                                             │
  │                                     │── [TenantResolverMiddleware]                │
  │                                     │   ResolvedTenantId = T1                     │
  │                                     │                                             │
  │                                     │── [TokenRefreshMiddleware]                  │
  │                                     │   ValidateAndDecryptToken(AccessToken)      │
  │                                     │   ──► Expired (returns null)                │
  │                                     │── RotateRefreshTokenAsync(Refresh, T1) ────►│
  │                                     │                                             │── Revoke old token
  │                                     │                                             │── Issue new JWT + Refresh
  │                                     │◄─ RotationResult { NewAccess, NewRefresh } ─│
  │                                     │── Set-Cookie: .App.AccessToken.{T1}         │
  │                                     │── Set-Cookie: .App.RefreshToken.{T1}        │
  │                                     │── HttpContext.Items["JwtBearer:Token"] = NewAccess
  │                                     │                                             │
  │                                     │── [UseAuthentication -> OnMessageReceived]  │
  │                                     │── [TenantValidationMiddleware]              │
  │                                     │   Claim("TenantId") == T1 (Pass)            │
  │                                     │── [ApplicationUserRoleMiddleware]           │
  │                                     │   Claim("UserRole") == "Admin" (Pass)       │
  │◄── 200 OK + Updated Cookies ────────│                                             │
```

---

## 7. Code Audit Observations & Hardening Recommendations

During inspection of your middleware and service files, the following concrete items were identified for future hardening:

1. **Read `HttpContext.Items["JwtBearer:Token"]` in `AuthenticationMiddleware.OnMessageReceived`:**
   * `TokenRefreshMiddleware` stores the rotated JWT in `context.Items["JwtBearer:Token"]` so the *current* request can authenticate immediately after rotation.
   * Currently, `AuthenticationMiddleware.cs` only checks `context.Request.Cookies.TryGetValue(accessCookieName, out var accessToken)` (which still contains the old expired cookie on that first request). Adding a fallback check for `context.HttpContext.Items["JwtBearer:Token"] as string` ensures rotated tokens authenticate seamlessly without requiring a second retry request.
2. **Cache Expiration Units in `TenantResolverMiddleware.cs`:**
   * `new System.TimeSpan(600)` passes `600` **ticks** (60 microseconds) rather than 600 seconds. Updating this to `TimeSpan.FromMinutes(10)` ensures tenant themes stay cached in memory as intended.
3. **Logo URL Path Consistency (`TenantAssetResolver` vs. `LocalStorageService`):**
   * `LocalStorageService.SaveTenantLogoAsync` saves logos to `/TenantLogos/{uniqueLogoFileName}`, whereas `TenantAssetResolver.GetLogoUrl()` builds `~/uploads/{tenantId}/logos/{LogoRelativeFilePath}`. Aligning both paths ensures uploaded tenant logos render reliably in views.
4. **Subdomain / `www.` Handling in `TenantResolutionExtensions.ResolveFromDomain`:**
   * `ResolveFromDomain` currently returns `segments[0]` directly without calling `RemoveResevedWord`, so a request to `www.tenant1.local` resolves `"www"` instead of `"tenant1"`. Calling `RemoveResevedWord` before returning `segments[0]` makes `www.` hosts resolve cleanly.
5. **Production Flag in `RegisterDatabase.cs`:**
   * `EnableSensitiveDataLogging()` and `EnableDetailedErrors()` are currently enabled unconditionally on all three `DbContext` registrations. Wrapping them in an `if (isDevelopment)` check prevents SQL parameter values from appearing in production logs.
6. **Persistent Docker Volume for `LocalStorageService`: DONE**
   * Because `LocalStorageService` writes uploaded files to `/app/wwwroot/TenantLogos`, `TenantProducts`, `TenantAdminAds`, and `TenantFileSessionRoot`, mounting a named Docker volume (e.g., `tenant_uploads:/app/wwwroot/TenantLogos` or persisting `/app/wwwroot` upload folders) in `docker-compose.yml` ensures uploaded store images survive container rebuilds.
