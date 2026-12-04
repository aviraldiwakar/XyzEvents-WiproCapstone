# Azure Deployment Guide — XYZ Events Management System

This document outlines the cloud architecture, CI/CD pipelines, configuration, and verification steps used to deploy the **XYZ Events** full-stack platform on Microsoft Azure.

## 1. Live URLs

* **Frontend (Azure Static Web Apps):** https://delightful-meadow-06f1db10f.5.azurestaticapps.net
* **Backend API Swagger (Azure App Service):** https://xyzevents-api-aviral-h6gxfaabcxffgmh8.centralindia-01.azurewebsites.net/swagger
* **Health Check Endpoint:** https://xyzevents-api-aviral-h6gxfaabcxffgmh8.centralindia-01.azurewebsites.net/health

## 2. Azure Resources Provisioned

All cloud resources are organised under the **`rg-xyzevents-prod`** resource group:

| Component | Azure Service | Configuration |
| :--- | :--- | :--- |
| **Backend API** | Azure App Service (`xyzevents-api-aviral`) | Linux, Central India, Free F1 plan, self-contained .NET 11 binary |
| **Frontend SPA** | Azure Static Web Apps (`xyzevents-web-aviral`) | Free tier, React 19 + Vite production bundle (`src/frontend/dist`) |
| **Database** | PostgreSQL (`xyzevents_db`) | EF Core (`Npgsql`) with auto-migrations and initial role/admin seeding on startup |

## 3. Configuration & Secret Management

No database credentials, JWT signing keys, or deployment tokens are committed to source control.

### Azure App Service Environment Variables (`Settings → Environment variables`)
* `ConnectionStrings__DefaultConnection` — PostgreSQL connection string (`SSL Mode=Require`)
* `Jwt__Key` — Production HMAC-SHA256 signing key
* `Jwt__Issuer` — `XyzEventsAPI`
* `Jwt__Audience` — `XyzEventsClient`
* `Jwt__ExpiryMinutes` — `120`
* `Cors__AllowedOrigins` — `http://localhost:5173,https://delightful-meadow-06f1db10f.5.azurestaticapps.net`

### GitHub Repository Secrets (`Settings → Secrets and variables → Actions`)
* `AZURE_WEBAPP_PUBLISH_PROFILE` — App Service publish profile XML used by `deploy-azure.yml`
* `AZURE_STATIC_WEB_APPS_API_TOKEN_DELIGHTFUL_MEADOW_06F1DB10F` — Deployment token used by the Static Web Apps workflow

## 4. CI/CD Pipelines (GitHub Actions)

1. **Continuous Integration (`.github/workflows/ci.yml`):**
   * Triggers on every push and Pull Request to `main` and `develop`.
   * Runs `dotnet restore`, `dotnet build --configuration Release`, and `dotnet test` (8 xUnit + Moq unit tests). Fails the workflow if any test fails.
2. **Backend Continuous Deployment (`.github/workflows/deploy-azure.yml`):**
   * Triggers on push to `main` (or manual `workflow_dispatch`).
   * Publishes `XyzEvents.API` as a self-contained `linux-x64` binary and deploys to `xyzevents-api-aviral`.
   * App Service startup command (`Settings → Configuration → Stack settings`):
     ```bash
     chmod +x ./XyzEvents.API && ./XyzEvents.API
     ```
3. **Frontend Continuous Deployment (`.github/workflows/azure-static-web-apps-delightful-meadow-06f1db10f.yml`):**
   * Triggers on push/PR to `main`.
   * Installs dependencies and runs `npm run build` with Node.js 22 while injecting `VITE_API_URL` pointing to the live Azure App Service API.
   * Uploads `src/frontend/dist` with `staticwebapp.config.json` handling SPA client-side routing fallbacks.

## 5. CORS, Migrations & Monitoring

* **CORS:** Configured at both the application layer (`Program.cs` reading `Cors__AllowedOrigins`) and Azure App Service platform level (**API → CORS**) allowing `https://delightful-meadow-06f1db10f.5.azurestaticapps.net` and `http://localhost:5173`.
* **Database Migrations & Seeding:** On application startup, `AppDbContext.Database.MigrateAsync()` applies pending EF Core migrations and `DbSeeder.SeedAsync()` ensures the three roles (`SuperAdmin`, `Organiser`, `Participant`) and default Super Admin account exist.
* **Health & Monitoring:** Verified via `GET /health` (returns `Healthy`) alongside Azure App Service built-in **Metrics** and **Log stream**.