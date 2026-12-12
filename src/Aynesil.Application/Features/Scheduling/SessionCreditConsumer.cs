using Aynesil.Application.Common.Interfaces;
using Aynesil.Domain.Modules.Scheduling.Entities;
using Microsoft.EntityFrameworkCore;

namespace Aynesil.Application.Features.Scheduling;

/// <summary>
/// Consumes package credits per attending participant when a session is completed.
///
/// Rules (V67):
///   - Only sessions with a program_service consume. A session without a service (assessment,
///     meeting) consumes nothing.
///   - Each attending participant consumes session.unit_count credits (the session's stored
///     number of session units, not its length in minutes).
///   - Only participants whose attendance is present / late / left_early consume.
///     Absent, excused or no attendance recorded → nothing is consumed.
///   - Packages: the student's active, unexpired packages of the service's program whose
///     definition is either bound to this service or program-wide (program_service_id null).
///     Service-bound packages are used first, then the one expiring soonest (no expiry = last).
///     If one package does not hold enough credits the rest is taken from the next one; if all of
///     them together hold less, what is there is consumed and the session detail shows the gap.
///   - Idempotent: a student who already has a 'consume' entry for this session is skipped
///     (completed → completed is an allowed transition).
/// Runs inside the caller's SaveChanges, so completion and consumption commit together.
/// </summary>
internal static class SessionCreditConsumer
{
    private static readonly string[] AttendedStatuses = ["present", "late", "left_early"];

    public static async Task ConsumeForCompletedSessionAsync(
        IAppDbContext db, Session session, Guid? userId, CancellationToken ct)
    {
        if (session.ProgramServiceId is not { } serviceId) return;

        var programId = await db.ProgramServices.AsNoTracking()
            .Where(ps => ps.Id == serviceId)
            .Select(ps => (Guid?)ps.ProgramId)
            .FirstOrDefaultAsync(ct);
        if (programId is null) return;

        var participants = await db.SessionParticipants.AsNoTracking()
            .Where(p => p.SessionId == session.Id)
            .Select(p => p.StudentId)
            .ToListAsync(ct);
        if (participants.Count == 0) return;

        var attended = (await db.Attendances.AsNoTracking()
                .Where(a => a.SessionId == session.Id && AttendedStatuses.Contains(a.Status))
                .Select(a => a.StudentId)
                .ToListAsync(ct))
            .ToHashSet();

        var alreadyConsumed = (await (
                from l in db.CreditLedgerEntries.AsNoTracking()
                join p in db.StudentPackages.AsNoTracking() on l.StudentPackageId equals p.Id
                where l.SessionId == session.Id && l.EntryType == "consume"
                select p.StudentId)
                .ToListAsync(ct))
            .ToHashSet();

        var sessionDate = DateOnly.FromDateTime(session.StartsAt.UtcDateTime);
        decimal needed = session.UnitCount;

        foreach (var studentId in participants.Distinct())
        {
            if (!attended.Contains(studentId)) continue;
            if (alreadyConsumed.Contains(studentId)) continue;

            var candidates = await db.StudentPackages
                .Include(p => p.CreditLedgerEntries)
                .Where(p => p.StudentId == studentId
                         && p.Status == "active"
                         && p.PackageDefinition != null
                         && p.PackageDefinition.ProgramId == programId
                         && (p.PackageDefinition.ProgramServiceId == serviceId
                             || p.PackageDefinition.ProgramServiceId == null)
                         && (p.ExpiresOn == null || p.ExpiresOn >= sessionDate))
                .OrderBy(p => p.PackageDefinition!.ProgramServiceId == null)
                .ThenBy(p => p.ExpiresOn == null)
                .ThenBy(p => p.ExpiresOn)
                .ThenBy(p => p.PurchasedOn)
                .ToListAsync(ct);

            var left = needed;
            foreach (var package in candidates)
            {
                if (left <= 0) break;
                var remaining = package.CreditLedgerEntries.Sum(e => e.Delta);
                if (remaining <= 0) continue;

                var take = Math.Min(remaining, left);
                var entry = package.ConsumeCredits(take, session.Id, "Session completed", userId);
                db.CreditLedgerEntries.Add(entry);
                left -= take;

                if (remaining - take <= 0)
                    package.MarkExhausted();
            }
        }
    }

    /// <summary>Net credits consumed per student for a session (consume entries linked to it).</summary>
    public static async Task<Dictionary<Guid, decimal>> LoadConsumedBySessionAsync(
        IAppDbContext db, Guid sessionId, CancellationToken ct)
    {
        var rows = await (
                from l in db.CreditLedgerEntries.AsNoTracking()
                join p in db.StudentPackages.AsNoTracking() on l.StudentPackageId equals p.Id
                where l.SessionId == sessionId && l.EntryType == "consume"
                select new { p.StudentId, l.Delta })
            .ToListAsync(ct);

        return rows
            .GroupBy(r => r.StudentId)
            .ToDictionary(g => g.Key, g => -g.Sum(r => r.Delta));
    }
}
