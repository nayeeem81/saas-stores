<img width="1765" height="783" alt="tensor-lens-adjusted5" src="https://github.com/user-attachments/assets/f24c4262-3f22-49de-86a6-ef37ab839cfc" />

# Multi-Tenant SAAS Stores (ASP.NET Core MVC, .NET 8)

[Documentation Home](docs/README.md) â€¢ [Deployment & Operations Runbook](docs/DEPLOYMENT.md) â€¢ [Deployment Runbook v2](docs/DEPLOYMENT-v2.md) â€¢ [Deployment Runbook v3](docs/DEPLOYMENT-v3.md) â€¢ [Middleware Pipeline & Security Architecture](docs/MIDDLEWARE_PIPELINE-v3.md) â€¢ [Domain Models & Database Architecture](docs/DOMAIN-MODELS.md) â€¢ [Authentication & Onboarding Runbook](docs/AUTH-TESTING.md) â€¢ [Contributing](docs/CONTRIBUTING.md) â€¢ [Security Policy](docs/SECURITY.md) â€¢ [License](docs/LICENSE.txt) â€¢ [YouTube Playlist](https://youtube.com) â€¢ [Code Fostering (GitHub Repository)](#code-fostering-github-repository) â€¢ [Author Note](#author-note)

---

## Table of Contents

- [Project Overview](#project-overview)
- [Documentation Index](#documentation-index)
- [Store Features](#store-features)
- [Quick Start â€” Installation & Setup](#quick-start--installation--setup)
- [Architecture & Tutorial Notes](#architecture--tutorial-notes)
- [Program.cs & Middleware Pipeline](#programcs--overview)
- [Token Refresh & Security](#token-refresh-sequence-diagram)
- [Solution Architecture (.NET 8.0)](#solution-architecture-net-80)
- [Progress & Timeline (Condensed)](#progress--timeline-condensed)
- [Code Fostering & Author Note](#code-fostering-github-repository)
- [Contact & License](#contact--license)

---

## Project Overview

This repository contains a multi-tenant store implementation using ASP.NET Core MVC targeting .NET 8. It follows a monolithic, clean-architecture approach with a focus on separation of concerns, Identity membership, and multi-tenant readiness. The solution includes a web project (Razor Pages / MVC), infrastructure and data layers, and a Worker Service for background tasks such as email outbox processing.

The project is intended as a template and learning resource for building multi-tenant SaaS applications with practical guidance on configuration, tenant isolation, and deployment.

---

## Documentation Index

All technical runbooks, architectural specs, and verification guides live inside the [`docs/`](docs/README.md) directory:

| Document | Description |
| :--- | :--- |
| [Documentation Home](docs/README.md) | Master documentation portal inside `docs/` |
| [Deployment & Operations Runbook](docs/DEPLOYMENT.md) | Primary Docker Compose deployment guide, environment setup, EF Core CLI migrations, and troubleshooting |
| [Deployment Runbook v2](docs/DEPLOYMENT-v2.md) | Iterative deployment runbook revision (v2) |
| [Deployment Runbook v3](docs/DEPLOYMENT-v3.md) | Iterative deployment runbook revision (v3) |
| [Middleware Pipeline & Security Architecture](docs/MIDDLEWARE_PIPELINE-v3.md) | File-by-file ASP.NET Core 8.0 request pipeline, custom middlewares, DI composition, and audit notes |
| [Domain Models & Database Architecture](docs/DOMAIN-MODELS.md) | Entity mappings across `IdentityDatabase`, `CloneTenantDatabase`, and `LogDatabase` |
| [Authentication & Onboarding Runbook](docs/AUTH-TESTING.md) | Post-deployment verification procedures for sign-in/logout, subdomain redirects, and store registration |
| [CI/CD Branch Promotion & GHCR Pipeline](docs/CI-CD-WORKFLOW.md) | Automated GitHub Actions workflows, `master -> test -> production` branch promotion, and GHCR image builds |
| [Publish Commands Help](docs/PublishCommandsHelp.txt) | Quick command reference for publishing and operations |
| [Contributing Guidelines](docs/CONTRIBUTING.md) | Contribution workflow, coding standards, and black-box testing instructions |
| [Security Policy](docs/SECURITY.md) | Supported versions and vulnerability reporting guidelines |
| [MIT License](docs/LICENSE.txt) | Full MIT License text |

---

## Store Features
- Tenant hosting modes: domain, subdomain, subdirectory â€” tenant resolution by middleware. (domain is tested) [Domain resolved & Isolated Page Settings](https://youtu.be/f5OsQIjiqWQ?si=XAH71ESAGATMIPXZ)
- Tenant home page: public storefront per tenant with theme, [logo](https://youtu.be/mAzMkRouGys?si=xTOPki61ezr8ik5v), hero/banner, and contact info. [Home Page](https://youtu.be/-LjX4LwCpa8?si=WelrB2nSTxWe89Zm)
- Page settings (tenant-scoped): store name, description, contact, localization, theme selection, and custom pages (organize the home page with own products and template panels via drag & drop).
[Configure Home Page (using templates) - Tenant 2](https://youtu.be/HKa_ty44JhI)
- Product catalog (public): tenant-specific product list with tenant-aware caching (with multiple images per product).
- Product view (public): product details page with images, price, description and add-to-cart UI; renders tenant branding. [Product Details](https://youtu.be/CReGc1Pq6E0?si=Y_mr1SRGCcqN24jf)
- Product admin:
  - List: grid showing only current-tenant products.
  - View: admin view of product details.
  - Edit/Create: forms for title, description, price, inventory, categories, variants, validation, and media uploads.
- Media & logo upload: tenant-scoped asset upload via `IStorageService` (local by default) and resolved by `ITenantAssetResolver`.
- Authentication & authorization: shared identity with tenant-scoped policies (e.g. `TenantAdmin`); token refresh middleware and tenant-isolated JWT cookies.

Based on Tenant Request (Extension):

- Session & isolation: tenant-scoped session cookie names via `TenantSessionMiddleware` and DB query filters enforcing tenant isolation.
- Background processing: Worker Service for email outbox (SMTP configured under `SmtpSettings`) and other background tasks.
- Deployment & config: Nginx reverse proxy, local host-file setup for tenants, Kestrel settings, and `appsettings.*` for connection strings and tenant settings.
- Extensibility: storage, caching, and logging are pluggable (swap `LocalStorageService` for cloud storage implementations).

Notes:
- Keep cache keys and cookie names tenant-scoped (include `TenantId`).
- Ensure admin operations are protected by the tenant authorization policy.

---

## Quick Start â€” Installation & Setup
1) [Step 1: VS 2026 Download](https://youtu.be/JX4WnexPvPE) 
2) [Step 2.0 Download SQL Server Express](https://youtu.be/mvb8XGVaHDQ?si=d-hAprSIAfwubz_R)
3) [Step 2.1 SQL Server (For Exploration)](https://youtu.be/n7fg_V2-5FU?si=JBN0xZxoC2l0_qSJ)
4) [Step 3 Clone Git Hub Repository](https://youtu.be/2zRAFTmoNdM?si=Y8Bx5RrJkWDVn_th)
5) [Step 4 Create Database (Add Migration & Update Database)](https://youtu.be/a2VEGjYfk8Q?si=4geGYzeJl0Y6n_kd)
6) [Step 5 Copy and Paste Host File (Know the database)](https://youtu.be/N8gvuxiHJ8w?si=jHxS0VjMQShiIfQZ)
7) [Step 6 - Download Nginx, Add Settings, Create Certificate](https://youtu.be/to3lt2XTuqI?si=FZwUY7Oo_TKi_zBl)
8) [Step 7 Run The Application and Nginx, Test in Browser](https://youtu.be/Q2j-4RyEliY?si=TCIoO9aOWubE4d_D)

Configuration (NGINX, HOST FILE)

Download the zip file for copy and paste in the required places shown in the video. [Commands.zip](https://github.com/user-attachments/files/31552456/Commands.zip)

Run the solution (from Visual Studio or CLI):

- To run the web app project: `dotnet run --project src/YourWebProject/YourWebProject.csproj`
- To run the worker service: `dotnet run --project src/OutboxEmailSender.WorkerService/OutboxEmailSender.WorkerService.csproj`
- Video: [Run the Worker Service](https://youtu.be/0g1k6J7r5xM?si=3X8j2n9q4v0W7Z1G)

Configuration

- Update connection strings and tenant settings in `appsettings.Development.json` or use environment variables.
- SMTP settings used by the Worker Service are in configuration under the `SmtpSettings` section (`Server`, `Port`, `Username`, `Password`, `SenderEmail`, `SenderName`).

Notes

- The worker service polls the email outbox and sends messages; ensure SMTP and database configuration are available before running it.

---

## Architecture & Tutorial Notes

- Project structure follows a monolithic-clean approach: Web (UI), Infrastructure (DB, Email), Application (services), and Data/Entities.
- Identity is integrated and uses a shared database for identity and business entities.
- Tenant resolution is domain-based by default (local testing supported). The code includes query filters and middleware hooks to enforce tenant isolation.

Quick example â€” run the worker locally

1. Ensure `appsettings.Development.json` contains a valid connection string and `SmtpSettings`.
2. Start the database (localdb or Docker container).
3. Run the Worker Service project from Visual Studio or CLI to process the email outbox. [Run the Worker Service](https://youtu.be/0g1k6J7r5xM?si=3X8j2n9q4v0W7Z1G)

This document explains the composition of the ASP.NET Core entry pipeline (`Program.cs`) and all directly related code files inspected in the repository. It is intended for maintainers who need to understand tenancy handling, token refresh behavior, exception logging, session scoping per-tenant, and local storage services.

### Environment
- Target Framework: .NET 8
- C# language version: 12.0
- App type: ASP.NET Core web application (Razor Pages / MVC controllers present)

### Goals
- Describe what `Program.cs` wires up (DI, middleware, key features)
- Provide file-by-file explanations for each middleware and dependent service referenced from `Program.cs`
- Provide diagrams that explain request flow and token refresh flow

---

## Program.cs â€” overview

Key responsibilities performed in `Program.cs`:
- Build `WebApplication` and configure Kestrel to read from configuration
- Map application configuration section `MyAppSettings` into a `ConfigurationSettings` object and store in `AppSettings.Current`
- Register common framework services: controllers with views, session, memory cache, HTTP context accessor, antiforgery, output cache
- Register tenant-related services (`ITenantSetter`, `IStorageService`, `ITenantAssetResolver`, `ITenantCacheService`)
- Configure Serilog (via `AddSerilogConfiguration` and `Host.UseSerilog`)
- Apply custom service registration extension methods (`AddDatabase`, `AddRepository`, `AddService`, `AddEmailService`, `AddCustomLocalization`, `AddAuthorizations`, `AddAuthentication`)
- Wire middleware in a particular order to support multi-tenancy, token refresh, authentication/authorization, antiforgery, static files, and output caching

Key code excerpts (representative):

```csharp
// Ensure Kestrel hooks into your appsettings.json "Kestrel" section
builder.WebHost.ConfigureKestrel((context, options) =>
{
	options.Configure(context.Configuration.GetSection("Kestrel"));
});

AppSettings.Current = builder.Configuration.GetSection("MyAppSettings").Get<ConfigurationSettings>()!;

builder.Services.AddHttpContextAccessor();
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(...);

builder.Services.AddScoped<ITenantSetter, ResolvedTenantSetter>();
builder.Services.AddScoped<IStorageService, LocalStorageService>();

// Serilog
builder.AddSerilogConfiguration();
builder.Host.UseSerilog();

// Build
var app = builder.Build();

// Forwarded headers
app.UseForwardedHeaders(forwardedHeadersOptions);

// Tenancy / Logging / Exception handling
app.UseMiddleware<TenantResolverMiddleware>();

app.UseMiddleware<TenantLoggingMiddleware>();

if (app.Environment.IsDevelopment()) { app.UseDeveloperExceptionPage(); }

else { app.UseMiddleware<GlobalExceptionHandlingMiddleware>(); }

// Static files, routing, session, localization, token refresh, auth, tenant validation, authorization

app.UseWebOptimizer();

app.UseStaticFiles();

app.UseRouting();

app.UseMiddleware<TenantSessionMiddleware>();

app.UseSession();

app.UseCustomLocalization();

app.UseMiddleware<TokenRefreshMiddleware>();

app.UseAuthentication();

app.UseMiddleware<TenantValidationMiddleware>();

app.UseAuthorization();

app.UseAntiforgery();

app.UseOutputCache();

app.MapControllers();

await app.RunAsync();
```

---

### Middlewares

- **TenantResolverMiddleware** (`Main.WebAppCore/Middlewares/TenantResolverMiddleware.cs`)
  - Purpose: Resolve the requested tenant from the incoming request host (domain/subdomain) and populate the `ITenantSetter` and `HttpContext.Items` with the tenant id and theme.
  - Dependencies: `ITenantSetter`, `ITenancyService`, `IThemeService`, `IMemoryCache`
  - Behavior: Uses a cached tenancy lookup, caches tenant theme, sets tenant info in `tenantSetter` and `HttpContext.Items["TenantId"]`.

  ```csharp
  TenantDataModel? resolvedTenant =
	  await TenantResolutionExtensions.TryResolveTenantAsync(context, tenancyService, memoryCache);

  if (resolvedTenant != null)
  {
	  tenantSetter.ResolvedTenantId = resolvedTenant.ResolvedTenantId;
	  tenantSetter.CurrentTenant = resolvedTenant;
	  context.Items["TenantId"] = resolvedTenant.ResolvedTenantId;
  }
  await _next(context);
  ```

- **TenantLoggingMiddleware** (`Main.WebAppCore/Middlewares/TenantLoggingMiddleware.cs`)
  - Purpose: Push the resolved `TenantId` into Serilog's `LogContext` for per-tenant structured logging and measure request duration. [Tenant Logging](https://youtu.be/-lMSkP7ynPY?si=JyP2gglbuAtYgrj0)
  - Behavior: Reads `HttpContext.Items["TenantId"]`, defaults to `"Unknown-Tenant"`, wraps request in `LogContext.PushProperty` and logs at the end including elapsed ms and response code.

  ```csharp
  using (LogContext.PushProperty("TenantId", tenantId))
  {
	 await _next(context);
	 Log.ForContext<TenantLoggingMiddleware>().Information("Tenant: {TenantId} | {RequestMethod} {RequestPath} responded {StatusCode} in {Elapsed:0.0000} ms", ...);
  }
  ```

- **GlobalExceptionHandlingMiddleware** (`Main.WebAppCore/Middlewares/GlobalExceptionHandlingMiddleware.cs`)
  - Purpose: Centralized catch-all error handler for non-development environments. Logs exception details via `IExceptionLoggingService` and redirects to a user-friendly error page.
  - Behavior: Maps exception types to error codes/status messages, captures request context (URL, headers, body if buffered), determines client IP using `X-Forwarded-For`, logs via `ExceptionLoggingService`, and redirects to `/Home/Error` with query params.

  ```csharp
  catch (Exception exception)
  {
	  await HandleExceptionAsync(context, exception, exceptionLoggingService, tenantSetter);
  }
  ```

  Important: Uses `ExceptionLoggingService` to persist errors into a Log DB; sensitive headers are filtered before serialization.

- **TenantSessionMiddleware** (`Main.WebAppCore/Middlewares/TenantSessionMiddleware.cs`)
  - Purpose: Per-request manipulation of session cookie options so that session cookie names are tenant-scoped. Ensures session isolation per tenant.
  - Behavior: If `tenantSetter.ResolvedTenantId` is set, it sets `Cookie.Name` to `".Session.{tenantId}"` and other cookie properties for the current request's `SessionOptions`.

  ```csharp
  _globalSessionOptions.Value.Cookie.Name = $".Session.{tenantId}";
  ```

- **TokenRefreshMiddleware** (`Main.WebAppCore/Middlewares/TokenRefreshMiddleware.cs`)
  - Purpose: Intercept requests and attempt to rotate the access token using a refresh token when the access token is missing or invalid.
  - Behavior:
    - Skips certain auth endpoints (login/logout)
    - Checks for access token cookie `".App.AccessToken.{tenantId}"`, validates it via `ITokenService.ValidateAndDecryptToken`
    - If the access token is invalid or absent but a refresh cookie `".App.RefreshToken.{tenantId}"` exists, it calls `tokenService.RotateRefreshTokenAsync`
    - On successful rotation, writes new cookies/headers via `AuthorizationExtensions.AddTenantRefreshHeaderToken` and places the new access token in `context.Items["JwtBearer:Token"]` so downstream `JwtBearer` middleware will read it

  ```csharp
  if (context.Request.Cookies.TryGetValue(refreshCookieName, out var refreshToken))
  {
	  var rotationResult = await tokenService.RotateRefreshTokenAsync(refreshToken.ToString(), tenantSetter.ResolvedTenantId, 15, 7);
	  if (rotationResult != null) {
		  await AuthorizationExtensions.AddTenantRefreshHeaderToken(context, tenantSetter.ResolvedTenantId, rotationResult, 15, 7);
		  context.Items["JwtBearer:Token"] = rotationResult.AccessToken;
	  }
  }
  await _next(context);
  ```

- **TenantValidationMiddleware** (`Main.WebAppCore/Middlewares/TenantValidationMiddleware.cs`)
  - Purpose: Protect against cross-tenant access by ensuring the authenticated token's `TenantId` claim matches the active routing tenant.
  - Behavior: If user is authenticated, compares token `TenantId` claim to `tenantSetter.ResolvedTenantId` and returns `403` if mismatch.

---

## Token refresh sequence diagram

Below is a sequence diagram that describes the token refresh flow used by `TokenRefreshMiddleware`.

```mermaid
sequenceDiagram
  participant Browser
  participant WebApp as WebApp (Middleware)
  participant TokenSvc as TokenService
  participant Auth as AuthServer

  Browser->>WebApp: HTTP request (expired or missing access token)
  WebApp->>TokenSvc: ValidateAccessToken(cookie)
  TokenSvc-->>WebApp: Access token invalid/expired
  WebApp->>Browser: (reads refresh token cookie sent with request)
  WebApp->>TokenSvc: ExchangeRefreshToken(refreshToken)
  TokenSvc->>Auth: Refresh token request (client creds)
  Auth-->>TokenSvc: New access token + (optional) refresh token
  TokenSvc-->>WebApp: Return new tokens
  WebApp->>Browser: Set-Cookie: new access token, (new refresh token)
  WebApp->>WebApp: Retry original request with new access token
  WebApp-->>Browser: Return original endpoint response
```

---

### Dependent services and helpers

- **ResolvedTenantSetter** (`Main.WebAppCore/DependentServices/ResolvedTenantSetter.cs`)
  - Implements `ITenantSetter`: stores `CurrentTenant`, `ResolvedTenantId`, helper properties for `HttpContext.User` id and tenant role, and metadata helpers (`CreateMetaData`/`UpdateMetaData`/`DeleteMetaData`) that embed tenant/user/time info.

  ```csharp
  public DateTime GetLocalNow() {
	  string timeZoneId = "Bangladesh Standard Time";
	  var userTimeZone = TimeZoneInfo.FindSystemTimeZoneById(timeZoneId);
	  return TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, userTimeZone);
  }
  ```

- **LocalStorageService** (`Main.WebAppCore/DependentServices/LocalStorageService.cs`)
  - Purpose: Save tenant static assets (logos, session image files) in filesystem under web root and move them from session staging to tenant destination folders.
  - Key behavior: Creates tenant-specific folders, writes files to them, returns relative URLs (e.g., `/TenantLogos/filename`)

- **TenantResolutionExtensions** (`Main.WebAppCore/DependentServices/TenantResolutionExtensions.cs`)
  - Purpose: Helper extension that resolves the tenant host/subdomain from `HttpContext` and uses `ITenancyService` and `IMemoryCache` to cache tenancy lookup.

### Models and Interfaces

- **ConfigurationSettings** (`Main.Common/Models/ConfigurationSettings.cs`): Holds numeric and enum configuration values (`EnumCountry`, `EnumCurrency`, `PostImageSize`) mapped from config at `MyAppSettings`.
- **AppSettings** (`Main.WebAppCore/DependentServices/AppSettings.cs`): Static holder for mapped `ConfigurationSettings`: `AppSettings.Current`
- **ITenantSetter** (`Main.Infrastructure/ITenantSetter.cs`): Interface used across infrastructure and services to access tenant-aware metadata and helper methods.
- **IExceptionLoggingService** (`Main.Infrastructure/ICrosscuttingServices/IExceptionLoggingService.cs`): Interface used by `GlobalExceptionHandlingMiddleware` to persist exceptions into storage and query them.
- **ITokenService** (`Main.Infrastructure/ICrosscuttingServices/ITokenService.cs`): Token operations used by `TokenRefreshMiddleware`: `ValidateAndDecryptToken`, `RotateRefreshTokenAsync`, `GenerateAccessToken`, `GenerateRefreshToken`, `SaveRefreshToken`, `RevokeUserRefreshTokensAsync`.
- **ITenancyService** (`Main.Services/IServices/ITenancyService.cs`): Service to find tenant by host name (`FindHostAsync`).
- **IThemeService** (`Main.Services/IServices/IThemeService.cs`): Service for tenant themes (`GetThemeByTenantAsync`, `GetTenantThemeAsync`, `UpdateTenantThemeAsync`).

### ExceptionLoggingService
- `Main.Infrastructure/CrosscuttingHelperServices/ExceptionLoggingService.cs`
  - Concrete implementation of `IExceptionLoggingService` that persists exception logs into a `LogDbContext`, handles duplicate recent occurrences by incrementing occurrence count, and truncates long request headers/bodies. [Global Exception Logging](https://youtu.be/BUOWSoEFlPQ?si=skNsM_GlDxuwYPy5)

---

## Diagrams

1) **HTTP request pipeline (simplified, top-to-bottom execution order):**

```text
Client --> [Ingress (Nginx / Proxy)] --> Forwarded Headers middleware
	--> TenantResolverMiddleware (resolve tenant, set HttpContext.Items["TenantId"]) 
	--> TenantLoggingMiddleware (push TenantId into LogContext, measure request)
	--> DeveloperExceptionPage OR GlobalExceptionHandlingMiddleware (catch unhandled exceptions in production)
	--> StatusCodePages
	--> HTTPS Redirection
	--> CORS
	--> WebOptimizer (asset pipeline)
	--> StaticFiles
	--> Routing
	--> TenantSessionMiddleware (adjust session cookie name per tenant)
	--> Session
	--> UseCustomLocalization
	--> TokenRefreshMiddleware (validate access token, try refresh with refresh token)
	--> Authentication (unpack claims principal)
	--> TenantValidationMiddleware (ensure token tenant matches resolved tenant)
	--> Authorization
	--> Antiforgery
	--> OutputCache
	--> Endpoint execution (Controllers/Pages)
```

2) **Token refresh flow (`TokenRefreshMiddleware`):**

```text
Request arrives -> skip if path is Login/Logout ->
Check access cookie ".App.AccessToken.{tenantId}" ->
  if access token present and ValidateAndDecryptToken succeeds -> continue pipeline
  else -> check refresh cookie ".App.RefreshToken.{tenantId}" ->
	 if refresh exists -> call RotateRefreshTokenAsync(refresh, tenantId, accessExpiry, refreshExpiry)
		 if rotation succeeds ->
			 write new cookies/headers via AuthorizationExtensions.AddTenantRefreshHeaderToken
			 set context.Items["JwtBearer:Token"] = newAccessToken
			 continue pipeline (Authentication middleware will consume new token)
		 else -> continue pipeline without token (request may be anonymous or fail later)
	 else -> continue pipeline
```

---

## Configuration notes

- **Kestrel:** `Program.cs` configures Kestrel via `builder.WebHost.ConfigureKestrel((context, options) => options.Configure(context.Configuration.GetSection("Kestrel")))`. Ensure `appsettings.json` contains a `Kestrel` section when hosting with Kestrel-specific options.
- **AppSettings mapping:** `AppSettings.Current` is assigned from configuration section `"MyAppSettings"` and mapped to `ConfigurationSettings` class. Verify `MyAppSettings` exists in `appsettings.json` and contains `EnumCountry`/`EnumCurrency`/`PostImageSize` entries in expected formats.
- **Session:** `IdleTimeout` is set to 30 minutes and `TenantSessionMiddleware` overrides `Cookie.Name` per-tenant using the resolved tenant id.

---

## Located extension methods and consolidated token flow

Below is every extension method referenced from `Main.WebAppCore/Program.cs` with the file path and a short representative excerpt:

- **AddSerilogConfiguration** (`Main.WebAppCore/Middlewares/SerilogMiddleware.cs`)
  ```csharp
  public static WebApplicationBuilder AddSerilogConfiguration(this WebApplicationBuilder builder)
  {
  	Log.Logger = new LoggerConfiguration()
  		.MinimumLevel.Information()
  		.Enrich.FromLogContext()
  		.WriteTo.Console(...)
  		.CreateLogger();
  	builder.Logging.ClearProviders();
  	builder.Logging.AddSerilog(Log.Logger);
  	return builder;
  }
  ```

- **AddExceptionLoggingMiddleware** (`Main.WebAppCore/Middlewares/ExceptionLoggingMiddleware.cs`)
  ```csharp
  public static IServiceCollection AddExceptionLoggingMiddleware(this IServiceCollection services, IConfiguration configuration)
  {
  	services.AddScoped<IExceptionLoggingService, ExceptionLoggingService>();
  	return services;
  }
  ```

- **AddDatabase** (`Main.Infrastructure/RegisterDatabase.cs`)
  ```csharp
  public static IServiceCollection AddDatabase(this IServiceCollection services, IConfiguration configuration)
  {
  	var connectionString = configuration.GetConnectionString("DefaultConnection");
  	services.AddDbContext<TenantDbContext>(options => options.UseSqlServer(connectionString));
  	services.AddDbContext<IdentityAppDbContext>(...) 
  		.AddIdentity<ApplicationUser, IdentityRole>(...);
  	services.AddScoped<IUnitOfWork, UnitOfWork>();
  	return services;
  }
  ```

- **AddRepository** (`Main.Infrastructure/RegisterRepositoryExtensions.cs`)
  ```csharp
  public static IServiceCollection AddRepository(this IServiceCollection services, IConfiguration configuration)
  {
  	services.AddScoped<IApplicationUserRepository, ApplicationUserRepository>();
  	services.AddScoped<ITokenRepository, TokenRepository>();
  	services.AddScoped<ITokenService, TokenService>();
  	return services;
  }
  ```

- **AddService** (`Main.Services/RegisterServices.cs`)
  ```csharp
  public static IServiceCollection AddService(this IServiceCollection services, IConfiguration configuration)
  {
  	services.AddScoped<ITenancyService, TenancyService>();
  	services.AddScoped<IAccountService, AccountService>();
  	return services;
  }
  ```

- **AddEmailService** (`Main.Infrastructure/RegisterEmailService.cs`)
  ```csharp
  public static IServiceCollection AddEmailService(this IServiceCollection services, IConfiguration configuration)
  {
  	var smtpSection = configuration.GetSection("SmtpSettings");
  	services.AddFluentEmail(smtpSection["SenderEmail"], smtpSection["SenderName"])
  			.AddSmtpSender(...);
  	services.AddScoped<IEmailSenderService, EmailSenderService>();
  	return services;
  }
  ```

- **AddCustomLocalization / UseCustomLocalization** (`ResourceLibrary/RegisterLocalizationExtensions.cs`)
  ```csharp
  public static IServiceCollection AddCustomLocalization(this IServiceCollection services)
  {
  	services.AddLocalization();
  	services.AddControllersWithViews()
  		.AddViewLocalization()
  		.AddDataAnnotationsLocalization(...);
  	return services;
  }
  public static IApplicationBuilder UseCustomLocalization(this IApplicationBuilder app)
  {
  	app.UseRequestLocalization(...);
  	return app;
  }
  ```

- **AddAuthorizations** (`Main.WebAppCore/Middlewares/TenantAuthorizationMiddleware.cs`)
  ```csharp
  public static IServiceCollection AddAuthorizations(this IServiceCollection services, IConfiguration configuration)
  {
  	services.AddScoped<IAuthorizationHandler, ApplicationUserRoleMiddleware>();
  	services.AddAuthorization(options => { options.AddPolicy("TenantAdmin", ...); });
  	return services;
  }
  ```

- **AddAuthentication** (`Main.WebAppCore/Middlewares/AuthenticationMiddleware.cs`)
  ```csharp
  builder.Services.AddAuthentication()
  	.AddJwtBearer("Bearer", options =>
  	{
  		options.TokenValidationParameters = new TokenValidationParameters { ... };
  		options.Events = new JwtBearerEvents
  		{
  			OnMessageReceived = context =>
  			{
  				var tenantSetter = context.HttpContext.RequestServices.GetRequiredService<ITenantSetter>();
  				var accessCookieName = $".App.AccessToken.{tenantSetter.ResolvedTenantId}";
  				if (context.Request.Cookies.TryGetValue(accessCookieName, out var accessToken))
  				{
  					var tokenService = context.HttpContext.RequestServices.GetRequiredService<ITokenService>();
  					var validateResult = tokenService.ValidateAndDecryptToken(accessToken, out _);
  					if (validateResult != null) { context.Principal = validateResult; context.Success(); }
  				}
  				return Task.CompletedTask;
  			}
  		};
  	});
  ```

- **AddWebOptimizer / UseWebOptimizer** (`Main.WebAppCore/Program.cs`): Provided by the `WebOptimizer` NuGet package.
- **AddOutputCache / UseOutputCache** (`Main.WebAppCore/Program.cs`): Provided by Microsoft output caching.
- **AuthorizationExtensions.AddTenantRefreshHeaderToken** (`Main.WebAppCore/AuthorizationExtensions.cs`): Writes rotated `.App.AccessToken.{tenantId}` and `.App.RefreshToken.{tenantId}` cookies.

---

## Known risks and suggestions

- Global exception handling redirects to `/Home/Error` with query string parameters. When building APIs, consider returning JSON `ProblemDetails` for API endpoints instead of redirecting.
- Token rotation: The middleware rotates tokens for the current request if a refresh token is valid and inserts the new access token into `context.Items["JwtBearer:Token"]`. Ensure your authentication scheme reads that item before validating the token.
- Session cookie name mutation uses `IOptions<SessionOptions>.Value` per request; consider using a request-scoped wrapper to avoid concurrency surprises.
- Tenant cookie naming and file paths should be validated for characters and length to avoid invalid cookie names or file system errors.

---

## Progress & Timeline (Condensed)

- **May 2026:** Began migration from legacy .NET Framework 4.6 to ASP.NET Core. Evaluated Identity membership and cross-platform support.
- **June 2026:** Modernized the solution; targeted .NET 8 after resolving package compatibility and build issues.
- **Julyâ€“Sep 2026:** Focused on multi-tenant architecture, query filters, middleware, and deployment considerations.
- **Octâ€“Dec 2026:** Containerized multi-tenant stack with Docker Compose, Nginx reverse proxy, Python certificate provisioner, and transactional email outbox worker.

---

## Code Fostering (GitHub Repository)

With the knowledge of technology-based work experiences, I can prepare a container (consider a GitHub repository). It is a part of fostering education (knowledge and experience-based delivery of code). In the fostering process, code is a part of education so engineers can read, learn, enrich, and adopt itâ€”turning code into a software product usable in a production environment, not just a prototype.

### Hardware Fostering
To make code fostering working and impactful, stack technologies, domain, hardware, and datacenter vendors hosting them are all part of the ecosystem.

### Service Fostering
Maintainers, the operation of the data related to the application, and smooth maintenance for the users.

### Fostering the Business Knowledge
Business executives can use their business knowledge to bring stores to a place, engage them, educate them, and get the most value from the code, hardware, and production ecosystem.

### Users Fostering (Small Businesses/Stores)
These are the people who make actual use of the working product in the most accessible way so that educational fostering is impactful.

---

## Author Note

This project is maintained by **Naim (OG)**. It reflects years of experience and is intended as an educational, reusable template for multi-tenant SaaS stores. The design emphasizes security, tenant isolation, and practical deployment scenarios.

---

## Contact & License

For questions, contact: **naimul.prodhan81@hotmail.com**

License: See the [MIT License](docs/LICENSE.txt) file in the `docs/` directory.

```text
MIT License

Copyright (c) 2026 Naim Ul Islam Prodhan

Permission is hereby granted, free of charge, to any person obtaining a copy
of this software and associated documentation files (the "Software"), to deal
in the Software without restriction, including without limitation the rights
to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
copies of the Software, and to permit persons to whom the Software is
furnished to do so, subject to the following conditions:

The above copyright notice and this permission notice shall be included in all
copies or substantial portions of the Software.

THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
SOFTWARE.
```
