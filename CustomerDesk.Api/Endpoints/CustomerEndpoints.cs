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

        group.MapGet("/", async (string? name, string? email, AppDbContext db) =>
        {
            var query = db.Customers.AsQueryable();

            if (!string.IsNullOrWhiteSpace(name))
                query = query.Where(customer => customer.FullName.Contains(name.Trim()));

            if (!string.IsNullOrWhiteSpace(email))
            {
                var emailFilter = email.Trim().ToLowerInvariant();
                query = query.Where(customer => customer.Email.Contains(emailFilter));
            }

            var customers = await query.OrderBy(customer => customer.FullName)
                .ThenBy(customer => customer.Id)
                .Select(customer => new CustomerDto(customer.Id, customer.FullName, customer.Email, customer.Phone, customer.CreatedAt, customer.UpdatedAt))
                .ToListAsync();

            return Results.Ok(ApiResponse.Ok(customers, "Customers retrieved."));
        });

        group.MapGet("/availability", async (string? email, string? phone, AppDbContext db) =>
        {
            if (string.IsNullOrWhiteSpace(email) && string.IsNullOrWhiteSpace(phone))
                return Results.BadRequest(
                    ApiResponse.Fail("Provide an email, a phone number, or both."));

            var emailValue = string.IsNullOrWhiteSpace(email) ? null : email.Trim().ToLowerInvariant();
            var phoneValue = string.IsNullOrWhiteSpace(phone) ? null : phone.Trim();

            return Results.Ok(ApiResponse.Ok(new AvailabilityDto(
                emailValue is null || !await db.Customers.AnyAsync(customer => customer.Email == emailValue),
                phoneValue is null || !await db.Customers.AnyAsync(customer => customer.Phone == phoneValue)),
                "Customer contact availability checked."));
        });

        group.MapGet("/{id:int}", async (int id, AppDbContext db) =>
        {
            var customer = await db.Customers.FirstOrDefaultAsync(customer => customer.Id == id);
            return customer is null
                ? Results.NotFound(ApiResponse.Fail("Customer not found."))
                : Results.Ok(ApiResponse.Ok(ToDto(customer), "Customer retrieved."));
        }).WithName(GetCustomerEndpointName);

        group.MapPost("/", async (
            CreateCustomerDto newCustomer,
            AppDbContext db) =>
        {
            var email = newCustomer.Email.Trim().ToLowerInvariant();
            var phone = newCustomer.Phone.Trim();
            if (await EmailInUse(db, email) || await PhoneInUse(db, phone))
            {
                logger.LogWarning("Customer creation rejected due to duplicate contact details.");
                return Results.Conflict(
                    ApiResponse.Fail("A customer already uses this email or phone number."));
            }

            var customer = new Customer
            {
                FullName = newCustomer.FullName.Trim(),
                Email = email,
                Phone = phone,
                CreatedAt = DateTime.UtcNow
            };

            db.Customers.Add(customer);
            await db.SaveChangesAsync();
            logger.LogInformation("Customer {CustomerId} created.", customer.Id);

            return Results.CreatedAtRoute(
                GetCustomerEndpointName,
                new { id = customer.Id },
                ApiResponse.Ok(ToDto(customer), "Customer created."));
        }).AddEndpointFilter<RequestValidationFilter<CreateCustomerDto>>();

        group.MapPut("/{id:int}", async (
            int id,
            UpdateCustomerDto updatedCustomer,
            AppDbContext db) =>
        {
            var customer = await db.Customers.FirstOrDefaultAsync(customer => customer.Id == id);
            if (customer is null)
                return Results.NotFound(ApiResponse.Fail("Customer not found."));

            var email = updatedCustomer.Email.Trim().ToLowerInvariant();
            var phone = updatedCustomer.Phone.Trim();
            if (await EmailInUse(db, email, id) || await PhoneInUse(db, phone, id))
                return Results.Conflict(
                    ApiResponse.Fail("Another customer already uses this email or phone number."));

            customer.FullName = updatedCustomer.FullName.Trim();
            customer.Email = email;
            customer.Phone = phone;
            customer.UpdatedAt = DateTime.UtcNow;
            await db.SaveChangesAsync();
            logger.LogInformation("Customer {CustomerId} updated.", customer.Id);

            return Results.Ok(ApiResponse.Ok(ToDto(customer), "Customer updated."));
        }).AddEndpointFilter<RequestValidationFilter<UpdateCustomerDto>>();

        group.MapPatch("/{id:int}", async (
            int id,
            PatchCustomerDto updatedCustomer,
            AppDbContext db) =>
        {
            var customer = await db.Customers.FirstOrDefaultAsync(customer => customer.Id == id);
            if (customer is null)
                return Results.NotFound(ApiResponse.Fail("Customer not found."));

            var email = updatedCustomer.Email?.Trim().ToLowerInvariant();
            var phone = updatedCustomer.Phone?.Trim();
            if ((email is not null && await EmailInUse(db, email, id)) ||
                (phone is not null && await PhoneInUse(db, phone, id)))
                return Results.Conflict(
                    ApiResponse.Fail("Another customer already uses this email or phone number."));

            if (updatedCustomer.FullName is not null) customer.FullName = updatedCustomer.FullName.Trim();
            if (email is not null) customer.Email = email;
            if (phone is not null) customer.Phone = phone;
            customer.UpdatedAt = DateTime.UtcNow;
            await db.SaveChangesAsync();
            logger.LogInformation("Customer {CustomerId} updated.", customer.Id);

            return Results.Ok(ApiResponse.Ok(ToDto(customer), "Customer updated."));
        }).AddEndpointFilter<RequestValidationFilter<PatchCustomerDto>>();

        group.MapDelete("/{id:int}", async (
            int id,
            AppDbContext db) =>
        {
            var customer = await db.Customers.FirstOrDefaultAsync(customer => customer.Id == id);
            if (customer is null)
                return Results.NotFound(ApiResponse.Fail("Customer not found."));

            customer.IsDeleted = true;
            await db.SaveChangesAsync();
            logger.LogInformation("Customer {CustomerId} soft-deleted.", customer.Id);
            return Results.Ok(ApiResponse.Ok(null, "Customer deleted."));
        }).RequireAuthorization("AdminOnly");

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
