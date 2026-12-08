using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.Configuration;

namespace WhatTheFact.Data;

/// <summary>
/// Used by the EF CLI. Reads the API's appsettings, then environment variables and CLI args, e.g.
/// <c>dotnet ef migrations add X -- --Database:Provider=PostgreSql</c>.
/// </summary>
public sealed class AppDbContextFactory : IDesignTimeDbContextFactory<AppDbContext>
{
    public AppDbContext CreateDbContext(string[] args)
    {
        var directory = Directory.GetCurrentDirectory();
        var apiDirectory = new[]
        {
            Path.Combine(directory, "src", "WhatTheFact.Api"),
            Path.Combine(directory, "..", "WhatTheFact.Api"),
            Path.Combine(directory, "backend", "src", "WhatTheFact.Api"),
            directory
        }.FirstOrDefault(path => File.Exists(Path.Combine(path, "appsettings.json"))) ?? directory;
        var environment = Environment.GetEnvironmentVariable("DOTNET_ENVIRONMENT")
            ?? Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT") ?? "Development";
        var configuration = new ConfigurationBuilder()
            .AddJsonFile(Path.Combine(apiDirectory, "appsettings.json"), optional: true)
            .AddJsonFile(Path.Combine(apiDirectory, $"appsettings.{environment}.json"), optional: true)
            .AddEnvironmentVariables()
            .AddCommandLine(args)
            .Build();
        var provider = DatabaseConfiguration.ParseProvider(configuration["Database:Provider"]);
        var connection = provider == DatabaseProvider.PostgreSql
            // Migrations are generated without connecting; a placeholder is enough for the CLI.
            ? configuration.GetConnectionString(DatabaseConfiguration.ConnectionStringName) is { } cs && cs.Contains("Host=", StringComparison.OrdinalIgnoreCase)
                ? cs : "Host=localhost;Database=whatthefact;Username=whatthefact;Password=whatthefact"
            : configuration.GetConnectionString(DatabaseConfiguration.ConnectionStringName)
                ?? @"Server=(localdb)\MSSQLLocalDB;Database=WhatTheFact;Trusted_Connection=True;TrustServerCertificate=True";
        var options = new DbContextOptionsBuilder<AppDbContext>().UseWhatTheFactDatabase(connection, provider);
        return new AppDbContext((DbContextOptions<AppDbContext>)options.Options);
    }
}
