using System.Globalization;
using System.Text.Json;
using Aynesil.Application.Common.Interfaces;
using Aynesil.Application.Features.Notifications.Commands;
using Hangfire;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Npgsql;

namespace Aynesil.Infrastructure.Services.Jobs;

/// <summary>
/// Seans hatırlatması (tetikleyici <c>session_reminder</c>). 15 dakikada bir çalışır:
/// <list type="number">
/// <item>Zamanı gelen hatırlatmaları kurum bağlamı olmadan <c>scheduling.due_session_reminders</c> (V68, SECURITY
/// DEFINER) fonksiyonundan okur: etkin tetikleyicisi ve şablonu olan aktif kurumlar; alıcılar portal erişimli
/// veliler ve seansın eğitmenleri; daha önce yazılmamış olanlar.</item>
/// <item>Her bildirimi kendi DI kapsamında, o kurumun bağlamıyla (<see cref="ISystemTenantScope"/>, RLS)
/// <see cref="SendNotificationCommand"/> ile yazar: şablon, kanallar ve kullanıcı tercihleri orada uygulanır.</item>
/// </list>
/// Aynı hatırlatma iki kez yazılmaz: payload'daki <c>dedupe_key</c> tekil indeksle korunur (V68); yarışı kaybeden
/// yazım sessizce atlanır. Hatırlatma anı <see cref="Lookback"/> kadar geriye dönük telafi edilir (servis kısa süre
/// kapalı kaldıysa), seans başlamışsa gönderilmez.
/// </summary>
public sealed class SessionReminderJob
{
    public const string JobId = "session-reminders";
    public const string Cron = "*/15 * * * *";
    public const string TriggerCode = "session_reminder";
    public static readonly TimeSpan Lookback = TimeSpan.FromHours(6);

    private readonly IServiceScopeFactory _scopes;
    private readonly ILogger<SessionReminderJob> _logger;

    public SessionReminderJob(IServiceScopeFactory scopes, ILogger<SessionReminderJob> logger)
    {
        _scopes = scopes;
        _logger = logger;
    }

    [DisableConcurrentExecution(timeoutInSeconds: 600)]
    [AutomaticRetry(Attempts = 0)]
    public Task RunAsync(CancellationToken ct) => RunAsync(DateTimeOffset.UtcNow, ct);

    /// <summary>Verilen ana göre çalışır; yazılan bildirim sayısını döner.</summary>
    public async Task<int> RunAsync(DateTimeOffset now, CancellationToken ct)
    {
        var due = await LoadDueAsync(now, ct);
        if (due.Count == 0) return 0;

        var sent = 0;
        foreach (var corporation in due.GroupBy(r => r.CorporationId))
        {
            var (timeZone, categoryId) = await LoadCorporationContextAsync(corporation.Key, ct);
            foreach (var row in corporation)
            {
                ct.ThrowIfCancellationRequested();
                if (await SendAsync(row, timeZone, categoryId, ct)) sent++;
            }
        }

        _logger.LogInformation("Seans hatırlatması: {Sent}/{Due} bildirim yazıldı", sent, due.Count);
        return sent;
    }

    private async Task<List<DueReminderRow>> LoadDueAsync(DateTimeOffset now, CancellationToken ct)
    {
        using var scope = _scopes.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<IAppDbContext>();
        return await db.Database
            .SqlQueryRaw<DueReminderRow>(
                @"SELECT corporation_id    AS ""CorporationId"",
                         session_id        AS ""SessionId"",
                         starts_at         AS ""StartsAt"",
                         recipient_user_id AS ""RecipientUserId"",
                         student_names     AS ""StudentNames"",
                         dedupe_key        AS ""DedupeKey""
                  FROM scheduling.due_session_reminders({0}, {1})",
                now, Lookback)
            .ToListAsync(ct);
    }

    /// <summary>Kurumun saat dilimi (mesajdaki saat) ve "Seanslar" bildirim konusu (tercih eşlemesi).</summary>
    private async Task<(TimeZoneInfo TimeZone, Guid? CategoryId)> LoadCorporationContextAsync(Guid corporationId, CancellationToken ct)
    {
        using var scope = _scopes.CreateScope();
        scope.ServiceProvider.GetRequiredService<ISystemTenantScope>().Enter(corporationId);
        var db = scope.ServiceProvider.GetRequiredService<IAppDbContext>();

        var tzId = await db.Corporations.AsNoTracking()
            .Where(c => c.Id == corporationId).Select(c => c.Timezone).FirstOrDefaultAsync(ct);
        var categoryId = await (
            from v in db.RefValues.AsNoTracking()
            join t in db.RefTypes.AsNoTracking() on v.RefTypeId equals t.Id
            where t.Code == "notification_category" && v.Code == "sessions"
               && (v.CorporationId == null || v.CorporationId == corporationId)
            orderby v.CorporationId == null
            select (Guid?)v.Id
        ).FirstOrDefaultAsync(ct);

        return (ResolveTimeZone(tzId), categoryId);
    }

    private async Task<bool> SendAsync(DueReminderRow row, TimeZoneInfo timeZone, Guid? categoryId, CancellationToken ct)
    {
        var localStart = TimeZoneInfo.ConvertTime(row.StartsAt, timeZone);
        var payload = JsonSerializer.Serialize(new Dictionary<string, string>
        {
            ["dedupe_key"]  = row.DedupeKey,
            ["sessionId"]   = row.SessionId.ToString(),
            ["studentName"] = row.StudentNames ?? string.Empty,
            ["startsAt"]    = localStart.ToString("dd.MM.yyyy HH:mm", CultureInfo.InvariantCulture),
        });

        // Bildirim başına ayrı kapsam: tekillik çakışmasında DbContext'te başarısız kayıt kalmaz.
        using var scope = _scopes.CreateScope();
        scope.ServiceProvider.GetRequiredService<ISystemTenantScope>().Enter(row.CorporationId);
        var sender = scope.ServiceProvider.GetRequiredService<ISender>();
        try
        {
            await sender.Send(new SendNotificationCommand(
                row.CorporationId, row.RecipientUserId, TriggerCode, payload, CategoryId: categoryId), ct);
            return true;
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            return false;   // eşzamanlı bir çalışma aynı hatırlatmayı yazdı
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogError(ex, "Seans hatırlatması yazılamadı: seans {SessionId}, alıcı {UserId}", row.SessionId, row.RecipientUserId);
            return false;
        }
    }

    private static TimeZoneInfo ResolveTimeZone(string? id)
    {
        foreach (var candidate in new[] { id, "Europe/Istanbul" })
        {
            if (string.IsNullOrWhiteSpace(candidate)) continue;
            try { return TimeZoneInfo.FindSystemTimeZoneById(candidate); }
            catch (TimeZoneNotFoundException) { }
            catch (InvalidTimeZoneException) { }
        }
        return TimeZoneInfo.Utc;
    }

    private sealed record DueReminderRow(
        Guid CorporationId,
        Guid SessionId,
        DateTimeOffset StartsAt,
        Guid RecipientUserId,
        string? StudentNames,
        string DedupeKey);
}
