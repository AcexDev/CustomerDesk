using CustomerDesk.Api.Data;
using CustomerDesk.Api.Contracts.Customers;
using CustomerDesk.Api.Models;
using CustomerDesk.Api.Responses;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CustomerDesk.Api.Services;

public sealed class CustomerService(AppDbContext db, ILogger<CustomerService> logger) : ICustomerService
{
    public async Task<PagedResult<CustomerDto>> GetAllAsync(
        string? name,
        string? email,
        int page,
        int pageSize,
        CancellationToken cancellationToken)
    {
        var query = db.Customers
            .AsNoTracking()
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(name))
        {
            var nameFilter = name.Trim();
            query = query.Where(customer => customer.FullName.Contains(nameFilter));
        }

        if (!string.IsNullOrWhiteSpace(email))
        {
            var emailFilter = email.Trim().ToLowerInvariant();
            query = query.Where(customer => customer.Email.Contains(emailFilter));
        }

        var totalItems = await query.CountAsync(cancellationToken);
        var totalPages = totalItems == 0
            ? 0
            : (int)Math.Ceiling(totalItems / (double)pageSize);

        var skip = (int)(((long)page - 1) * pageSize);

        var customers = await query
            .OrderBy(customer => customer.FullName)
            .ThenBy(customer => customer.Id)
            .Skip(skip)
            .Take(pageSize)
            .Select(customer => new CustomerDto(
                customer.Id,
                customer.FullName,
                customer.Email,
                customer.Phone,
                customer.CreatedAt,
                customer.UpdatedAt))
            .ToListAsync(cancellationToken);

        return new PagedResult<CustomerDto>(
            customers,
            page,
            pageSize,
            totalItems,
            totalPages);
    }

    public async Task<CustomerDto?> GetByIdAsync(
        int id,
        CancellationToken cancellationToken)
    {
        return await db.Customers
            .AsNoTracking()
            .Where(customer => customer.Id == id)
            .Select(customer => new CustomerDto(
                customer.Id,
                customer.FullName,
                customer.Email,
                customer.Phone,
                customer.CreatedAt,
                customer.UpdatedAt))
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<AvailabilityDto> CheckAvailabilityAsync(
        string? email,
        string? phone,
        CancellationToken cancellationToken)
    {
        var emailValue = string.IsNullOrWhiteSpace(email)
            ? null
            : email.Trim().ToLowerInvariant();

        var phoneValue = string.IsNullOrWhiteSpace(phone)
            ? null
            : phone.Trim();

        var emailAvailable = emailValue is null ||
            !await db.Customers.AnyAsync(
                customer => customer.Email == emailValue,
                cancellationToken);

        var phoneAvailable = phoneValue is null ||
            !await db.Customers.AnyAsync(
                customer => customer.Phone == phoneValue,
                cancellationToken);

        return new AvailabilityDto(emailAvailable, phoneAvailable);
    }

    public async Task<CustomerDto?> TryCreateAsync(
        CreateCustomerDto request,
        CancellationToken cancellationToken
    )
    {
        var email = request.Email.Trim().ToLowerInvariant();
        var phone = request.Phone.Trim();

        var contactAlreadyUsed = await db.Customers.AnyAsync(
            customer => customer.Email == email || customer.Phone == phone,
            cancellationToken
        );

        if (contactAlreadyUsed) return null;

        var customer = new Customer
        {
            FullName = request.FullName.Trim(),
            Email = email,
            Phone = phone,
            CreatedAt = DateTime.UtcNow
        };

        db.Customers.Add(customer);
        await db.SaveChangesAsync(cancellationToken);
        logger.LogInformation("Customer {CustomerId} created.", customer.Id);

        return new CustomerDto(
            customer.Id,
            customer.FullName,
            customer.Email,
            customer.Phone,
            customer.CreatedAt,
            customer.UpdatedAt);
    }

    public async Task<CustomerUpdateResult> UpdateAsync(
        int id,
        UpdateCustomerDto request,
        CancellationToken cancellationToken)
    {
        var customer = await db.Customers
            .FirstOrDefaultAsync(
                customer => customer.Id == id,
                cancellationToken);

        if (customer is null)
        {
            return new CustomerUpdateResult(
                CustomerUpdateStatus.NotFound,
                null);
        }

        var email = request.Email.Trim().ToLowerInvariant();
        var phone = request.Phone.Trim();

        var contactAlreadyUsed = await db.Customers.AnyAsync(
            other => other.Id != id &&
                (other.Email == email || other.Phone == phone),
            cancellationToken);

        if (contactAlreadyUsed)
        {
            return new CustomerUpdateResult(
                CustomerUpdateStatus.ContactConflict,
                null);
        }

        customer.FullName = request.FullName.Trim();
        customer.Email = email;
        customer.Phone = phone;
        customer.UpdatedAt = DateTime.UtcNow;

        await db.SaveChangesAsync(cancellationToken);
        logger.LogInformation("Customer {CustomerId} updated.", customer.Id);

        var updatedCustomer = new CustomerDto(
            customer.Id,
            customer.FullName,
            customer.Email,
            customer.Phone,
            customer.CreatedAt,
            customer.UpdatedAt);

        return new CustomerUpdateResult(
            CustomerUpdateStatus.Updated,
            updatedCustomer);
    }
    public async Task<CustomerUpdateResult> PatchAsync(
        int id,
        PatchCustomerDto request,
        CancellationToken cancellationToken)
    {
        var customer = await db.Customers
            .FirstOrDefaultAsync(
                customer => customer.Id == id,
                cancellationToken);

        if (customer is null)
        {
            return new CustomerUpdateResult(
                CustomerUpdateStatus.NotFound,
                null);
        }

        var email = request.Email?.Trim().ToLowerInvariant();
        var phone = request.Phone?.Trim();

        var contactAlreadyUsed = await db.Customers.AnyAsync(
            other => other.Id != id &&
                ((email != null && other.Email == email) ||
                (phone != null && other.Phone == phone)),
            cancellationToken);

        if (contactAlreadyUsed)
        {
            return new CustomerUpdateResult(
                CustomerUpdateStatus.ContactConflict,
                null);
        }

        if (request.FullName is not null)
        {
            customer.FullName = request.FullName.Trim();
        }

        if (email is not null)
        {
            customer.Email = email;
        }

        if (phone is not null)
        {
            customer.Phone = phone;
        }

        customer.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        logger.LogInformation("Customer {CustomerId} updated.", customer.Id);

        var updatedCustomer = new CustomerDto(
            customer.Id,
            customer.FullName,
            customer.Email,
            customer.Phone,
            customer.CreatedAt,
            customer.UpdatedAt);

        return new CustomerUpdateResult(
            CustomerUpdateStatus.Updated,
            updatedCustomer);
    }
    public async Task<bool> DeleteAsync(
        int id,
        CancellationToken cancellationToken)
    {
        var customer = await db.Customers
            .FirstOrDefaultAsync(
                customer => customer.Id == id,
                cancellationToken);

        if (customer is null)
        {
            return false;
        }

        customer.IsDeleted = true;
        customer.UpdatedAt = DateTime.UtcNow;

        await db.SaveChangesAsync(cancellationToken);
        logger.LogInformation("Customer {CustomerId} soft-deleted.", id);

        return true;
    }
    public async Task<IReadOnlyList<CustomerDto>> GetDeletedAsync(
        CancellationToken cancellationToken)
    {
        return await db.Customers
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(customer => customer.IsDeleted)
            .OrderBy(customer => customer.Id)
            .Select(customer => new CustomerDto(
                customer.Id,
                customer.FullName,
                customer.Email,
                customer.Phone,
                customer.CreatedAt,
                customer.UpdatedAt))
            .ToListAsync(cancellationToken);
    }

    public async Task<CustomerRestoreResult> RestoreAsync(
        int id,
        CancellationToken cancellationToken)
    {
        var customer = await db.Customers
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(
                customer => customer.Id == id && customer.IsDeleted,
                cancellationToken);

        if (customer is null)
        {
            return new CustomerRestoreResult(
                CustomerRestoreStatus.NotFound,
                null);
        }

        var contactAlreadyUsed = await db.Customers.AnyAsync(
            other => other.Email == customer.Email ||
                other.Phone == customer.Phone,
            cancellationToken);

        if (contactAlreadyUsed)
        {
            return new CustomerRestoreResult(
                CustomerRestoreStatus.ContactConflict,
                null);
        }

        customer.IsDeleted = false;
        customer.UpdatedAt = DateTime.UtcNow;

        await db.SaveChangesAsync(cancellationToken);
        logger.LogInformation("Customer {CustomerId} restored.", id);

        var restoredCustomer = new CustomerDto(
            customer.Id,
            customer.FullName,
            customer.Email,
            customer.Phone,
            customer.CreatedAt,
            customer.UpdatedAt);

        return new CustomerRestoreResult(
            CustomerRestoreStatus.Restored,
            restoredCustomer);
    }
}
