using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using SimpleDMS.Application.Common.Interfaces;
using SimpleDMS.Domain.Entities;
using SimpleDMS.Domain.Enums;

namespace SimpleDMS.Infrastructure.Persistence;

public static class DatabaseInitializer
{
    public static async Task InitializeAsync(IServiceProvider serviceProvider, IHostEnvironment environment)
    {
        using var scope = serviceProvider.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var logger = scope.ServiceProvider.GetRequiredService<ILogger<AppDbContext>>();
        var passwordHasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher>();

        try
        {
            await dbContext.Database.MigrateAsync();
            logger.LogInformation("Database migration completed.");

            if (!await dbContext.Users.AnyAsync())
            {
                var admin = new User
                {
                    Email = "admin@simpledms.com",
                    PasswordHash = passwordHasher.Hash("Admin@123"),
                    FullName = "System Administrator",
                    Role = UserRole.Admin
                };

                dbContext.Users.Add(admin);
                await dbContext.SaveChangesAsync();
                logger.LogInformation("Default admin user created: admin@simpledms.com");
            }
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "An error occurred during database initialization.");
            throw;
        }
    }
}
