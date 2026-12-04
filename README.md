# XYZ Events Pvt Ltd — Event Management System



Full-stack Event Management Platform built with **ASP.NET Core Web API (.NET 11)**, **React 19 (Vite + Tailwind CSS)**, **EF Core + PostgreSQL**, **JWT + ASP.NET Identity**, and **GitHub Actions CI**.

## Live Deployment (Azure)

* **Frontend (Azure Static Web Apps):** https://delightful-meadow-06f1db10f.5.azurestaticapps.net
* **Backend API Swagger (Azure App Service):** https://xyzevents-api-aviral-h6gxfaabcxffgmh8.centralindia-01.azurewebsites.net/swagger
* **Health Check:** https://xyzevents-api-aviral-h6gxfaabcxffgmh8.centralindia-01.azurewebsites.net/health

## Features by Role

* **Super Admin:** Manage users and roles (`SuperAdmin`, `Organiser`, `Participant`), activate/deactivate accounts, view system-wide dashboard metrics and attendance/occupancy reports.
* **Event Organiser:** Create, update, publish, cancel, and delete events; track live seat capacity; view participant bookings and mark attendance.
* **Participant:** Register/login, browse and filter published events, book seats (with automatic waitlist queuing when full), cancel bookings (triggering automatic waitlist promotion), and view notifications.

## Tech Stack

| Layer | Technology |
| :--- | :--- |
| **Backend** | ASP.NET Core Web API, Clean Architecture, Repository + Unit of Work |
| **Frontend** | React 19, Vite, Tailwind CSS, React Router, Axios |
| **Auth** | ASP.NET Identity + JWT Bearer (RBAC) |
| **Database** | Entity Framework Core + PostgreSQL (`Npgsql`) |
| **Testing** | xUnit + Moq |
| **CI/CD** | GitHub Actions (Release build + automated unit test gate) |

## Repository Structure

```text
xyz-event-management/
├── .github/workflows/ci.yml      # Automated CI pipeline
├── docs/architecture.md          # Layer & auth design notes
├── src/
│   ├── backend/                  # .NET Clean Architecture solution
│   └── frontend/                 # React + Vite SPA
└── tests/XyzEvents.UnitTests/    # xUnit + Moq test suite
```

## Running Locally

### Prerequisites
* .NET 11 SDK
* Node.js (v20+)
* PostgreSQL (running on port `5432`)

### 1. Backend
1. Update the PostgreSQL password in `src/backend/XyzEvents.API/appsettings.Development.json`.
2. Apply EF Core migrations and start the API:
```powershell
cd src/backend
dotnet ef database update --project XyzEvents.Infrastructure --startup-project XyzEvents.API
dotnet run --project XyzEvents.API
```
3. Verify Swagger at `http://localhost:5204/swagger` and Health Check at `http://localhost:5204/health`.

### 2. Frontend
1. Create `src/frontend/.env` with:
```env
VITE_API_URL=http://localhost:5204/api
```
2. Install dependencies and start Vite:
```powershell
cd src/frontend
npm install
npm run dev
```
3. Open `http://localhost:5173` in your browser.