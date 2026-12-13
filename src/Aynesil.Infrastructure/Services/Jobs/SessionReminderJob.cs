using Aynesil.Application.Common.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Aynesil.Infrastructure.Services.Jobs;

/// <summary>
/// Seans hatırlatması (tetikleyici <c>session_reminder</c>, V68 <c>scheduling.due_session_reminders</c>):
/// alıcılar seanstaki öğrencilerin portal erişimli velileri ve seansın eğitmenleri. Şablon değişkenleri:
/// <c>{{studentName}}</c>, <c>{{startsAt}}</c>. Akış: <see cref="ReminderJobBase"/>.
/// </summary>
public sealed class SessionReminderJob : ReminderJobBase
{
    public const string JobId = "session-reminders";

    public SessionReminderJob(IServiceScopeFactory scopes, ILogger<SessionReminderJob> logger)
        : base(scopes, logger) { }

    protected override string TriggerCode => "session_reminder";
    protected override string CategoryCode => "sessions";
    protected override string SourceIdKey => "sessionId";

    protected override async Task<List<DueReminder>> LoadDueAsync(IAppDbContext db, DateTimeOffset now, CancellationToken ct)
    {
        var rows = await db.Database
            .SqlQueryRaw<Row>(
                @"SELECT corporation_id    AS ""CorporationId"",
                         session_id        AS ""SessionId"",
                         starts_at         AS ""StartsAt"",
                         recipient_user_id AS ""RecipientUserId"",
                         student_names     AS ""StudentNames"",
                         dedupe_key        AS ""DedupeKey""
                  FROM scheduling.due_session_reminders({0}, {1})",
                now, Lookback)
            .ToListAsync(ct);

        return rows.Select(r => new DueReminder(
            r.CorporationId, r.SessionId, r.StartsAt, r.RecipientUserId, r.DedupeKey,
            new Dictionary<string, string> { ["studentName"] = r.StudentNames ?? string.Empty })).ToList();
    }

    private sealed record Row(
        Guid CorporationId, Guid SessionId, DateTimeOffset StartsAt, Guid RecipientUserId, string? StudentNames, string DedupeKey);
}
