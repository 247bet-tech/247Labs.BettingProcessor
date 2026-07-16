using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Npgsql;

namespace ServiceTemplate.Database;

/// <summary>
/// Used by `dotnet ef migrations add` at design time — the app's normal DI
/// container isn't available when the tool runs, so this builds a minimal context.
/// </summary>
public sealed class AppDbContextFactory : IDesignTimeDbContextFactory<AppDbContext>
{
    public AppDbContext CreateDbContext(string[] args)
    {
        string connectionString = Environment.GetEnvironmentVariable("DefaultConnection")
            ?? "Host=localhost;Database=service_template_dev;Username=postgres;Password=postgres";

        NpgsqlDataSource dataSource = new NpgsqlDataSourceBuilder(connectionString).Build();

        DbContextOptionsBuilder<AppDbContext> optionsBuilder = new();
        optionsBuilder.UseNpgsql(dataSource);

        return new AppDbContext(optionsBuilder.Options);
    }
}
