# CustomerDesk

CustomerDesk is an ASP.NET Core 10 API for managing customer records. It uses minimal APIs, Entity Framework Core, PostgreSQL, and JWT bearer authentication.

## Run the API

Install the .NET 10 SDK and PostgreSQL. From the repository root, configure local secrets once:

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

Keep the signing key, database password, and bootstrap password in User Secrets; don't commit them. The first startup applies database migrations and creates the bootstrap Admin if one doesn't already exist.

Application logs are written to the console and to daily rolling files under `CustomerDesk.Api/logs`. The latest 14 log files are retained; the folder is excluded from Git.

Run the API:

```powershell
dotnet run --project CustomerDesk.Api
```

The API listens at `http://localhost:5176`. In Development, OpenAPI is available at `/openapi/v1.json` and Swagger UI at `/swagger`. Use `CustomerDesk.Api/CustomerDesk.Api.http` to try the login and bearer-token requests.

## Project structure

- `Data` contains the database context and setup.
- `Models` contains database entities.
- `DTOs` contains request and response types.
- `Endpoints` contains minimal API routes.
- `Migrations` contains database schema changes.

## Authentication and roles

`POST /api/auth/login` checks the username and password and returns a JWT that expires after 30 minutes. User passwords are stored as hashes. Send the token on protected requests using `Authorization: Bearer <token>`.

The first Admin is created from `BootstrapAdmin:Username` and `BootstrapAdmin:Password` the first time the app starts with no Admin account. Admins can create either Admin or Agent accounts through `POST /api/users`. Agents can't create accounts.

All customer routes require a valid token. Deleting and restoring customers, and creating user accounts, require the Admin role.

## API endpoints

| Method | Route | Access | Purpose |
| --- | --- | --- | --- |
| `POST` | `/api/auth/login` | Anonymous | Sign in and receive a JWT |
| `POST` | `/api/users` | Admin | Create an Admin or Agent account |
| `GET` | `/api/customers` | Admin or Agent | List customers; optionally filter by `name` or `email` |
| `GET` | `/api/customers/availability` | Admin or Agent | Check whether an email or phone is available |
| `GET` | `/api/customers/{id}` | Admin or Agent | Get an active customer |
| `POST` | `/api/customers` | Admin or Agent | Create a customer |
| `PUT` | `/api/customers/{id}` | Admin or Agent | Replace a customer's details |
| `PATCH` | `/api/customers/{id}` | Admin or Agent | Update supplied customer fields |
| `DELETE` | `/api/customers/{id}` | Admin | Soft-delete a customer |
| `GET` | `/api/customers/deleted` | Admin or Agent | List deleted customers |
| `POST` | `/api/customers/{id}/restore` | Admin | Restore a deleted customer |
