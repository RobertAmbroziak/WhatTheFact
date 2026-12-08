using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace WhatTheFact.Data;

public static class DependencyInjection
{
    public static IServiceCollection AddWhatTheFactData(this IServiceCollection services, string? connectionString, string? provider)
    {
        var databaseProvider = DatabaseConfiguration.ParseProvider(provider);
        services.AddDbContext<AppDbContext>(options => options.UseWhatTheFactDatabase(connectionString, databaseProvider));
        return services;
    }

    /// <summary>Applies pending migrations for the configured provider. There is no built-in content: questions are imported.</summary>
    public static async Task MigrateAsync(this IServiceProvider services, CancellationToken ct = default)
    {
        await using var scope = services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await db.Database.MigrateAsync(ct);
    }
}
