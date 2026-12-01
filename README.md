# CustomerDesk

CustomerDesk is a small ASP.NET Core 10 API for managing customer records. It uses minimal APIs, Entity Framework Core, and SQLite.

## Run the API

Install the .NET 10 SDK, then run:

```powershell
dotnet run --project CustomerDesk.Api
```

The API listens at `http://localhost:5176`. In Development, OpenAPI is available at `/openapi/v1.json` and Swagger UI at `/swagger`.

The SQLite database is `CustomerDesk.Api/CustomerDesk.db`. The app applies migrations when it starts.

## Project structure

- `Data` contains the database context.
- `Models` contains the database entities.
- `DTOs` contains request and response types.
- `Endpoints` contains the minimal API routes.
- `Migrations` contains the database schema changes.

## Customer routes

| Method | Route | Purpose |
| --- | --- | --- |
| `GET` | `/api/customers` | List customers; optionally filter by `name` or `email` |
| `GET` | `/api/customers/availability` | Check whether an email or phone is available |
| `GET` | `/api/customers/{id}` | Get an active customer |
| `POST` | `/api/customers` | Create a customer |
| `PUT` | `/api/customers/{id}` | Replace a customer's details |
| `PATCH` | `/api/customers/{id}` | Update supplied customer fields |
| `DELETE` | `/api/customers/{id}` | Soft-delete a customer |
| `GET` | `/api/customers/deleted` | List deleted customers |
| `POST` | `/api/customers/{id}/restore` | Restore a deleted customer |

