using CustomerDesk.Api.Data;
using CustomerDesk.Api.DTOs;
using CustomerDesk.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace CustomerDesk.Api.Endpoints;

public static class CustomerEndpoints
{
    const string GetCustomerEndpointName = "GetCustomer";

    public static void MapCustomerEndpoints(this WebApplication app)
    {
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

            return await query.OrderBy(customer => customer.FullName)
                .ThenBy(customer => customer.Id)
                .Select(customer => new CustomerDto(customer.Id, customer.FullName, customer.Email, customer.Phone, customer.CreatedAt, customer.UpdatedAt))
                .ToListAsync();
        });

        group.MapGet("/availability", async (string? email, string? phone, AppDbContext db) =>
        {
            if (string.IsNullOrWhiteSpace(email) && string.IsNullOrWhiteSpace(phone))
                return Results.BadRequest("Provide an email, a phone number, or both.");

            var emailValue = string.IsNullOrWhiteSpace(email) ? null : email.Trim().ToLowerInvariant();
            var phoneValue = string.IsNullOrWhiteSpace(phone) ? null : phone.Trim();

            return Results.Ok(new AvailabilityDto(
                emailValue is null || !await db.Customers.AnyAsync(customer => customer.Email == emailValue),
                phoneValue is null || !await db.Customers.AnyAsync(customer => customer.Phone == phoneValue)));
        });

        group.MapGet("/{id:int}", async (int id, AppDbContext db) =>
        {
            var customer = await db.Customers.FirstOrDefaultAsync(customer => customer.Id == id);
            return customer is null ? Results.NotFound() : Results.Ok(ToDto(customer));
        }).WithName(GetCustomerEndpointName);

        group.MapPost("/", async (CreateCustomerDto newCustomer, AppDbContext db) =>
        {
            var email = newCustomer.Email.Trim().ToLowerInvariant();
            var phone = newCustomer.Phone.Trim();
            if (await EmailInUse(db, email) || await PhoneInUse(db, phone))
                return Results.Conflict("A customer already uses this email or phone number.");

            var customer = new Customer
            {
                FullName = newCustomer.FullName.Trim(),
                Email = email,
                Phone = phone,
                CreatedAt = DateTime.UtcNow
            };

            db.Customers.Add(customer);
            await db.SaveChangesAsync();

            return Results.CreatedAtRoute(GetCustomerEndpointName, new { id = customer.Id }, ToDto(customer));
        });

        group.MapPut("/{id:int}", async (int id, UpdateCustomerDto updatedCustomer, AppDbContext db) =>
        {
            var customer = await db.Customers.FirstOrDefaultAsync(customer => customer.Id == id);
            if (customer is null) return Results.NotFound();

            var email = updatedCustomer.Email.Trim().ToLowerInvariant();
            var phone = updatedCustomer.Phone.Trim();
            if (await EmailInUse(db, email, id) || await PhoneInUse(db, phone, id))
                return Results.Conflict("Another customer already uses this email or phone number.");

            customer.FullName = updatedCustomer.FullName.Trim();
            customer.Email = email;
            customer.Phone = phone;
            await db.SaveChangesAsync();

            return Results.Ok(ToDto(customer));
        });

        group.MapPatch("/{id:int}", async (int id, PatchCustomerDto updatedCustomer, AppDbContext db) =>
        {
            var customer = await db.Customers.FirstOrDefaultAsync(customer => customer.Id == id);
            if (customer is null) return Results.NotFound();

            var email = updatedCustomer.Email?.Trim().ToLowerInvariant();
            var phone = updatedCustomer.Phone?.Trim();
            if ((email is not null && await EmailInUse(db, email, id)) ||
                (phone is not null && await PhoneInUse(db, phone, id)))
                return Results.Conflict("Another customer already uses this email or phone number.");

            if (updatedCustomer.FullName is not null) customer.FullName = updatedCustomer.FullName.Trim();
            if (email is not null) customer.Email = email;
            if (phone is not null) customer.Phone = phone;
            customer.UpdatedAt = DateTime.UtcNow;
            await db.SaveChangesAsync();

            return Results.Ok(ToDto(customer));
        });

        group.MapDelete("/{id:int}", async (int id, AppDbContext db) =>
        {
            var customer = await db.Customers.FirstOrDefaultAsync(customer => customer.Id == id);
            if (customer is null) return Results.NotFound();

            customer.IsDeleted = true;
            await db.SaveChangesAsync();
            return Results.NoContent();
        }).RequireAuthorization("AdminOnly");

        group.MapGet("/deleted", async (AppDbContext db) =>
            await db.Customers.IgnoreQueryFilters()
                .Where(customer => customer.IsDeleted)
                .OrderBy(customer => customer.Id)
                .Select(customer => new CustomerDto(customer.Id, customer.FullName, customer.Email, customer.Phone, customer.CreatedAt, customer.UpdatedAt))
                .ToListAsync());

        group.MapPost("/{id:int}/restore", async (int id, AppDbContext db) =>
        {
            var customer = await db.Customers.IgnoreQueryFilters()
                .FirstOrDefaultAsync(customer => customer.Id == id && customer.IsDeleted);
            if (customer is null) return Results.NotFound();

            if (await EmailInUse(db, customer.Email) || await PhoneInUse(db, customer.Phone))
                return Results.Conflict("Another customer already uses this email or phone number.");

            customer.IsDeleted = false;
            customer.UpdatedAt = DateTime.UtcNow;
            await db.SaveChangesAsync();
            return Results.Ok(ToDto(customer));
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
