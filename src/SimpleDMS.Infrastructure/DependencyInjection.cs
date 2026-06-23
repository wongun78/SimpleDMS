using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using SimpleDMS.Application.Common.Interfaces;
using SimpleDMS.Infrastructure.Options;
using SimpleDMS.Infrastructure.Persistence;
using SimpleDMS.Infrastructure.Security;
using SimpleDMS.Infrastructure.Storage;

namespace SimpleDMS.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("Connection string 'DefaultConnection' is missing.");

        var uploadPath = configuration.GetValue<string>("FileStorage:BasePath") ?? "uploads";

        services.Configure<JwtOptions>(configuration.GetSection(JwtOptions.SectionName));

        services.AddHttpContextAccessor();
        services.AddScoped<ICurrentUser, CurrentUser>();
        services.AddScoped<IPasswordHasher, PasswordHasher>();
        services.AddScoped<IJwtTokenGenerator, JwtTokenGenerator>();
        services.AddSingleton<IFileStorageService>(provider =>
        {
            var environment = provider.GetRequiredService<IHostEnvironment>();
            var resolvedPath = Path.IsPathRooted(uploadPath)
                ? uploadPath
                : Path.Combine(environment.ContentRootPath, uploadPath);

            return new LocalFileStorageService(resolvedPath);
        });

        services.AddDbContext<AppDbContext>(options =>
            options.UseSqlServer(connectionString));

        services.AddScoped<IApplicationDbContext>(provider => provider.GetRequiredService<AppDbContext>());

        return services;
    }
}
