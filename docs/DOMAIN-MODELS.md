# Domain Models & Database Architecture (`Main.Model`)

This document defines the domain entities, entity relationships, multi-tenant isolation mechanisms, and audit lifecycle across the three SQL Server databases (`IdentityDatabase`, `CloneTenantDatabase`, and `LogDatabase`).

* **Related Documentation:** [Documentation Home](README.md) • [Deployment & Operations Runbook](DEPLOYMENT.md) • [Middleware Pipeline & Security Architecture](MIDDLEWARE_PIPELINE-v3.md) • [Authentication & Onboarding Runbook](AUTH-TESTING.md)

---

## 1. Database Topology & Entity Mapping

The platform partitions domain entities across three bounded EF Core `DbContext` instances on SQL Server 2022:

| Bounded Context | SQL Server Database | Primary Domain Responsibility |
| :--- | :--- | :--- |
| **`IdentityAppDbContext`** | `IdentityDatabase` | Global users, Identity roles, tenant registry (`RootTenantId` + subdomain/custom-domain stores), user-to-tenant role memberships, refresh tokens, invitations, themes, and custom SMTP configs |
| **`TenantDbContext`** | `CloneTenantDatabase` | Tenant-isolated storefront content (`Page`, `Panel`, `Post`, `Product`, `AdminPost`, `AllowedValue`, and media/comment entities) enforced via global EF Core query filters |
| **`LogDbContext`** | `LogDatabase` | Asynchronous transactional email outbox (`EmailOutboxMessage`) and centralized exception logs (`ExceptionLogs`) |

---

## 2. Base Audit & Multi-Tenancy Contracts (`Main.Model.Base`)

All domain entities inherit audit tracking and regional metadata via `RootBaseEntity` (implementing `INeedRootBaseEntity`) or `BaseEntity` (which extends `RootBaseEntity` with `IMustHaveTenant`):

* **Audit Metadata:** `CreatedBy`, `CreatedDate`, `ModifiedBy`, `ModifiedDate`, `DeletedBy`, `DeletedDate`, and `IsActive` (soft-delete flag).
* **Regional Defaults:** `TenantCountry` (defaults to `Country.Bangladesh`) and `TenantContinent` (`"Asia"`).
* **Lifecycle Helpers (`INeedRootBaseEntity`):**
  * `CreateParameters(BaseDataModel)`: Initializes `CreatedBy`, `CreatedDate`, and sets `IsActive = true`.
  * `ModifyParameters(BaseDataModel)`: Updates `ModifiedBy` and `ModifiedDate`.
  * `DeleteParameters(BaseDataModel)`: Performs soft deletion (`DeletedBy`, `DeletedDate`, `IsActive = false`).
* **Tenant Isolation (`BaseEntity` / `IMustHaveTenant`):** Exposes `Guid MyTenantId`. In `TenantDbContext`, EF Core automatically applies a global query filter (`e.MyTenantId == CurrentTenantId`) across every entity implementing `IMustHaveTenant`. On `SaveChangesAsync()`, `ApplyBaseDataTenantId()` assigns `ResolvedTenantId` only when `MyTenantId == Guid.Empty`, preserving explicit `MyTenantId` values when seeding newly created stores from the Root Portal.

---

## 3. Identity & Multi-Tenancy Entities (`Main.Model.Identity`)

### 3.1 `ApplicationUser` (inherits `IdentityUser`)
Represents a global platform user account across the entire SaaS ecosystem.
* **Key:** `Id` (`string`, GUID format)
* **Core Fields:** `UserName`, `NormalizedUserName`, `Email`, `NormalizedEmail`, `EmailConfirmed`, `PasswordHash`, `PhoneNumber`, `LockoutEnd`
* **Navigation Properties:**
  * `TenantUsers` (`ICollection<TenantUserRole>`): All tenant stores the user belongs to and their role in each store.
  * `UserRefreshTokens` (`ICollection<UserRefreshToken>`): Active and historical refresh tokens per tenant.

### 3.2 `Tenant` (inherits `RootBaseEntity`)
Represents either the Root Portal (`tenetors.com`) or an isolated storefront provisioned on the platform.
* **Key:** `TenantId` (`Guid`)
* **Core Fields:**
  * `TenantName` (`string`, required): Display name of the portal or store (e.g., `"Tenetors Portal"`, `"Demo Shop"`).
  * `HostType` (`HostType`, required): Primary host resolution strategy (`Domain`, `Subdomain`, or subdirectory).
  * `Host` (`string`, required): Root domain (`"tenetors.com"`) or unique subdomain slug (`"tenant1"`, `"demoshop"`).
  * `CustomDomain` (`string?`, optional): Store owner's custom `.com` domain (e.g., `"myshop.com"`) attached post-registration.
  * `IsCustomDomainVerified` (`bool`): Indicates DNS ownership verification and SSL/Nginx provisioning completion for `CustomDomain`.
  * `StoreType` (`StoreType`, required): Store vertical/category (`FineCollections`, `FineCrafts`, `FineArts`, `LifeStyles`).
  * `SecretKey` (`string?`): Optional tenant-specific secret/signing key.

### 3.3 `TenantUserRole` (inherits `RootBaseEntity`)
Many-to-many join entity linking `ApplicationUser` to `Tenant` with a store-specific role. A single user can own one store (`"Admin"`) while serving as staff (`"Manager"`) or shopping (`"Member"`) on other stores.
* **Key:** `TenantUserRoleId` (`int`, identity)
* **Foreign Keys:** `UserId` (`string`) -> `ApplicationUser`, `TenantId` (`Guid`) -> `Tenant`
* **Core Fields:**
  * `TenantRole` (`string`): Role within that specific tenant (`"Admin"` = Store Owner, `"Manager"` = Store Staff, `"Member"` = Buyer/Customer).
  * `IsActive` (`bool`): Defaults to `true` for active memberships; required to issue the `{UserId}:{TenantId}:{TenantRole}` claim at login.

### 3.4 `UserRefreshToken` (inherits `RootBaseEntity`)
Stores rotating refresh tokens scoped per user and per tenant domain.
* **Key:** `Id` (`Guid`, `ValueGeneratedNever`)
* **Foreign Keys:** `UserId` (`string`) -> `ApplicationUser`, `TenantId` (`Guid`) -> `Tenant`
* **Core Fields:** `Token` (`string`, max 4000), `ExpiresAt` (`DateTime`), `IsRevoked` (`bool`), `CreatedAt` (`DateTime`), `ReplacedByToken` (`string?`)

### 3.5 `TenantInvitation` (inherits `RootBaseEntity`)
Manages staff/member invitations sent from an existing tenant storefront.
* **Key:** `InviteId` (`Guid`)
* **Foreign Key:** `TenantId` (`Guid`) -> `Tenant`
* **Core Fields:** `Email` (`string`), `InvitedByUserId` (`string?`), `TenantRole` (`string?`), `Token` (`string`), `Status` (`InvitationStatus`, defaults to `Pending`), `CreatedOn` (`DateTime`), `ExpiresOn` (`DateTime`, +7 days), `AcceptedOn` (`DateTime?`)

### 3.6 `TenantTheme` & `TenantSmtpServer` (inherit `RootBaseEntity`)
* **`TenantTheme`:** Key `Id` (`Guid`), FK `TenantId` (`Guid`), stores `HeaderColor`, `BodyBackgroundColor`, `BodyColor`, `LogoColor`, `MenuBackgroundColor`, `MenuItemHoverBGColor`, `MenuItemHoverColor`, `ButtonBGBorderColor`, `FontStack`, and `LogoRelativeFilePath` injected into `_Layout.cshtml`.
* **`TenantSmtpServer`:** Key `SmtpServerId` (`int`), FK `TenantId` (`Guid`), stores optional tenant-specific outbound SMTP credentials (`SmtpHostServer`, `Port`, `Username`, `Password`, `SmtpEmail`).

---

## 4. Storefront Content Entities (`Main.Model.Tenant` / `TenantDbContext`)

All storefront entities inherit from `BaseEntity` (`IMustHaveTenant`) and are indexed on `MyTenantId`.

### 4.1 `Page` (inherits `RootBaseEntity`, implements `IMustHaveTenant`)
Defines configurable storefront pages per tenant (mapped via `EnumPublicPage`: `Home`, `AdsDetail`, `Resources`, `CategoryButtonMarket`, `SubCategoryDropdownMarket`, `SpecialMarketButton`, `AllMarket`, `NoticeAndNews`).
* **Key:** `PageID` (`int`) | **Tenant Scope:** `MyTenantId` (`Guid`)
* **Navigation & Domain Behavior:** `ListPanels` (`ICollection<Panel>`), `CreatePanel(Panel)` assigns the next sequential `PanelPosition` (`max + 1`).

### 4.2 `Panel` & `Post` (inherit `BaseEntity`)
* **`Panel`:** Key `PanelID` (`int`), FK `PageID` (`int`) -> `Page`, `PanelPosition` (`int?`), `PanelTitle` (`string?`), `PanelTemplate` (`EnumPanelTemplate`), `ListPosts` (`ICollection<Post>`), `CreatePost(Post)` assigns sequential `Order`.
* **`Post`:** Key `PostID` (`int`), FK `PanelID` (`int`) -> `Panel`, `Order` (`int?`), `EnumPostType` (`Product` vs. `AdSpace`), `RootID` (`int`), `CategoryID` (`int?`), `SubCategoryID` (`int?`), `Title` (`string?`), `ProductOwner` (`string?`), `Price` (`decimal?`, `decimal(18,2)`), `FileContent` (`byte[]?`), `FilePath` (`string?`), `WebsiteUrl` (`string?`).

### 4.3 `Product`, `ProductImageFile`, & `ProductComment` (inherit `BaseEntity`)
* **`Product`:** Key `ProductID` (`int`), `PostType` (`EnumPostType`), `ProductName` (`string`), `ProductOwner` (`string?`), `Description` (`string?`, max 4000), `CategoryID` (`int?`), `SubCategoryID` (`int?`), `Price` (`decimal(18,2)`), `Discount` (`decimal(18,2)`), `SaleCommission` (`decimal(18,2)`), `NameTag` (`string?`), `ListImageFiles`, `ListComments`.
* **`ProductImageFile`:** Key `ProductImageFileID` (`int`), FK `ProductID` (`int`), `FileContent` (`byte[]?`), `FilePath` (`string?`).
* **`ProductComment`:** Key `ProductCommentID` (`int`), FK `ProductID` (`int`), `Comment` (`string`).

### 4.4 `AdminPost`, `AdminImageFile`, `AdminPostComment`, & `AllowedValue` (inherit `BaseEntity`)
* **`AdminPost`:** Key `AdminPostID` (`int`), `PostType` (`EnumPostType`), `PosterName` (`string`), `Title` (`string`), `PosterContactNumber` (`string?`, max 11), `WebsiteUrl` (`string?`), `ShortNote` (`string?`, max 4000), `SearchTag` (`string?`), `ListAdminImageFiles`, `ListAdminPostComments`.
* **`AdminImageFile`:** Key `AdminImageFileID` (`int`), FK `AdminPostID` (`int`), `ImageFileContent` (`byte[]?`), `FilePath` (`string`).
* **`AdminPostComment`:** Key `AdminPostCommentID` (`int`), FK `AdminPostID` (`int`), `Comment` (`string`).
* **`AllowedValue`:** Key `ValueID` (`long`), `Text` (`string`), `Variable` (`EnumTenantVariable`), `ParentValueId` (`long`).

---

## 5. Outbox & Logging Entities (`Main.Model.Log` / `LogDbContext`)

Both entities inherit from `BaseEntity` (`IMustHaveTenant`).

### 5.1 `EmailOutboxMessage` (inherits `BaseEntity`)
Implements the Transactional Outbox pattern so registration, verification, password reset, and invitation emails are persisted reliably in `LogDatabase` and dispatched asynchronously by `saas-outbox-worker`.
