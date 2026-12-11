using AskAI.Database.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace AskAI.Database;

public static class DependencyInjection
{
    public static IServiceCollection AddDatabase(this IServiceCollection services, string connectionString)
    {
        services.AddDbContext<AppDbContext>(dbContextOptions =>
        {
            dbContextOptions
                .UseNpgsql(connectionString, npgsqlOptions =>
                {
                    // A sleeping Neon database (or a slow first DNS lookup) fails the first connection; retry instead of failing.
                    npgsqlOptions.EnableRetryOnFailure();
                })
                .UseSnakeCaseNamingConvention();
        });

        services.AddScoped<UserSeeder>();

        return services;
    }
}
