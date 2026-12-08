using Microsoft.EntityFrameworkCore;

namespace WhatTheFact.Data;

public enum DatabaseProvider { SqlServer, PostgreSql }

/// <summary>
/// The provider is chosen by configuration (<c>Database:Provider</c>, env var <c>Database__Provider</c>):
/// SQL Server for local development, PostgreSQL in Docker.
/// SQL Server migrations live in this assembly, PostgreSQL migrations in a separate one.
/// </summary>
public static class DatabaseConfiguration
{
    public const string ConnectionStringName = "WhatTheFact";
    public const string PostgreSqlMigrationsAssembly = "WhatTheFact.Data.Migrations.PostgreSql";

    public static DatabaseProvider ParseProvider(string? value)
        => string.IsNullOrWhiteSpace(value) ? DatabaseProvider.SqlServer : value.Trim().ToUpperInvariant() switch
        {
            "SQLSERVER" or "MSSQL" => DatabaseProvider.SqlServer,
            "POSTGRESQL" or "POSTGRES" or "NPGSQL" => DatabaseProvider.PostgreSql,
            _ => throw new InvalidOperationException("Database:Provider must be SqlServer or PostgreSql.")
        };

    public static DbContextOptionsBuilder UseWhatTheFactDatabase(this DbContextOptionsBuilder options,
        string? connectionString, DatabaseProvider provider)
    {
        if (string.IsNullOrWhiteSpace(connectionString))
            throw new InvalidOperationException($"Missing ConnectionStrings:{ConnectionStringName}.");
        return provider switch
        {
            DatabaseProvider.SqlServer => options.UseSqlServer(connectionString, sql => sql.EnableRetryOnFailure()),
            DatabaseProvider.PostgreSql => options.UseNpgsql(connectionString, pg => pg
                .MigrationsAssembly(PostgreSqlMigrationsAssembly)
                .EnableRetryOnFailure()),
            _ => throw new ArgumentOutOfRangeException(nameof(provider))
        };
    }
}
