using Aynesil.Application.Common.Interfaces;
using Aynesil.Domain.Interfaces.Repositories;
using Aynesil.Infrastructure.Events;
using Aynesil.Infrastructure.Options;
using Aynesil.Infrastructure.Persistence;
using Aynesil.Infrastructure.Persistence.Interceptors;
using Aynesil.Infrastructure.Persistence.Repositories;
using Aynesil.Infrastructure.Services;
using Aynesil.Infrastructure.Services.Auth;
using Aynesil.Infrastructure.Services.Cache;
using Aynesil.Infrastructure.Services.Files;
using Aynesil.Infrastructure.Services.Jobs;
using Aynesil.Infrastructure.Services.Localization;
using Aynesil.Infrastructure.Services.Notifications;
using Aynesil.Infrastructure.Services.Ref;
using Aynesil.Infrastructure.Services.Settings;
using Hangfire;
using Hangfire.PostgreSql;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using StackExchange.Redis;

namespace Aynesil.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services
            .AddDbContext(configuration)
            .AddCaching(configuration)
            .AddPlatformServices()
            .AddHangfireJobs(configuration);

        return services;
    }

    private static IServiceCollection AddDbContext(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");

        // Npgsql 6+: use timestamptz → DateTimeOffset
        AppContext.SetSwitch("Npgsql.EnableLegacyTimestampBehavior", false);

        services.AddScoped<TenantConnectionInterceptor>();
        services.AddScoped<AuditSaveChangesInterceptor>();
        services.AddScoped<DomainEventInterceptor>();

        services.AddDbContext<AynesilDbContext>((sp, options) =>
        {
            options.UseNpgsql(connectionString, npgsql =>
            {
                npgsql.MigrationsHistoryTable("__ef_migrations_history", "core");
                npgsql.EnableRetryOnFailure(maxRetryCount: 5, maxRetryDelay: TimeSpan.FromSeconds(30), errorCodesToAdd: null);
            });

            options.AddInterceptors(
                sp.GetRequiredService<TenantConnectionInterceptor>(),
                sp.GetRequiredService<AuditSaveChangesInterceptor>(),
                sp.GetRequiredService<DomainEventInterceptor>());

#if DEBUG
            options.EnableDetailedErrors().EnableSensitiveDataLogging();
#endif
        });

        // IAppDbContext → AynesilDbContext (aynı scoped instance, iki kez oluşturulmaz)
        services.AddScoped<IAppDbContext>(sp => sp.GetRequiredService<AynesilDbContext>());

        return services;
    }

    private static IServiceCollection AddCaching(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var redisConn = configuration.GetConnectionString("Redis");

        if (!string.IsNullOrEmpty(redisConn))
        {
            services.AddSingleton<IConnectionMultiplexer>(
                ConnectionMultiplexer.Connect(redisConn));

            services.AddStackExchangeRedisCache(opts =>
            {
                opts.Configuration = redisConn;
                // Must stay in sync with RedisCacheService.InstanceName (prefix SCAN deletes).
                opts.InstanceName = RedisCacheService.InstanceName;
            });

            services.AddScoped<ICacheService, RedisCacheService>();
        }
        else
        {
            services.AddDistributedMemoryCache();
            services.AddScoped<ICacheService, RedisCacheService>();
        }

        return services;
    }

    private static IServiceCollection AddPlatformServices(this IServiceCollection services)
    {
        services.AddScoped<IDateTimeService, DateTimeService>();
        services.AddScoped<IPasswordService, PasswordService>();
        PasswordService.EnsureDummyHash();   // sahte BCrypt hash'i açılışta bir kez üretilir
        services.AddScoped<ITokenService, JwtTokenService>();
        services.AddScoped<ISessionRevocation, SessionRevocation>();
        services.AddScoped<ILocalizationService, LocalizationService>();
        services.AddScoped<IRefDataService, RefDataService>();
        services.AddScoped<ISettingsService, SettingsService>();
        services.AddScoped<IStorageProvider, LocalStorageProvider>();
        services.AddScoped<IFileService, FileService>();
        services.AddScoped<IEventBus, InProcessEventBus>();

        // Gerçek e-posta/SMS sağlayıcısı bağlanana kadar bildirimler yalnızca log'a yazılır (bkz. CLAUDE.md).
        services.AddScoped<INotificationService, LoggingNotificationService>();

        // ── Typed repositories ───────────────────────────────────────────────────
        // Repository is used only where a handler needs reusable, complex query logic
        // (menu tree building, session conflict detection). Simple CRUD uses IAppDbContext.
        services.AddScoped<IMenuRepository, MenuRepository>();
        services.AddScoped<ISessionRepository, SessionRepository>();

        return services;
    }

    /// <summary>Zamanlanmış işleri Hangfire'a kaydeder (uygulama açılışında; AddOrUpdate idempotenttir).</summary>
    public static IServiceProvider UseAynesilRecurringJobs(this IServiceProvider services)
    {
        var jobs = services.GetRequiredService<IRecurringJobManager>();
        jobs.AddOrUpdate<SessionReminderJob>(
            SessionReminderJob.JobId, job => job.RunAsync(CancellationToken.None), ReminderJobBase.Cron);
        jobs.AddOrUpdate<MeetingReminderJob>(
            MeetingReminderJob.JobId, job => job.RunAsync(CancellationToken.None), ReminderJobBase.Cron);
        jobs.AddOrUpdate<PackageExpiryReminderJob>(
            PackageExpiryReminderJob.JobId, job => job.RunAsync(CancellationToken.None), ReminderJobBase.Cron);
        jobs.AddOrUpdate<AssessmentReminderJob>(
            AssessmentReminderJob.JobId, job => job.RunAsync(CancellationToken.None), ReminderJobBase.Cron);
        return services;
    }

    private static IServiceCollection AddHangfireJobs(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection")!;

        services.AddHangfire(cfg =>
            cfg.UsePostgreSqlStorage(c =>
                c.UseNpgsqlConnection(connectionString)));

        services.AddHangfireServer(opts =>
        {
            opts.WorkerCount = 5;
            opts.Queues = ["default", "notifications", "reports", "outbox"];
        });

        services.AddScoped<IBackgroundJobService, HangfireJobService>();
        services.AddScoped<ISystemTenantScope, SystemTenantScope>();
        services.AddScoped<SessionReminderJob>();
        services.AddScoped<MeetingReminderJob>();
        services.AddScoped<PackageExpiryReminderJob>();
        services.AddScoped<AssessmentReminderJob>();

        return services;
    }
}
