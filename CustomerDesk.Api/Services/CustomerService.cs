using CustomerDesk.Api.Data;
using CustomerDesk.Api.DTOs;
using CustomerDesk.Api.Errors;
using Microsoft.EntityFrameworkCore;

namespace CustomerDesk.Api.Services;

public class CustomerService(AppDbContext db) : ICustomerService
{
    static string NormEmail(string e) => e.Trim().ToLowerInvariant();

    public async Task<List<CustomerDto>> SearchAsync(string? name, string? email)
    {
        var query = db.Customers.AsQueryable();
        if (!string.IsNullOrWhiteSpace(name))
            query = query.Where(c => EF.Functions.Like(c.FullName, $"%{name.Trim()}%"));
        if (!string.IsNullOrWhiteSpace(email))
        {
            var e = NormEmail(email);
            query = query.Where(c => c.Email.Contains(e));
        }
        return await query.OrderBy(c => c.FullName).ThenBy(c => c.Id)
            .Select(c => c.ToDto()).ToListAsync();
    }

    public async Task<CustomerDto> GetAsync(int id) => (await FindAsync(id)).ToDto();

    public async Task<CustomerDto> CreateAsync(CreateCustomerDto dto)
    {
        var email = NormEmail(dto.Email);
        var phone = dto.Phone.Trim();
        await EnsureUniqueAsync(email, phone, null);

        var c = new Customer { FullName = dto.FullName, Email = email, Phone = phone, CreatedAt = DateTime.UtcNow };
        db.Customers.Add(c);
        await SaveAsync();
        return c.ToDto();
    }

    public async Task<CustomerDto> UpdateAsync(int id, UpdateCustomerDto dto)
    {
        var c = await FindAsync(id);
        var email = NormEmail(dto.Email);
        var phone = dto.Phone.Trim();
        await EnsureUniqueAsync(email, phone, id);

        c.FullName = dto.FullName;
        c.Email = email;
        c.Phone = phone;
        await SaveAsync();
        return c.ToDto();
    }

    public async Task<CustomerDto> PatchAsync(int id, PatchCustomerDto dto)
    {
        var c = await FindAsync(id);
        var email = dto.Email is null ? null : NormEmail(dto.Email);
        var phone = dto.Phone?.Trim();
        await EnsureUniqueAsync(email, phone, id);

        c.FullName = dto.FullName ?? c.FullName;
        c.Email = email ?? c.Email;
        c.Phone = phone ?? c.Phone;
        await SaveAsync();
        return c.ToDto();
    }

    public async Task DeleteAsync(int id)
    {
        (await FindAsync(id)).IsDeleted = true;
        await SaveAsync();
    }

    public async Task<AvailabilityDto> CheckAvailabilityAsync(string? email, string? phone)
    {
        var e = string.IsNullOrWhiteSpace(email) ? null : NormEmail(email);
        var p = string.IsNullOrWhiteSpace(phone) ? null : phone.Trim();
        return new AvailabilityDto(
            e is null || !await db.Customers.AnyAsync(c => c.Email == e),
            p is null || !await db.Customers.AnyAsync(c => c.Phone == p));
    }

    async Task<Customer> FindAsync(int id) =>
        await db.Customers.FirstOrDefaultAsync(c => c.Id == id)
        ?? throw new NotFoundException($"No active customer has ID {id}.");

    async Task EnsureUniqueAsync(string? email, string? phone, int? excludeId)
    {
        var verb = excludeId is null ? "A customer with this {0} already exists." : "Another customer already uses this {0}.";

        if (email is not null && await db.Customers.AnyAsync(c => c.Email == email && c.Id != excludeId))
            throw new ConflictException(string.Format(verb, "email"));
        if (phone is not null && await db.Customers.AnyAsync(c => c.Phone == phone && c.Id != excludeId))
            throw new ConflictException(string.Format(verb, "phone number"));
    }

    async Task SaveAsync()
    {
        try { await db.SaveChangesAsync(); }
        catch (DbUpdateException) { throw new ConflictException("Email or phone number is already in use."); }
    }

    public async Task<List<CustomerDto>> ListDeletedAsync() =>
        await db.Customers.IgnoreQueryFilters().Where(c => c.IsDeleted)
            .OrderBy(c => c.Id).Select(c => c.ToDto()).ToListAsync();

    public async Task<CustomerDto> RestoreAsync(int id)
    {
        var c = await db.Customers.IgnoreQueryFilters().FirstOrDefaultAsync(c => c.Id == id && c.IsDeleted)
            ?? throw new NotFoundException($"No deleted customer has ID {id}.");
        await EnsureUniqueAsync(c.Email, c.Phone, id);

        c.IsDeleted = false;
        c.UpdatedAt = DateTime.UtcNow;
        await SaveAsync();
        return c.ToDto();
    }
}