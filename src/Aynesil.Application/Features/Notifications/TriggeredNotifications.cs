using System.Globalization;
using System.Text.Json;
using Aynesil.Application.Common.Interfaces;
using Aynesil.Application.Features.Notifications.Commands;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Aynesil.Application.Features.Notifications;

/// <summary>
/// Tetikleyiciye bağlı (sistemin kendiliğinden gönderdiği) bildirimlerin ortak parçaları: zamanlanmış hatırlatma
/// işleri (<c>ReminderJobBase</c>) ve olay dinleyicileri (ör. <c>SessionCancelledNotificationHandler</c>) kullanır.
/// </summary>
public static class TriggeredNotifications
{
    /// <summary>
    /// Kurumda bu tetikleyici gönderim yapar mı: etkin kural (kurumun kendi satırı platform varsayılanından önce
    /// gelir; durdurulmuş kurum satırı varsayılanı da kapatır) aktif ve şablonu tanımlı.
    /// </summary>
    public static async Task<bool> IsEnabledAsync(IAppDbContext db, Guid corporationId, string triggerCode, CancellationToken ct)
    {
        var rule = await db.NotificationTriggerConfigs.AsNoTracking()
            .Where(c => c.TriggerCode == triggerCode && (c.CorporationId == corporationId || c.CorporationId == null))
            .OrderBy(c => c.CorporationId == null)
            .Select(c => new { c.IsActive, c.TemplateId })
            .FirstOrDefaultAsync(ct);
        return rule is { IsActive: true, TemplateId: not null };
    }

    /// <summary>Kurumun saat dilimi (mesajdaki saat) ve bildirim konusu (<c>notification_category</c>; tercih eşlemesi).</summary>
    public static async Task<(TimeZoneInfo TimeZone, Guid? CategoryId)> LoadContextAsync(
        IAppDbContext db, Guid corporationId, string categoryCode, CancellationToken ct)
    {
        var tzId = await db.Corporations.AsNoTracking()
            .Where(c => c.Id == corporationId).Select(c => c.Timezone).FirstOrDefaultAsync(ct);
        var categoryId = await (
            from v in db.RefValues.AsNoTracking()
            join t in db.RefTypes.AsNoTracking() on v.RefTypeId equals t.Id
            where t.Code == "notification_category" && v.Code == categoryCode
               && (v.CorporationId == null || v.CorporationId == corporationId)
            orderby v.CorporationId == null
            select (Guid?)v.Id
        ).FirstOrDefaultAsync(ct);

        return (ResolveTimeZone(tzId), categoryId);
    }

    /// <summary>Şablondaki tarih-saat biçimi (kurumun saat diliminde): <c>dd.MM.yyyy HH:mm</c>.</summary>
    public static string FormatLocal(DateTimeOffset value, TimeZoneInfo timeZone) =>
        TimeZoneInfo.ConvertTime(value, timeZone).ToString("dd.MM.yyyy HH:mm", CultureInfo.InvariantCulture);

    /// <summary>Şablondaki tarih biçimi: <c>dd.MM.yyyy</c>.</summary>
    public static string FormatDate(DateOnly value) =>
        value.ToString("dd.MM.yyyy", CultureInfo.InvariantCulture);

    /// <summary>
    /// Tek alıcıya, kendi DI kapsamında ve kurumun bağlamında <see cref="SendNotificationCommand"/> gönderir.
    /// Payload <c>dedupe_key</c> taşımalıdır (V68 tekil indeksi): aynı bildirim zaten yazıldıysa sessizce atlanır.
    /// Hata çağırana taşınmaz, loglanır; yazıldıysa true döner.
    /// </summary>
    public static async Task<bool> TrySendAsync(
        IServiceScopeFactory scopes, ILogger logger,
        Guid corporationId, Guid recipientUserId, string triggerCode, Guid? categoryId,
        IReadOnlyDictionary<string, string> payload, CancellationToken ct)
    {
        // Ayrı kapsam: bir çakışmada DbContext'te başarısız kayıt kalmaz; istek dışında kurum bağlamını da verir.
        using var scope = scopes.CreateScope();
        scope.ServiceProvider.GetRequiredService<ISystemTenantScope>().Enter(corporationId);
        var sender = scope.ServiceProvider.GetRequiredService<ISender>();
        try
        {
            await sender.Send(new SendNotificationCommand(
                corporationId, recipientUserId, triggerCode, JsonSerializer.Serialize(payload), CategoryId: categoryId), ct);
            return true;
        }
        catch (DbUpdateException ex) when (IsUniqueViolation(ex))
        {
            return false;   // aynı bildirim (dedupe_key) zaten yazılmış
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogError(ex, "Bildirim ({Trigger}) yazılamadı: alıcı {UserId}", triggerCode, recipientUserId);
            return false;
        }
    }

    /// <summary>PostgreSQL unique_violation (23505); Application Npgsql'e bağımlı olmadığından özellik adıyla okunur.</summary>
    private static bool IsUniqueViolation(DbUpdateException ex)
    {
        for (Exception? e = ex; e is not null; e = e.InnerException)
            if (e.GetType().GetProperty("SqlState")?.GetValue(e) as string == "23505") return true;
        return false;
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
