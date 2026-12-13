using Aynesil.Application.Common.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Aynesil.Infrastructure.Services.Jobs;

/// <summary>
/// Değerlendirme hatırlatması (tetikleyici <c>assessment_reminder</c>, V73 <c>assessment.due_assessment_reminders</c>):
/// alıcılar değerlendirmeyi yapacak eğitmen ve öğrencinin portal erişimli velileri (aday değerlendirmesinde yalnızca
/// eğitmen). Şablon değişkenleri: <c>{{studentName}}</c> (öğrenci; adayda çocuk ya da iletişim adı),
/// <c>{{assessmentName}}</c>, <c>{{startsAt}}</c>. Akış: <see cref="ReminderJobBase"/>.
/// </summary>
public sealed class AssessmentReminderJob : ReminderJobBase
{
    public const string JobId = "assessment-reminders";

    public AssessmentReminderJob(IServiceScopeFactory scopes, ILogger<AssessmentReminderJob> logger)
        : base(scopes, logger) { }

    protected override string TriggerCode => "assessment_reminder";
    protected override string CategoryCode => "assessments";
    protected override string SourceIdKey => "assessmentId";

    protected override async Task<List<DueReminder>> LoadDueAsync(IAppDbContext db, DateTimeOffset now, CancellationToken ct)
    {
        var rows = await db.Database
            .SqlQueryRaw<Row>(
                @"SELECT corporation_id    AS ""CorporationId"",
                         assessment_id     AS ""AssessmentId"",
                         starts_at         AS ""StartsAt"",
                         recipient_user_id AS ""RecipientUserId"",
                         subject_name      AS ""SubjectName"",
                         assessment_name   AS ""AssessmentName"",
                         dedupe_key        AS ""DedupeKey""
                  FROM assessment.due_assessment_reminders({0}, {1})",
                now, Lookback)
            .ToListAsync(ct);

        return rows.Select(r => new DueReminder(
            r.CorporationId, r.AssessmentId, r.StartsAt, r.RecipientUserId, r.DedupeKey,
            new Dictionary<string, string>
            {
                ["studentName"]    = r.SubjectName ?? string.Empty,
                ["assessmentName"] = r.AssessmentName,
            })).ToList();
    }

    private sealed record Row(
        Guid CorporationId, Guid AssessmentId, DateTimeOffset StartsAt, Guid RecipientUserId,
        string? SubjectName, string AssessmentName, string DedupeKey);
}
