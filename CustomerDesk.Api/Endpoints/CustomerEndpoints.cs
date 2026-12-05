using CustomerDesk.Api.Data;
using CustomerDesk.Api.DTOs;
using CustomerDesk.Api.Models;
using CustomerDesk.Api.Responses;
using CustomerDesk.Api.Validation;
using Microsoft.EntityFrameworkCore;

namespace CustomerDesk.Api.Endpoints;

public static class CustomerEndpoints
{
    const string GetCustomerEndpointName = "GetCustomer";

    public static void MapCustomerEndpoints(this WebApplication app)
    {
        var logger = app.Services.GetRequiredService<ILoggerFactory>()
            .CreateLogger(typeof(CustomerEndpoints));

        var group = app.MapGroup("/api/customers")
            .WithTags("Customers")
            .RequireAuthorization();

        group.MapGet("/deleted", async (AppDbContext db) =>
        {
            var customers = await db.Customers.IgnoreQueryFilters()
                .Where(customer => customer.IsDeleted)
                .OrderBy(customer => customer.Id)
                .Select(customer => new CustomerDto(customer.Id, customer.FullName, customer.Email, customer.Phone, customer.CreatedAt, customer.UpdatedAt))
                .ToListAsync();

            return Results.Ok(ApiResponse.Ok(customers, "Deleted customers retrieved."));
        });

        group.MapPost("/{id:int}/restore", async (
            int id,
            AppDbContext db) =>
        {
            var customer = await db.Customers.IgnoreQueryFilters()
                .FirstOrDefaultAsync(customer => customer.Id == id && customer.IsDeleted);
            if (customer is null)
                return Results.NotFound(ApiResponse.Fail("Deleted customer not found."));

            if (await EmailInUse(db, customer.Email) || await PhoneInUse(db, customer.Phone))
                return Results.Conflict(
                    ApiResponse.Fail("Another customer already uses this email or phone number."));

            customer.IsDeleted = false;
            customer.UpdatedAt = DateTime.UtcNow;
            await db.SaveChangesAsync();
            logger.LogInformation("Customer {CustomerId} restored.", customer.Id);
            return Results.Ok(ApiResponse.Ok(ToDto(customer), "Customer restored."));
        }).RequireAuthorization("AdminOnly");
    }

    static Task<bool> EmailInUse(AppDbContext db, string email, int? exceptId = null) =>
        exceptId is null
            ? db.Customers.AnyAsync(customer => customer.Email == email)
            : db.Customers.AnyAsync(customer => customer.Email == email && customer.Id != exceptId);

    static Task<bool> PhoneInUse(AppDbContext db, string phone, int? exceptId = null) =>
        exceptId is null
            ? db.Customers.AnyAsync(customer => customer.Phone == phone)
            : db.Customers.AnyAsync(customer => customer.Phone == phone && customer.Id != exceptId);

    static CustomerDto ToDto(Customer customer) => new(
        customer.Id, customer.FullName, customer.Email, customer.Phone, customer.CreatedAt, customer.UpdatedAt);
}
