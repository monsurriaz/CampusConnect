# CampusConnect

CampusConnect is a student community web application. The current solution includes an ASP.NET Core MVC website, a REST API, SQL Server persistence, JWT-based API authentication, role and permission checks, and student verification request/review pages.

## Solution structure

| Project | Responsibility |
| --- | --- |
| `src/Presentation/CampusConnect.Web.UI` | MVC website and browser-facing pages |
| `src/API/CampusConnect.Web.API` | REST API, JWT authentication, authorization, and startup seeding |
| `src/Business/CampusConnect.Facade` | Application services and business operations |
| `src/Library/CampusConnect.DataAccess` | Entity Framework Core, SQL Server, Identity, and migrations |
| `src/Library/CampusConnect.Entities` | Database entities and enums |
| `src/Library/CampusConnect.Framework` | Shared roles, permissions, and configuration types |

## Requirements

- .NET 10 SDK
- Docker Desktop with the project's SQL Server container running and reachable at `localhost:1433`
- A database named `CampusConnectDb` with the project's Entity Framework migrations applied

The API reads its SQL Server connection string and JWT signing key from .NET User Secrets. Do not commit database passwords or signing keys to this repository. The UI's development configuration points to the API at `http://localhost:5107/`.

If you need to configure the API secrets on a new machine, replace the placeholders with your local SQL Server credentials and a private signing key of at least 32 UTF-8 bytes:

```sh
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=localhost,1433;Database=CampusConnectDb;User Id=sa;Password=<YOUR_SQL_PASSWORD>;TrustServerCertificate=True" --project src/API/CampusConnect.Web.API
dotnet user-secrets set "Jwt:SigningKey" "<YOUR_PRIVATE_SIGNING_KEY_AT_LEAST_32_BYTES>" --project src/API/CampusConnect.Web.API
```

After pulling a change that adds an EF Core migration, apply it once from the repository root before starting the API:

```sh
dotnet ef database update --project src/Library/CampusConnect.DataAccess --startup-project src/API/CampusConnect.Web.API --context ApplicationDbContext
```

## Run locally

Start Docker Desktop and make sure the SQL Server container is running first. Then open two terminal windows at the repository root.

**Terminal 1 — API** (listens on port `5107`):

```sh
dotnet run --project src/API/CampusConnect.Web.API --launch-profile http
```

**Terminal 2 — website UI** (listens on port `5116`):

```sh
dotnet run --project src/Presentation/CampusConnect.Web.UI --launch-profile http
```

Open the website at <http://localhost:5116>. The UI calls the API at <http://localhost:5107>; keep both application terminals and the SQL Server container running while using the site. Press `Ctrl+C` in a terminal to stop that application.

The API applies its initial role and permission seed data at startup. Its database must already have the migrations applied and be reachable. If the API cannot connect, check Docker Desktop and the `ConnectionStrings:DefaultConnection` user secret. If the UI cannot reach the API, check that the API is running on port `5107`.

## Current features

- Separate student and administrator dashboards with current review queues, account activity, and links to existing tools
- Signed-in workspace sidebar with expandable compact mode and persistent light/dark appearance
- Administrator live review-queue charts for student verification and listing approvals
- Registration and sign-in through the API, with a browser session in the UI
- Student verification request submission and personal request history
- Student profiles with editable academic information, biography, profile photo, and signed-in public profile pages
- Peer tutor directory with subject search, tutor availability and rates, requiring both student verification and administrator approval
- Student marketplace listings with search, categories, seller contact, photo uploads, and an administrator approval queue
- Borrowing and rental offers with owner decisions, request history, and payment reference capture
- Administrator pending-request queue with approve/reject decisions
- Permission catalog and role-based permission seeding
- CampusConnect landing page

Student verification currently records the student ID and optional university email for administrator review. Email verification and sending email notifications are not part of this flow yet.

Marketplace and profile photos are stored under the UI project's `wwwroot/uploads` directory for local development. Production deployments should use persistent object storage instead of relying on the application filesystem.
