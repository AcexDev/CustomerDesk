# CustomerDesk

CustomerDesk is an ASP.NET Core 10 API for managing customer records and user accounts. It uses controller endpoints, application services, Entity Framework Core, PostgreSQL, JWT bearer authentication, and structured logging.

## Requirements

- .NET 10 SDK
- PostgreSQL

## Configure and run

Create the PostgreSQL database once:

```powershell
createdb -U postgres CustomerDesk
```

From the repository root, configure local secrets:

```powershell
$bytes = New-Object byte[] 32
$rng = [System.Security.Cryptography.RandomNumberGenerator]::Create()
$rng.GetBytes($bytes)
$key = [Convert]::ToBase64String($bytes)
$rng.Dispose()

dotnet user-secrets set "Jwt:Key" $key --project .\CustomerDesk.Api
dotnet user-secrets set "BootstrapAdmin:Username" "admin" --project .\CustomerDesk.Api
dotnet user-secrets set "BootstrapAdmin:Password" "replace-with-your-own-password" --project .\CustomerDesk.Api
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=localhost;Port=5432;Database=CustomerDesk;Username=postgres;Password=replace-with-your-own-password" --project .\CustomerDesk.Api
```

Keep the JWT key, database password, and bootstrap password in User Secrets; don't commit them. On startup, the app applies pending EF Core migrations and creates the bootstrap Admin if no Admin account exists.

Run the API from the repository root:

```powershell
dotnet run --project .\CustomerDesk.Api
```

The API listens at `http://localhost:5176`. In Development, OpenAPI is available at `/openapi/v1.json` and Swagger UI at `/swagger`. To apply migrations manually from the repository root, run:

```powershell
dotnet ef database update --project .\CustomerDesk.Api\CustomerDesk.Api.csproj
```

## Project structure

```text
CustomerDesk.Api/
├─ Controllers/       HTTP routes and response status codes
├─ Contracts/         Request and response types grouped by feature
│  ├─ Auth/
│  ├─ Customers/
│  └─ Users/
├─ Data/              EF Core DbContext and database setup
├─ Migrations/        PostgreSQL schema migrations
├─ Models/            Database entities
├─ Responses/         Shared API response envelope
├─ Services/          Business operations and database access
└─ Validation/        Request validators
```

Controllers receive services through dependency injection. Services handle business operations and use `AppDbContext` to query or save data. Dedicated validators check request DTOs; validation rules are not stored as model attributes.

## API responses and errors

API responses use a consistent envelope:

```json
{
  "success": true,
  "message": "Customer retrieved.",
  "data": {},
  "errors": [],
  "meta": null
}
```

For paginated responses, `meta` contains the current page, page size, total item count, total page count, and whether previous or next pages exist. Errors use the same envelope with `success` set to `false`, `data` set to `null`, and details in `errors`.

Unexpected request exceptions are logged by the centralized exception handler and returned as a generic `500` response. Empty `404` and `405` responses are given the shared error envelope by status-code handling.

## Authentication and roles

`POST /api/auth/login` validates credentials and returns a JWT that expires after 30 minutes. Passwords are stored as hashes. Send the token on protected requests using `Authorization: Bearer <token>`.

The bootstrap Admin is created from `BootstrapAdmin:Username` and `BootstrapAdmin:Password` the first time the app starts without an Admin account. Admins can create Admin or Agent accounts and retrieve user details. Agents cannot create or retrieve user accounts.

All customer routes require authentication. Creating, deleting, and restoring customers require the Admin role. Admins and Agents can list, retrieve, create, update, and inspect deleted customers.

## API endpoints

| Method | Route | Access | Purpose |
| --- | --- | --- | --- |
| `POST` | `/api/auth/login` | Anonymous | Sign in and receive a JWT |
| `POST` | `/api/users` | Admin | Create an Admin or Agent account |
| `GET` | `/api/users/{id}` | Admin | Retrieve a user account |
| `GET` | `/api/customers` | Admin or Agent | List customers; filter by `name` or `email`, paginate with `page` and `pageSize` |
| `GET` | `/api/customers/availability?email=...&phone=...` | Admin or Agent | Check whether an email or phone is available |
| `GET` | `/api/customers/{id}` | Admin or Agent | Get an active customer |
| `POST` | `/api/customers` | Admin or Agent | Create a customer |
| `PUT` | `/api/customers/{id}` | Admin or Agent | Replace a customer's details |
| `PATCH` | `/api/customers/{id}` | Admin or Agent | Update supplied customer fields |
| `DELETE` | `/api/customers/{id}` | Admin | Soft-delete a customer |
| `GET` | `/api/customers/deleted` | Admin or Agent | List deleted customers |
| `POST` | `/api/customers/{id}/restore` | Admin | Restore a deleted customer |

Customer listing defaults to page `1` with `20` items per page. `pageSize` must be between `1` and `100`. For example:

```http
GET /api/customers?page=2&pageSize=20&name=Jane
```

## Logging

Serilog writes structured logs to the console and to daily rolling files under `CustomerDesk.Api/logs`. The latest 14 files are retained. The log directory is excluded from Git. Logs include request method, path, status, duration, and trace ID, plus selected account and customer events. Passwords, tokens, emails, phone numbers, and customer details are not logged.
