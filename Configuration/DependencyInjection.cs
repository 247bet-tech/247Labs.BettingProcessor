using ServiceTemplate.Common.Caching;
using ServiceTemplate.Database;
using Labs247.AuditLog.Auditing;
using Labs247.AuditLog.Extensions;
using Labs247.Configuration.Extensions;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using StackExchange.Redis;

namespace ServiceTemplate.Configuration;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration,
        bool isTest = false)
    {
        services.AddAuditLogPublishing(configuration);

        if (!isTest)
        {
            string defaultConnection = configuration.GetConnectionString("DefaultConnection")
                ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");

            NpgsqlDataSource dataSource = new NpgsqlDataSourceBuilder(defaultConnection).Build();
            services.AddDbContext<AppDbContext>((sp, opts) => opts
                .UseNpgsql(dataSource)
                .AddInterceptors(sp.GetRequiredService<AuditLogPublishInterceptor>()));

            string redisConnection = configuration.GetConnectionString("Redis") ?? "localhost:6379";
            services.AddSingleton<IConnectionMultiplexer>(
                _ => ConnectionMultiplexer.Connect(redisConnection));
            services.AddSingleton<ICacheService, RedisCacheService>();

            services.AddLabs247Configuration(configuration.GetSection("ConfigurationClient"));
        }

        // ── Add per-service infrastructure here as the service needs it ──────
        // The reference project (CommunityApi) wires these the same way; copy the
        // relevant block from there when a new service needs the integration:
        //   - Kafka producer/consumer (Confluent.Kafka + Labs247.Messaging.Events)
        //   - Temporal workflows (Temporalio.Extensions.Hosting)
        //   - MongoDB document stores (MongoDB.Driver)
        //   - SignalR + Redis backplane (Microsoft.AspNetCore.SignalR.StackExchangeRedis)
        //   - Labs247.Notifications client
        // Keep each integration behind `if (!isTest)` and gate hosted services the
        // same way, so the Test environment stays fast and dependency-free.

        return services;
    }
}
