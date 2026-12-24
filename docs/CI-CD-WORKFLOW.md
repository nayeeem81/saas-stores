# CI/CD Branch Promotion & Multi-Repo GHCR Pipeline (`master` → `test` → `production`)

This document defines the automated GitHub Actions workflows, branch promotion strategy (`master`, `test`, `production`), GitHub Environment secrets, and multi-repository Docker image build/release pipeline across `nayeeem81/saas-stores` and `nayeeem81/certificate-provisioner`.

* **Related Documentation:** [Documentation Home](README.md) • [Deployment & Operations Runbook](DEPLOYMENT.md) • [Middleware Pipeline & Security Architecture](MIDDLEWARE_PIPELINE-v3.md) • [Authentication & Onboarding Runbook](AUTH-TESTING.md)

---

## 1. Branch Strategy & Lifecycle Overview

The platform uses a three-branch promotion model (`master` → `test` → `production`) governed by `.github/workflows/ci-cd.yml` [cite: 10]:

| Branch | Trigger & Update Mechanism | Target GitHub Environment | GHCR Image Tags Published | Git Tag / Release Behavior |
| :--- | :--- | :--- | :--- | :--- |
| **`master`** | Direct commits or merged Pull Requests from developers | `test` | `test-<sha7>` and `test-latest` | Triggers automated fast-forward promotion into `test` upon passing CI & GHCR push |
| **`test`** | **Automated fast-forward only** (`git merge --ff-only origin/master`) by `github-actions[bot]` [cite: 10] | — *(no direct workflow trigger)* | Inherits `test-<sha7>` / `test-latest` built from `master` | Moving tag `test-latest` is force-updated to match the promoted commit [cite: 10] |
| **`production`** | Manual Pull Request / merge from `test` (or `master`) after QA verification | `production` | `prod-YYYY.MM.DD-<run_number>` and `latest` | Creates an immutable release tag `prod-YYYY.MM.DD-<run_number>` [cite: 10] |

```text
Developer Push / PR ──► [ master ]
                           │
                           ├── 1. dotnet restore / build / test (.slnx)
                           ├── 2. Multi-Repo Docker Compose Smoke Test
                           ├── 3. Build & Push 4 Images to GHCR (:test-<sha7>, :test-latest)
                           └── 4. Fast-Forward [ test ] branch + move tag (test-latest)
                                                  │
                                    (QA / Staging Verification)
                                                  │
                                      PR / Merge to [ production ]
                                                  │
                                                  ├── 1. Re-run Build, Tests & Compose Check
                                                  ├── 2. Build & Push 4 Images to GHCR (:prod-YYYY.MM.DD-<run>, :latest)
                                                  └── 3. Stamp Immutable Git Tag (prod-YYYY.MM.DD-<run>)
```

---

## 2. GitHub Actions Workflows Inventory

Three workflow files exist under `.github/workflows/`:

1. **`.github/workflows/ci-cd.yml` (`Multi-Repo CI/CD & GHCR Build`)** [cite: 10]
   * **Triggers:** `push` to `master` or `production` [cite: 10].
   * **Permissions:** `contents: write` (to fast-forward `test` and push Git tags) and `packages: write` (to publish container images to `ghcr.io`) [cite: 10].
   * **Jobs:**
     1. `ci-and-multi-repo-compose` — Restores/builds `MultiTenantStoreSolution.slnx`, executes `SaaSStore.IntegrationTests`, generates CI `.env` files from secrets, boots both `certificate-provisioner` and `saas-stores` via Docker Compose, verifies zero containers exit unexpectedly after 20 seconds, and tears down volumes [cite: 10, 15].
     2. `build-and-push-ghcr` — Builds and pushes all 4 runtime container images to GitHub Container Registry (`ghcr.io/nayeeem81/*`) [cite: 10].
     3. `promote-branches` — Fast-forwards `test` and updates `test-latest` when `github.ref == 'refs/heads/master'`, or creates a dated release tag when `github.ref == 'refs/heads/production'` [cite: 10].
2. **`.github/workflows/dotnet.yml` (`.NET`)** [cite: 11]
   * **Triggers:** `push` and `pull_request` targeting `master` [cite: 11].
   * **Purpose:** Fast feedback check running `dotnet restore`, `dotnet build --no-restore`, and `dotnet test --no-build` on Pull Requests before merging into `master` [cite: 11].
3. **`.github/workflows/static.yml` (`Deploy static content to Pages`)** [cite: 12]
   * **Triggers:** `push` to `master` or manual `workflow_dispatch` [cite: 12].
   * **Purpose:** Publishes repository documentation/static assets to GitHub Pages (`nayeeem81.github.io/saas-stores/`) [cite: 12].

---

## 3. GitHub Environment Secrets & `.env` Mapping

Because `.env` files are excluded from Git via `.gitignore` and from Docker image layers via `.dockerignore` [cite: 14], CI/CD dynamically generates both `.env` files at runtime using **GitHub Environment Secrets** scoped to the `test` and `production` environments [cite: 10].

### 3.1 Required Secrets in GitHub (`Settings → Environments → test` & `production`)

| Secret Name | Used In | Purpose |
| :--- | :--- | :--- |
| `SQL_SA_PASSWORD` | `saas-stores/.env` (`SQL_PASSWORD`) | SQL Server 2022 `sa` password injected into `sqlserver`, `db-migrator`, `dotnet-webapp`, `outbox-worker`, and `logging-api` [cite: 10, 15] |
| `INTERNAL_API_KEY` | `saas-stores/.env` & `certificate-provisioner/.env` | Shared secret authenticating `TenantProvisioningService` calls (`Provisioner__ApiKey`) to `python-provisioner` [cite: 10, 13, 15, 16] |
| `SMTP_USERNAME` | `saas-stores/.env` (`SMTP_USERNAME` & `SMTP_SENDER_EMAIL`) | Outbound SMTP account used by `saas-outbox-worker` [cite: 10, 13, 15] |
| `SMTP_PASSWORD` | `saas-stores/.env` (`SMTP_PASSWORD`) | 16-character SMTP App Password for MailKit authentication [cite: 10, 13, 15] |
| `GITHUB_TOKEN` | Built-in automatic token | Authenticates `docker/login-action@v3` against `ghcr.io` and pushes `test` branch / release tags [cite: 10] |

### 3.2 Generated CI `.env` vs. Local Development `.env`

| Variable | Local Development (`saas-stores/.env`) [cite: 13] | CI/CD Pipeline (`ci-cd.yml`) [cite: 10] |
| :--- | :--- | :--- |
| `ASPNETCORE_ENVIRONMENT` | `Development` [cite: 13] | `Production` [cite: 10] |
| `ROOT_DOMAIN` | `tenetors.com` (or `local`) [cite: 13] | `tenetors.com` [cite: 10] |
| `MSSQL_IMAGE` | `mcr.microsoft.com/mssql/server:2022-latest` [cite: 13] | *(See Configuration Note in Section 6)* |
| `MCR_REGISTRY` | `mcr.microsoft.com` [cite: 13] | *(See Configuration Note in Section 6)* |
| `IDENTITY_DB_NAME` | `IdentityDatabase` [cite: 13] | `IdentityDatabase` [cite: 10] |
| `TENANT_DB_NAME` | `CloneTenantDatabase` [cite: 13] | `CloneTenantDatabase` [cite: 10] |
| `LOG_DB_NAME` | `LogDatabase` [cite: 13] | `LogDatabase` [cite: 10] |
| `INTERNAL_API_KEY` | Must match `certificate-provisioner/.env` [cite: 13, 16] | `${{ secrets.INTERNAL_API_KEY }}` in both `.env` files [cite: 10] |

For `certificate-provisioner/.env`, both local development [cite: 16] and CI [cite: 10] configure:
```env
ENVIRONMENT=development
INTERNAL_API_KEY=<shared-secret>
CERTBOT_EMAIL=admin@tenetors.com
DOTNET_UPSTREAM=http://dotnet-webapp:8080
```

---

## 4. Published GHCR Container Images

When `ci-and-multi-repo-compose` succeeds, Job 2 (`build-and-push-ghcr`) builds and pushes four images to `ghcr.io/nayeeem81/` [cite: 10]:

| Image Name | Dockerfile & Build Context | `master` Push Tags | `production` Push Tags |
| :--- | :--- | :--- | :--- |
| `ghcr.io/nayeeem81/saas-dotnet-webapp` | `saas-stores/Dockerfile` (`./saas-stores`) [cite: 10, 15] | `:test-<sha7>`, `:test-latest` [cite: 10] | `:prod-YYYY.MM.DD-<run>`, `:latest` [cite: 10] |
| `ghcr.io/nayeeem81/saas-outbox-worker` | `saas-stores/Dockerfile.worker` (`./saas-stores`) [cite: 10, 15] | `:test-<sha7>`, `:test-latest` [cite: 10] | `:prod-YYYY.MM.DD-<run>`, `:latest` [cite: 10] |
| `ghcr.io/nayeeem81/saas-logging-api` | `saas-stores/Dockerfile.logging` (`./saas-stores`) [cite: 10, 15] | `:test-<sha7>`, `:test-latest` [cite: 10] | `:prod-YYYY.MM.DD-<run>`, `:latest` [cite: 10] |
| `ghcr.io/nayeeem81/python-provisioner` | `certificate-provisioner/Dockerfile` [cite: 10] | `:test-<sha7>`, `:test-latest` [cite: 10] | `:prod-YYYY.MM.DD-<run>`, `:latest` [cite: 10] |

> **Docker Build Context Exclusion (`.dockerignore`):** `.git/`, `.env`, `docs/`, `Research/`, `*.md`, `logs/`, and `Main.WebAppCore/wwwroot/TenantFileSessionRoot/` are excluded from image builds so secrets and documentation never bloat GHCR layers [cite: 14].

---

## 5. Day-to-Day Developer & Release Workflow

### 5.1 Standard Feature / Fix (`feature/*` → `master` → `test`)
1. Create a feature branch off `master` and commit your changes.
2. Open a Pull Request into `master` (triggers `.NET` build & unit/integration test check via `dotnet.yml` [cite: 11]).
3. Merge the PR into `master`.
4. GitHub Actions automatically runs `ci-cd.yml` [cite: 10]:
   * Validates `.NET 8` build & tests + full multi-repo Docker Compose startup [cite: 10].
   * Pushes `:test-<sha7>` and `:test-latest` images to GHCR [cite: 10].
   * Fast-forwards the `test` branch to match `master` and moves the `test-latest` Git tag [cite: 10].

### 5.2 Promoting a Verified Release (`test` → `production`)
1. Verify the `:test-latest` images in your staging/QA environment.
2. Open a Pull Request on GitHub from **`test` → `production`** and merge it.
3. GitHub Actions automatically runs `ci-cd.yml` against the `production` GitHub Environment [cite: 10]:
   * Pulls `production` environment secrets (`SQL_SA_PASSWORD`, `INTERNAL_API_KEY`, `SMTP_USERNAME`, `SMTP_PASSWORD`) [cite: 10].
   * Builds and pushes `:prod-YYYY.MM.DD-<run_number>` and `:latest` images to GHCR [cite: 10].
   * Stamps an immutable release tag `prod-YYYY.MM.DD-<run_number>` in Git [cite: 10].

---

## 6. Important Workflow Audit Notes (`ci-cd.yml`)

Review the following items in `.github/workflows/ci-cd.yml` to prevent CI runtime failures:

1. **Docker Registry Values in `Generate CI .env Files`:**
   * In `ci-cd.yml`, `MSSQL_IMAGE` and `MCR_REGISTRY` are currently written as `https://microsoft.com` [cite: 10], which is an invalid Docker image/registry reference for `docker-compose.yml` (`image: ${MSSQL_IMAGE}` and `args: MCR_REGISTRY: "${MCR_REGISTRY}"`) [cite: 15].
   * Update those two lines in `.github/workflows/ci-cd.yml` to match your working `.env` [cite: 13]:
     ```env
     MSSQL_IMAGE=mcr.microsoft.com/mssql/server:2022-latest
     MCR_REGISTRY=mcr.microsoft.com
     ```
2. **One-Shot Container (`saas-db-migrator`) in `Verify All Containers Are Running`:**
   * `saas-db-migrator` is designed to run migrations/seeding and exit cleanly with code `0` (`restart: "no"`) [cite: 15].
   * Currently, `docker ps --filter "status=exited" -q` flags **any** exited container (including `Exited (0)`) as an unexpected exit [cite: 10]. Filter specifically for non-zero exit codes or exclude `saas-db-migrator` after verifying its exit code is `0`:
     ```bash
     MIGRATOR_EXIT=$(docker inspect -f '{{.State.ExitCode}}' saas-db-migrator)
     if [ "$MIGRATOR_EXIT" != "0" ]; then
       echo "saas-db-migrator failed with exit code $MIGRATOR_EXIT"
       docker logs saas-db-migrator
       exit 1
     fi
     ```
3. **Bot Commit Author Email (`promote-branches`):**
   * Replace `github-actions[bot]@https://github.com` [cite: 10] with the standard GitHub Actions noreply address `41898282+github-actions[bot]@users.noreply.github.com`.
