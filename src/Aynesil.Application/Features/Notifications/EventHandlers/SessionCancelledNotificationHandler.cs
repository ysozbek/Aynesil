using Aynesil.Application.Common.Interfaces;
using Aynesil.Domain.Modules.Scheduling.Events;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Aynesil.Application.Features.Notifications.EventHandlers;

/// <summary>
/// Seans iptal bildirimi (tetikleyici <c>session_cancelled</c>). <c>Session.Cancel</c> her iptal yolunda (tekil iptal,
/// takvim kapatma, tekrarlayan program iptali) <see cref="SessionStatusChangedEvent"/> üretir; olay kayıt
/// tamamlandıktan sonra yayınlanır (<c>DomainEventInterceptor</c>).
/// <list type="bullet">
/// <item>Alıcılar V71 <c>scheduling.session_notification_recipients</c>: portal erişimli veliler ve eğitmenler
/// (bakım ekibi kuralı iptali yapanın erişimine takılmaz); iptali yapan kullanıcının kendisine gitmez.</item>
/// <item>Yalnızca henüz başlamamış seanslar için; kurumun tetikleyicisi durdurulmuşsa ya da şablonu yoksa hiçbir şey.</item>
/// <item>Şablon değişkenleri: <c>{{studentName}}</c>, <c>{{startsAt}}</c>, <c>{{reason}}</c>.</item>
/// <item>Bildirim hatası iptali bozmaz (iptal zaten kaydedildi): yakalanır, loglanır.</item>
/// </list>
/// </summary>
public sealed class SessionCancelledNotificationHandler : INotificationHandler<SessionStatusChangedEvent>
{
    public const string TriggerCode = "session_cancelled";

    private readonly IServiceScopeFactory _scopes;
    private readonly ILogger<SessionCancelledNotificationHandler> _logger;

    public SessionCancelledNotificationHandler(IServiceScopeFactory scopes, ILogger<SessionCancelledNotificationHandler> logger)
    {
        _scopes = scopes;
        _logger = logger;
    }

    public async Task Handle(SessionStatusChangedEvent evt, CancellationToken ct)
    {
        if (evt.NewStatus != "cancelled") return;

        try
        {
            List<RecipientRow> recipients;
            TimeZoneInfo timeZone;
            Guid? categoryId;
            using (var scope = _scopes.CreateScope())
            {
                scope.ServiceProvider.GetRequiredService<ISystemTenantScope>().Enter(evt.CorporationId);
                var db = scope.ServiceProvider.GetRequiredService<IAppDbContext>();
                if (!await TriggeredNotifications.IsEnabledAsync(db, evt.CorporationId, TriggerCode, ct)) return;

                recipients = await db.Database
                    .SqlQueryRaw<RecipientRow>(
                        @"SELECT recipient_user_id AS ""RecipientUserId"",
                                 student_names     AS ""StudentNames"",
                                 starts_at         AS ""StartsAt"",
                                 cancel_reason     AS ""CancelReason""
                          FROM scheduling.session_notification_recipients({0})",
                        evt.SessionId)
                    .ToListAsync(ct);
                if (recipients.Count == 0 || recipients[0].StartsAt <= DateTimeOffset.UtcNow) return;

                (timeZone, categoryId) = await TriggeredNotifications.LoadContextAsync(db, evt.CorporationId, "sessions", ct);
            }

            foreach (var r in recipients.Where(r => r.RecipientUserId != evt.UpdatedBy))
            {
                await TriggeredNotifications.TrySendAsync(_scopes, _logger, evt.CorporationId, r.RecipientUserId, TriggerCode, categoryId,
                    new Dictionary<string, string>
                    {
                        ["dedupe_key"]  = $"{TriggerCode}:{evt.SessionId}",
                        ["sessionId"]   = evt.SessionId.ToString(),
                        ["studentName"] = r.StudentNames ?? string.Empty,
                        ["startsAt"]    = TriggeredNotifications.FormatLocal(r.StartsAt, timeZone),
                        ["reason"]      = r.CancelReason ?? string.Empty,
                    }, ct);
            }
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogError(ex, "Seans iptal bildirimi gönderilemedi: seans {SessionId}", evt.SessionId);
        }
    }

    private sealed record RecipientRow(Guid RecipientUserId, string? StudentNames, DateTimeOffset StartsAt, string? CancelReason);
}
