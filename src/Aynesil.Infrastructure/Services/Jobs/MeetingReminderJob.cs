using Aynesil.Application.Common.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Aynesil.Infrastructure.Services.Jobs;

/// <summary>
/// Toplantı hatırlatması (tetikleyici <c>meeting_reminder</c>, V70 <c>ops.due_meeting_reminders</c>):
/// alıcılar düzenleyen kullanıcı, kullanıcı katılımcılar ve hesabı bağlı veli katılımcılar (katılmadı
/// işaretliler hariç). Şablon değişkenleri: <c>{{title}}</c>, <c>{{location}}</c> (yer ya da oda adı),
/// <c>{{startsAt}}</c>. Akış: <see cref="ReminderJobBase"/>.
/// </summary>
public sealed class MeetingReminderJob : ReminderJobBase
{
    public const string JobId = "meeting-reminders";

    public MeetingReminderJob(IServiceScopeFactory scopes, ILogger<MeetingReminderJob> logger)
        : base(scopes, logger) { }

    protected override string TriggerCode => "meeting_reminder";
    protected override string CategoryCode => "meetings";
    protected override string SourceIdKey => "meetingId";

    protected override async Task<List<DueReminder>> LoadDueAsync(IAppDbContext db, DateTimeOffset now, CancellationToken ct)
    {
        var rows = await db.Database
            .SqlQueryRaw<Row>(
                @"SELECT corporation_id    AS ""CorporationId"",
                         meeting_id        AS ""MeetingId"",
                         starts_at         AS ""StartsAt"",
                         recipient_user_id AS ""RecipientUserId"",
                         title             AS ""Title"",
                         location          AS ""Location"",
                         dedupe_key        AS ""DedupeKey""
                  FROM ops.due_meeting_reminders({0}, {1})",
                now, Lookback)
            .ToListAsync(ct);

        return rows.Select(r => new DueReminder(
            r.CorporationId, r.MeetingId, r.StartsAt, r.RecipientUserId, r.DedupeKey,
            new Dictionary<string, string>
            {
                ["title"]    = r.Title,
                ["location"] = r.Location ?? string.Empty,
            })).ToList();
    }

    private sealed record Row(
        Guid CorporationId, Guid MeetingId, DateTimeOffset StartsAt, Guid RecipientUserId,
        string Title, string? Location, string DedupeKey);
}
