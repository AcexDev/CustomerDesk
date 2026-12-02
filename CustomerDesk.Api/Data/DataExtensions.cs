using Microsoft.EntityFrameworkCore;

namespace CustomerDesk.Api.Data;

public static class DataExtensions
{
    public static void AddCustomerDeskDb(this WebApplicationBuilder builder)
    {
        var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException(
                "The PostgreSQL connection string is missing.");

        builder.Services.AddDbContext<AppDbContext>(options =>
            options.UseNpgsql(connectionString));
    }

    public static void MigrateDb(this WebApplication app)
    {
        try
        {
            using var scope = app.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            db.Database.Migrate();
        }
        catch (Exception exception)
        {
            app.Logger.LogCritical(exception, "Database migration failed during startup.");
            throw;
        }
    }
}
