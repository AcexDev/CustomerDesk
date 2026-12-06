using Microsoft.EntityFrameworkCore;
using CustomerDesk.Api.Models;

namespace CustomerDesk.Api.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<User> Users => Set<User>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Customer>().HasQueryFilter(c => !c.IsDeleted);
        modelBuilder.Entity<Customer>().HasIndex(c => c.Email)
            .IsUnique()
            .HasFilter("\"IsDeleted\" = FALSE");
        modelBuilder.Entity<Customer>().HasIndex(c => c.Phone)
            .IsUnique()
            .HasFilter("\"IsDeleted\" = FALSE");
        modelBuilder.Entity<User>()
            .HasIndex(user => user.Username)
            .IsUnique();
    }
}
