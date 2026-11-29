using CustomerDesk.Api.DTOs;
using CustomerDesk.Api.Services;

namespace CustomerDesk.Api.Endpoints;

public static class CustomerEndpoints
{
    public static RouteGroupBuilder MapCustomerEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/customers").WithTags("Customers").RequireAuthorization();

        group.MapPost("/", async (CreateCustomerDto dto, ICustomerService s) =>
        {
            var c = await s.CreateAsync(dto);
            return Results.CreatedAtRoute("GetCustomer", new { id = c.Id }, c);
        });

        group.MapGet("/", (string? name, string? email, ICustomerService s) => s.SearchAsync(name, email));

        group.MapGet("/availability", async (string? email, string? phone, ICustomerService s) =>
            string.IsNullOrWhiteSpace(email) && string.IsNullOrWhiteSpace(phone)
                ? Results.Problem(statusCode: 400, title: "Invalid request", detail: "Provide an email, a phone number, or both.")
                : Results.Ok(await s.CheckAvailabilityAsync(email, phone)));

        group.MapGet("/{id:int}", (int id, ICustomerService s) => s.GetAsync(id)).WithName("GetCustomer");

        group.MapPut("/{id:int}", (int id, UpdateCustomerDto dto, ICustomerService s) => s.UpdateAsync(id, dto));

        group.MapPatch("/{id:int}", (int id, PatchCustomerDto dto, ICustomerService s) => s.PatchAsync(id, dto));

        group.MapDelete("/{id:int}", async (int id, ICustomerService s) =>
        {
            await s.DeleteAsync(id);
            return Results.NoContent();
        }).RequireAuthorization("AdminOnly");

        group.MapGet("/deleted", (ICustomerService s) => s.ListDeletedAsync());

        group.MapPost("/{id:int}/restore", (int id, ICustomerService s) => s.RestoreAsync(id)).RequireAuthorization("AdminOnly");

        return group;
    }
}