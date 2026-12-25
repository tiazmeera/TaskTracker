# Task Tracker

A small project and task tracker built with .NET 8, EF Core 8, SQL Server and Blazor.

Users log in, open a project, and move its tasks across a To do / In progress / Done board. Admins can also delete tasks.

## Solution layout

| Project | Role | References |
|---|---|---|
| `TaskTracker.Domain` | Entities, enums and the `INotificationPublisher` interface | None |
| `TaskTracker.Infrastructure` | EF Core, migrations, seed data, JWT setup, notification publisher | Domain |
| `TaskTracker.Api` | Controllers, DTOs, Swagger, startup | Domain, Infrastructure |
| `TaskTracker.Web` | Blazor UI | None (calls the API over HTTP) |

Why it is split this way:

- **Domain has no dependencies**, so changing the database or the notification provider does not affect it.
- **Infrastructure holds everything that talks to the outside.** `AddInfrastructure()` registers it all in one place.
- **Web does not reference the other projects**, so the UI cannot reach the database directly. Every request goes through the API, where authentication and validation are enforced.

There is no Application layer. Controllers use `AppDbContext` directly because the logic is mostly CRUD. I would add one when business rules grow or need to be shared.

## How to run

### You need

- .NET 8 SDK
- SQL Server Express, reachable at `localhost\SQLEXPRESS`. For another instance, change `ConnectionStrings:DefaultConnection` in `src/TaskTracker.Api/appsettings.json`.

The solution file is `TaskTracker.slnx`, which older versions of Visual Studio cannot open. The commands below use the project folders, so they work without it.

Run all commands from the repository root, in PowerShell.

### 1. Set the JWT signing key

The key is not stored in the repository. This creates a random one in your local user secrets:

```powershell
$b = New-Object byte[] 48
[Security.Cryptography.RandomNumberGenerator]::Create().GetBytes($b)
dotnet user-secrets set "Jwt:Key" ([Convert]::ToBase64String($b)) --project src/TaskTracker.Api
```

### 2. Create the database

```powershell
dotnet tool install --global dotnet-ef --version 8.*
dotnet ef database update --project src/TaskTracker.Infrastructure --startup-project src/TaskTracker.Api
```

This creates the tables and seeds 2 projects and 4 tasks.

### 3. Start the API and the UI

Trust the local HTTPS certificate once:

```powershell
dotnet dev-certs https --trust
```

Then use two terminals:

```powershell
dotnet run --project src/TaskTracker.Api --launch-profile https
```

```powershell
dotnet run --project src/TaskTracker.Web --launch-profile https
```

- UI: https://localhost:7296
- Swagger: https://localhost:7295/swagger

No emulator is needed.

## Authentication

| Username | Password | Role | Can do |
|---|---|---|---|
| `admin` | `1234` | Admin | Everything, including deleting tasks |
| `user` | `1234` | User | Everything except deleting tasks |

These test users are created at startup in the Development environment only, from `appsettings.Development.json`. Passwords are stored as salted hashes.

How it works:

1. The UI sends the username and password to `POST /api/auth/login`.
2. The API checks the password hash and returns a JWT that is valid for 60 minutes.
3. The UI keeps the JWT inside its encrypted, HttpOnly login cookie, so JavaScript cannot read it.
4. `ApiClient` adds the JWT to every API request. If the API answers 401, the user is sent back to the login page.

To use Swagger, call the login endpoint, copy the `token` value, and paste it into **Authorize**.

## API

Every endpoint except login needs a valid token.

| Method | Route | Notes |
|---|---|---|
| POST | `/api/auth/login` | Returns a JWT |
| GET | `/api/projects` | Includes total and done task counts |
| GET | `/api/projects/{id}` | |
| POST | `/api/projects` | |
| GET | `/api/projects/{projectId}/tasks` | |
| POST | `/api/projects/{projectId}/tasks` | |
| GET | `/api/tasks/{id}` | |
| PUT | `/api/tasks/{id}` | Replaces all editable fields |
| PATCH | `/api/tasks/{id}/status` | Changes the status only |
| DELETE | `/api/tasks/{id}` | Admin only |

**Assumption:** the brief asks for the same minimum CRUD as the mid-level assignment, which I did not have. I covered create and read for projects, and full CRUD for tasks.

## External integration: notifications

When a task is created or its status changes, the API publishes a `TaskNotification` through `INotificationPublisher`.

### What runs locally

`LoggingNotificationPublisher` writes the notification to the API console.

### Error handling

- The notification is sent after the database save succeeds, so a failed save is never announced.
- Publishing has a 5 second timeout. If it fails, the error is logged and the user's request still succeeds, because the task is already saved.
- **Known trade-off:** a failed notification is lost.

### What would change in production

I would add an Azure Service Bus implementation and register it instead of the logging one. The controllers would not change.

```mermaid
flowchart LR
    Web[Blazor UI] -->|JWT| Api[Task Tracker API]
    Api --> Db[(Azure SQL)]
    Api -->|Managed Identity| Bus[Azure Service Bus]
    Bus --> Fn[Azure Function]
    Fn --> Mail[SendGrid email]
```

Registration (design sample, not in the code):

```csharp
services.AddSingleton(new ServiceBusClient(
    configuration["ServiceBus:Namespace"],
    new DefaultAzureCredential()));
services.AddSingleton<INotificationPublisher, ServiceBusNotificationPublisher>();
```

Configuration, with no connection string or key:

```json
{
  "ServiceBus": {
    "Namespace": "<name>.servicebus.windows.net",
    "Queue": "task-notifications"
  }
}
```

Deployment steps:

1. Host the API on Azure App Service with a system-assigned Managed Identity.
2. Give that identity the **Azure Service Bus Data Sender** role on the queue.
3. Give the Azure Function's identity the **Azure Service Bus Data Receiver** role.
4. Keep the JWT signing key in Azure Key Vault.
5. Use an outbox table, so the event is saved in the same transaction as the task and a background worker retries until it is sent.

## Completed and deferred

**Completed**

- All required parts: project structure, API, authentication, Blazor UI, integration design
- Role-based authorization (Admin and User)

**Deferred**

- Health checks for the database and the external dependency
- Unit and integration tests
- Outbox and retry for notifications
- Refresh tokens: users log in again after 60 minutes
- Editing a task's title or description, and creating projects, in the UI. The API supports both.
- Paging for long lists

## Use of AI

I used Claude as a guide while building this, one step at a time. The commit history follows those steps.
