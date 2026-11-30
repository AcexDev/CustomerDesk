# CustomerDesk

CustomerDesk is an ASP.NET Core 10 Web API for managing customer records. It uses Entity Framework Core with SQLite and protects its API with JWT bearer authentication.

## Requirements

- .NET 10 SDK

## Local setup

From the repository root, configure the JWT signing key and the initial passwords with .NET User Secrets. Keep these values out of committed configuration files. Use a random signing key of at least 32 characters and passwords of your choice:

```powershell
dotnet user-secrets set "Jwt:Key" "replace-with-a-random-secret-at-least-32-characters" --project CustomerDesk.Api
dotnet user-secrets set "Seed:AdminPassword" "choose-an-admin-password" --project CustomerDesk.Api
dotnet user-secrets set "Seed:AgentPassword" "choose-an-agent-password" --project CustomerDesk.Api
```

Run the API with the default `http` launch profile:

```powershell
dotnet run --project CustomerDesk.Api
```

The `http` profile sets the environment to `Development` and listens at `http://localhost:5176`. Swagger UI is available at [http://localhost:5176/swagger](http://localhost:5176/swagger). The `https` profile is also available with `dotnet run --project CustomerDesk.Api --launch-profile https`.

Swagger is enabled only in Development. If you use `--no-launch-profile`, set `ASPNETCORE_ENVIRONMENT=Development` yourself for local Swagger access.

On startup, the API applies pending EF Core migrations and creates `admin` and `agent` users if they do not already exist. Their initial passwords come from `Seed:AdminPassword` and `Seed:AgentPassword`. Seed passwords are only needed when the corresponding user is first created. The default SQLite database is `CustomerDesk.Api/CustomerDesk.db`; the database file is ignored by Git.

## Authentication and roles

`POST /api/auth/login` accepts a username and password and returns a JWT that expires after 30 minutes. Usernames are trimmed and matched case-insensitively. In Swagger, use **Authorize** and enter the token as a bearer token.

The `admin` and `agent` accounts are seeded on the first run. An Admin can create more users through `POST /api/users`. New usernames are stored in lowercase; passwords must be at least 10 characters, and roles must be `Admin` or `Agent`.

All customer endpoints require a valid bearer token. Admin-only operations are marked in the endpoint table. `GET /api/auth/me` returns the current authenticated user's account details.

## API endpoints

| Method | Route | Access | Purpose |
| --- | --- | --- | --- |
| `POST` | `/api/auth/login` | Anonymous | Authenticate and obtain a JWT |
| `GET` | `/api/auth/me` | Authenticated | Get the current user's account details |
| `POST` | `/api/users` | Admin | Create an Admin or Agent account |
| `GET` | `/api/customers` | Authenticated | List active customers; optionally filter by `name` and/or `email` |
| `GET` | `/api/customers/availability` | Authenticated | Check whether an email and/or phone number is available |
| `GET` | `/api/customers/{id}` | Authenticated | Get an active customer by ID |
| `POST` | `/api/customers` | Authenticated | Create a customer |
| `PUT` | `/api/customers/{id}` | Authenticated | Replace a customer's name, email, and phone |
| `PATCH` | `/api/customers/{id}` | Authenticated | Update supplied customer fields |
| `DELETE` | `/api/customers/{id}` | Admin | Soft-delete a customer |
| `GET` | `/api/customers/deleted` | Authenticated | List soft-deleted customers |
| `POST` | `/api/customers/{id}/restore` | Admin | Restore a deleted customer |

Email addresses are trimmed and stored in lowercase. Email and phone numbers must be unique among active customers. Soft-deleted customers are hidden from normal customer queries, and their email and phone can be reused. Restoring a customer returns a conflict if another active customer now uses either value.

Customer responses include `createdAt` and nullable `updatedAt` fields. Currently, `updatedAt` is set by the restore operation; regular `PUT` and `PATCH` updates do not set it yet.

## Configuration

The SQLite connection string is in `CustomerDesk.Api/appsettings.json`. Override it with the `ConnectionStrings__DefaultConnection` environment variable, for example:

```powershell
$env:ConnectionStrings__DefaultConnection = "Data Source=CustomerDesk.db"
dotnet run --project CustomerDesk.Api
```

JWT issuer and audience are configured in `appsettings.json`. The signing key and initial account passwords should be supplied through User Secrets for local development or environment variables in other environments. ASP.NET Core does not load `.env` files by default.
