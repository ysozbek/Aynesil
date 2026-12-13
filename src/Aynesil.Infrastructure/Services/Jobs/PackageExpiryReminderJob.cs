using System.Globalization;
using Aynesil.Application.Common.Interfaces;
using Aynesil.Application.Features.Notifications;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Aynesil.Infrastructure.Services.Jobs;

/// <summary>
/// Paket süresi doluyor hatırlatması (tetikleyici <c>package_expiring</c>, V72 <c>finance.due_package_expiry_reminders</c>):
/// alıcılar öğrencinin portalda finans görme izni olan velileri. Şablon değişkenleri: <c>{{studentName}}</c>,
/// <c>{{packageName}}</c>, <c>{{expiresOn}}</c> (paketin son günü), <c>{{remainingCredits}}</c>.
/// Akış: <see cref="ReminderJobBase"/>.
/// </summary>
public sealed class PackageExpiryReminderJob : ReminderJobBase
{
    public const string JobId = "package-expiry-reminders";
    private static readonly CultureInfo Turkish = CultureInfo.GetCultureInfo("tr-TR");

    public PackageExpiryReminderJob(IServiceScopeFactory scopes, ILogger<PackageExpiryReminderJob> logger)
        : base(scopes, logger) { }

    protected override string TriggerCode => "package_expiring";
    protected override string CategoryCode => "finance";
    protected override string SourceIdKey => "packageId";

    protected override async Task<List<DueReminder>> LoadDueAsync(IAppDbContext db, DateTimeOffset now, CancellationToken ct)
    {
        var rows = await db.Database
            .SqlQueryRaw<Row>(
                @"SELECT corporation_id    AS ""CorporationId"",
                         package_id        AS ""PackageId"",
                         expires_at        AS ""ExpiresAt"",
                         expires_on        AS ""ExpiresOn"",
                         recipient_user_id AS ""RecipientUserId"",
                         student_name      AS ""StudentName"",
                         package_name      AS ""PackageName"",
                         remaining_credits AS ""RemainingCredits"",
                         dedupe_key        AS ""DedupeKey""
                  FROM finance.due_package_expiry_reminders({0}, {1})",
                now, Lookback)
            .ToListAsync(ct);

        return rows.Select(r => new DueReminder(
            r.CorporationId, r.PackageId, r.ExpiresAt, r.RecipientUserId, r.DedupeKey,
            new Dictionary<string, string>
            {
                ["studentName"]      = r.StudentName,
                ["packageName"]      = r.PackageName ?? string.Empty,
                ["expiresOn"]        = TriggeredNotifications.FormatDate(r.ExpiresOn),
                ["remainingCredits"] = r.RemainingCredits.ToString("0.##", Turkish),
            })).ToList();
    }

    private sealed record Row(
        Guid CorporationId, Guid PackageId, DateTimeOffset ExpiresAt, DateOnly ExpiresOn, Guid RecipientUserId,
        string StudentName, string? PackageName, decimal RemainingCredits, string DedupeKey);
}
