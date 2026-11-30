```markdown
Architecture Notes — XYZ Events Management System

1. Clean Architecture Layers
* XyzEvents.Domain:** Core entities (`ApplicationUser`, `Event`, `Booking`, `WaitlistEntry`, `Notification`), enums, and repository/Unit of Work interfaces. Zero external infrastructure dependencies.
* XyzEvents.Application:** DTOs, service interfaces (`IEventService`, `IBookingService`, `ITokenService`), and business logic (`EventService`, `BookingService`).
* XyzEvents.Infrastructure:** EF Core `AppDbContext`, PostgreSQL migrations, `GenericRepository`, `UnitOfWork`, `DbSeeder`, and `JwtTokenService`.
* XyzEvents.API:** Thin REST controllers, JWT Bearer authentication, RBAC policies, CORS, Swagger, and `/health` endpoint.

2. Authentication & Authorisation
* Uses **ASP.NET Identity** backed by PostgreSQL for user/role persistence and password hashing.
* On login/register, `JwtTokenService` issues a signed HMAC-SHA256 JWT containing `sub`, `email`, `fullName`, and `role` claims.
* Endpoints are protected via `[Authorize]` and `[Authorize(Roles = "...")]`.
* The React SPA stores the token in `localStorage`, attaches it via an Axios request interceptor, and enforces UI access via `ProtectedRoute`.

3. Core Domain Rules
* Duplicate Booking Prevention:** Enforced both in `BookingService` and at the database level via a PostgreSQL filtered unique index on `(EventId, ParticipantId) WHERE "Status" = 0` (`Confirmed`).
* Capacity & Waitlist Auto-Promotion:** When confirmed bookings reach `Event.Capacity`, new requests are queued in `WaitlistEntries`. Cancelling a confirmed booking automatically promotes the earliest unpromoted waitlist entry into a confirmed booking and generates a `WaitlistPromotion` notification.

4. CI/CD & Cloud Strategy
* GitHub Actions:** Triggers on every push and Pull Request to `main` and `develop`, running `dotnet restore`, `dotnet build -c Release`, and `dotnet test`.
* Azure Deployment:** Backend hosted on Azure App Service with PostgreSQL connection string and JWT signing key injected via Azure App Settings (never committed to source control). Frontend hosted on Azure Static Web Apps / App Service.