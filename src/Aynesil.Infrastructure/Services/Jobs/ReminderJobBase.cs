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

/// <summary>Bir hatırlatma: hangi kurumda, kime, hangi kaynak (seans/toplantı) için, şablon değişkenleriyle.</summary>
public sealed record DueReminder(
    Guid CorporationId,
    Guid SourceId,
    DateTimeOffset StartsAt,
    Guid RecipientUserId,
    string DedupeKey,
    IReadOnlyDictionary<string, string> Variables);

/// <summary>
/// Zamanlanmış hatırlatma işlerinin ortak akışı (seans: <see cref="SessionReminderJob"/>, toplantı:
/// <see cref="MeetingReminderJob"/>). 15 dakikada bir:
/// <list type="number">
/// <item>Zamanı gelen hatırlatmaları kurum bağlamı olmadan dar bir SECURITY DEFINER fonksiyondan okur
/// (etkin tetikleyicisi ve şablonu olan aktif kurumlar; daha önce yazılmamış olanlar).</item>
/// <item>Her bildirimi kendi DI kapsamında, o kurumun bağlamıyla (<see cref="ISystemTenantScope"/>, RLS)
/// <see cref="SendNotificationCommand"/> ile yazar: şablon, kanallar ve kullanıcı tercihleri orada uygulanır.</item>
/// </list>
/// Aynı hatırlatma iki kez yazılmaz: payload'daki <c>dedupe_key</c> tekil indeksle korunur (V68); yarışı kaybeden
/// yazım sessizce atlanır. Hatırlatma anı <see cref="Lookback"/> kadar geriye dönük telafi edilir (servis kısa süre
/// kapalı kaldıysa ya da tetikleyici yeniden başlatıldıysa), olay başlamışsa gönderilmez.
/// Şablon değişkenleri: <c>{{startsAt}}</c> (kurumun saat diliminde) + alt sınıfın değişkenleri.
/// </summary>
public abstract class ReminderJobBase
{
    public const string Cron = "*/15 * * * *";
    public static readonly TimeSpan Lookback = TimeSpan.FromHours(6);

    private readonly IServiceScopeFactory _scopes;
    private readonly ILogger _logger;

    protected ReminderJobBase(IServiceScopeFactory scopes, ILogger logger)
    {
        _scopes = scopes;
        _logger = logger;
    }

    /// <summary>Tetikleyici kodu (<c>core.notification_trigger_config.trigger_code</c>).</summary>
    protected abstract string TriggerCode { get; }

    /// <summary>Bildirim konusu (<c>notification_category</c> kodu); kullanıcı tercihleri bununla eşlenir.</summary>
    protected abstract string CategoryCode { get; }

    /// <summary>Payload'da kaynağın kimliğini taşıyan alan (ör. <c>sessionId</c>).</summary>
    protected abstract string SourceIdKey { get; }

    /// <summary>Zamanı gelen hatırlatmalar; kurum bağlamı olmayan kapsamın DbContext'iyle çağrılır.</summary>
    protected abstract Task<List<DueReminder>> LoadDueAsync(IAppDbContext db, DateTimeOffset now, CancellationToken ct);

    [DisableConcurrentExecution(timeoutInSeconds: 600)]
    [AutomaticRetry(Attempts = 0)]
    public Task RunAsync(CancellationToken ct) => RunAsync(DateTimeOffset.UtcNow, ct);

    /// <summary>Verilen ana göre çalışır; yazılan bildirim sayısını döner.</summary>
    public async Task<int> RunAsync(DateTimeOffset now, CancellationToken ct)
    {
        List<DueReminder> due;
        using (var scope = _scopes.CreateScope())
            due = await LoadDueAsync(scope.ServiceProvider.GetRequiredService<IAppDbContext>(), now, ct);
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

        _logger.LogInformation("Hatırlatma ({Trigger}): {Sent}/{Due} bildirim yazıldı", TriggerCode, sent, due.Count);
        return sent;
    }

    /// <summary>Kurumun saat dilimi (mesajdaki saat) ve bildirim konusu (tercih eşlemesi).</summary>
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
            where t.Code == "notification_category" && v.Code == CategoryCode
               && (v.CorporationId == null || v.CorporationId == corporationId)
            orderby v.CorporationId == null
            select (Guid?)v.Id
        ).FirstOrDefaultAsync(ct);

        return (ResolveTimeZone(tzId), categoryId);
    }

    private async Task<bool> SendAsync(DueReminder row, TimeZoneInfo timeZone, Guid? categoryId, CancellationToken ct)
    {
        var localStart = TimeZoneInfo.ConvertTime(row.StartsAt, timeZone);
        var variables = new Dictionary<string, string>(row.Variables)
        {
            ["dedupe_key"] = row.DedupeKey,
            [SourceIdKey]  = row.SourceId.ToString(),
            ["startsAt"]   = localStart.ToString("dd.MM.yyyy HH:mm", CultureInfo.InvariantCulture),
        };
        var payload = JsonSerializer.Serialize(variables);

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
            _logger.LogError(ex, "Hatırlatma ({Trigger}) yazılamadı: kaynak {SourceId}, alıcı {UserId}",
                TriggerCode, row.SourceId, row.RecipientUserId);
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
}
