using Aynesil.Application.Common.Exceptions;
using Aynesil.Domain.Common;
using Aynesil.Application.Common.Localization;
using Aynesil.Application.Common.Validation;
using Aynesil.Application.Common.Interfaces;
using Aynesil.Application.Features.Scheduling.Dtos;
using Aynesil.Domain.Interfaces.Repositories;
using Aynesil.Domain.Modules.Scheduling.Entities;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Aynesil.Application.Features.Scheduling.Commands;

// ── CreateRecurringScheduleCommand ────────────────────────────────────────────

/// <summary>
/// Hizmete bağlı planda DurationMinutes yok sayılır: süre = UnitCount × hizmetin standart süresi.
/// Hizmetsiz planda DurationMinutes zorunludur.
/// </summary>
public record CreateRecurringScheduleCommand(
    string Frequency,
    TimeOnly StartTime,
    int? DurationMinutes,
    DateOnly RangeStart,
    Guid? CampusId,
    Guid? StudentProgramId,
    Guid? SessionTypeId,
    Guid? RoomId,
    int IntervalCount,
    int[]? ByWeekday,
    int[]? ByMonthday,
    DateOnly? RangeEnd,
    int? MaxOccurrences,
    Guid? ProgramServiceId = null,
    IReadOnlyList<EducatorAssignment>? Educators = null,
    int UnitCount = 1) : IRequest<RecurringScheduleDto>;

public class CreateRecurringScheduleCommandValidator
    : AbstractValidator<CreateRecurringScheduleCommand>
{
    private static readonly string[] EducatorRoles = ["lead", "assistant", "observer", "supervisor"];

    public CreateRecurringScheduleCommandValidator()
    {
        RuleFor(x => x.Frequency)
            .Must(f => new[] { "weekly", "biweekly", "monthly" }.Contains(f))
            .WithKey(MsgKeys.Validation.MustBeOneOf, Msg.FieldArg("Frequency"), EnumSets.Frequency);
        RuleFor(x => x.UnitCount).GreaterThan(0);
        RuleFor(x => x.DurationMinutes).NotNull()
            .When(x => !x.ProgramServiceId.HasValue)
            .WithKey(MsgKeys.Validation.Required, Msg.FieldArg("Duration"));
        RuleFor(x => x.DurationMinutes).GreaterThan(0).When(x => x.DurationMinutes.HasValue);
        RuleFor(x => x.RangeStart).NotEmpty();
        RuleFor(x => x.RangeEnd).GreaterThan(x => x.RangeStart)
            .When(x => x.RangeEnd.HasValue)
            .WithKey(MsgKeys.Validation.MustBeAfter, Msg.FieldArg("RangeEnd"), Msg.FieldArg("RangeStart"));
        RuleFor(x => x.IntervalCount).GreaterThanOrEqualTo(1);
        RuleFor(x => x.MaxOccurrences).GreaterThan(0).When(x => x.MaxOccurrences.HasValue);

        RuleFor(x => x.Educators)
            .Must(e => e!.Select(a => a.EducatorId).Distinct().Count() == e!.Count)
            .When(x => x.Educators is { Count: > 0 })
            .WithKey(MsgKeys.Validation.SameEducatorTwice);
        RuleForEach(x => x.Educators).ChildRules(a =>
        {
            a.RuleFor(e => e.EducatorId).NotEmpty();
            a.RuleFor(e => e.Role)
                .Must(r => EducatorRoles.Contains(r))
                .WithKey(MsgKeys.Validation.MustBeOneOf, Msg.FieldArg("Role"), EnumSets.EducatorRole);
        });
    }
}

public sealed class CreateRecurringScheduleCommandHandler
    : IRequestHandler<CreateRecurringScheduleCommand, RecurringScheduleDto>
{
    private readonly IAppDbContext _db;
    private readonly ITenantContext _tenant;
    private readonly ICurrentUserService _currentUser;

    public CreateRecurringScheduleCommandHandler(IAppDbContext db, ICurrentUserService currentUser, ITenantContext tenant)
    {
        _tenant = tenant;
        _db = db;
        _currentUser = currentUser;
    }

    public async Task<RecurringScheduleDto> Handle(
        CreateRecurringScheduleCommand req, CancellationToken ct)
    {
        var corporationId = _tenant.RequireCorporationId();

        // Hizmete bağlı plan: süre hizmetin standardından; hizmetsiz plan tek birimdir.
        int durationMinutes;
        int unitCount;
        if (req.ProgramServiceId.HasValue)
        {
            await EnsureServiceMatchesStudentProgramAsync(req.ProgramServiceId.Value, req.StudentProgramId, ct);
            var length = await ServiceSessionLength.LoadAsync(_db, req.ProgramServiceId.Value, ct);
            unitCount = req.UnitCount;
            durationMinutes = length.TotalMinutes(unitCount);
        }
        else
        {
            unitCount = 1;
            durationMinutes = req.DurationMinutes!.Value;
        }

        var educators = req.Educators ?? [];
        if (educators.Count > 0)
        {
            var ids = educators.Select(e => e.EducatorId).ToList();
            var found = await _db.Educators.AsNoTracking()
                .CountAsync(e => ids.Contains(e.Id) && e.IsActive, ct);
            if (found != ids.Count)
                throw new NotFoundException(MsgKeys.Rule.EducatorsNotFoundOrInactive);
        }

        var schedule = RecurringSchedule.Create(
            corporationId, req.Frequency, req.StartTime, durationMinutes,
            req.RangeStart, req.CampusId, req.StudentProgramId, req.SessionTypeId,
            req.RoomId, req.IntervalCount, req.ByWeekday, req.ByMonthday,
            req.RangeEnd, req.MaxOccurrences, _currentUser.UserId,
            programServiceId: req.ProgramServiceId, unitCount: unitCount);

        foreach (var e in educators)
            schedule.AssignEducator(e.EducatorId, e.Role);

        _db.RecurringSchedules.Add(schedule);
        await _db.SaveChangesAsync(ct);

        return ToDto(schedule);
    }

    private async Task EnsureServiceMatchesStudentProgramAsync(
        Guid programServiceId, Guid? studentProgramId, CancellationToken ct)
    {
        var serviceProgramId = await _db.ProgramServices.AsNoTracking()
            .Where(ps => ps.Id == programServiceId)
            .Select(ps => (Guid?)ps.ProgramId)
            .FirstOrDefaultAsync(ct)
            ?? throw new NotFoundException(MsgKeys.Error.NotFound, new EnumValue("Entity", "ProgramService"));

        if (!studentProgramId.HasValue) return;

        var studentProgramProgramId = await _db.StudentPrograms.AsNoTracking()
            .Where(sp => sp.Id == studentProgramId.Value)
            .Select(sp => (Guid?)sp.ProgramId)
            .FirstOrDefaultAsync(ct)
            ?? throw new NotFoundException(MsgKeys.Error.NotFound, new EnumValue("Entity", "StudentProgram"));

        if (studentProgramProgramId != serviceProgramId)
            throw new BusinessRuleViolationException(MsgKeys.Rule.ServiceNotInProgram);
    }

    internal static RecurringScheduleDto ToDto(RecurringSchedule s)
        => new(s.Id, s.CorporationId, s.CampusId, s.StudentProgramId,
               s.SessionTypeId, s.RoomId, s.Frequency, s.IntervalCount,
               s.ByWeekday, s.ByMonthday, s.StartTime, s.DurationMinutes,
               s.RangeStart, s.RangeEnd, s.MaxOccurrences, s.IsActive,
               s.CreatedAt, s.RowVersion, s.ProgramServiceId,
               s.Educators.Select(e => new RecurringScheduleEducatorDto(e.EducatorId, e.Role)).ToList(),
               s.UnitCount);
}

// ── DeactivateRecurringScheduleCommand ───────────────────────────────────────

public record DeactivateRecurringScheduleCommand(Guid Id) : IRequest;

public sealed class DeactivateRecurringScheduleCommandHandler
    : IRequestHandler<DeactivateRecurringScheduleCommand>
{
    private readonly IAppDbContext _db;
    private readonly ICurrentUserService _currentUser;

    public DeactivateRecurringScheduleCommandHandler(IAppDbContext db, ICurrentUserService currentUser)
    {
        _db = db;
        _currentUser = currentUser;
    }

    public async Task Handle(DeactivateRecurringScheduleCommand req, CancellationToken ct)
    {
        var schedule = await _db.RecurringSchedules
            .FirstOrDefaultAsync(s => s.Id == req.Id, ct)
            ?? throw new NotFoundException(MsgKeys.Error.NotFound, new EnumValue("Entity", "RecurringSchedule"));

        schedule.Deactivate(_currentUser.UserId);
        await _db.SaveChangesAsync(ct);
    }
}

// ── AddRecurrenceExceptionCommand ─────────────────────────────────────────────

public record AddRecurrenceExceptionCommand(
    Guid RecurringScheduleId,
    DateOnly ExceptionDate,
    string Action,
    DateTimeOffset? NewStartAt,
    string? Reason) : IRequest<BulkOperationResultDto>;

public class AddRecurrenceExceptionCommandValidator
    : AbstractValidator<AddRecurrenceExceptionCommand>
{
    public AddRecurrenceExceptionCommandValidator()
    {
        RuleFor(x => x.RecurringScheduleId).NotEmpty();
        RuleFor(x => x.Action)
            .Must(a => new[] { "skip", "reschedule", "cancel" }.Contains(a))
            .WithKey(MsgKeys.Validation.MustBeOneOf, Msg.FieldArg("Action"), EnumSets.RecurrenceAction);
        RuleFor(x => x.NewStartAt).NotNull()
            .When(x => x.Action == "reschedule")
            .WithKey(MsgKeys.Validation.RequiredWhenEquals, Msg.FieldArg("NewStartAt"), Msg.FieldArg("Action"), Msg.EnumArg("RecurrenceAction", "reschedule"));
    }
}

/// <summary>
/// Tek tarih istisnası. Gelecekteki seans üretiminde o tarihi atlar / başka saate taşır; ayrıca o tarih için
/// plandan zaten üretilmiş ve henüz yapılmamış bir seans varsa istisnayı ona da uygular
/// (skip/cancel → iptal, reschedule → yeni saate taşıma). Sonuçta etkilenen seans sayısı döner.
/// </summary>
public sealed class AddRecurrenceExceptionCommandHandler
    : IRequestHandler<AddRecurrenceExceptionCommand, BulkOperationResultDto>
{
    private readonly IAppDbContext _db;
    private readonly ISessionRepository _sessions;
    private readonly ICurrentUserService _currentUser;

    public AddRecurrenceExceptionCommandHandler(
        IAppDbContext db, ISessionRepository sessions, ICurrentUserService currentUser)
    {
        _db = db;
        _sessions = sessions;
        _currentUser = currentUser;
    }

    public async Task<BulkOperationResultDto> Handle(AddRecurrenceExceptionCommand req, CancellationToken ct)
    {
        var schedule = await _db.RecurringSchedules
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.Id == req.RecurringScheduleId, ct)
            ?? throw new NotFoundException(MsgKeys.Error.NotFound, new EnumValue("Entity", "RecurringSchedule"));

        var duplicate = await _db.RecurrenceExceptions.AnyAsync(
            e => e.RecurringScheduleId == req.RecurringScheduleId
              && e.ExceptionDate == req.ExceptionDate, ct);
        if (duplicate)
            throw new BusinessRuleViolationException(MsgKeys.Rule.ExceptionExistsForDate, req.ExceptionDate);

        var exception = RecurrenceException.Create(
            schedule.CorporationId, req.RecurringScheduleId,
            req.ExceptionDate, req.Action, req.NewStartAt, req.Reason);

        _db.RecurrenceExceptions.Add(exception);

        // O tarihteki (UTC günü; üretimle aynı kabul) yapılmamış seans.
        var dayStart = new DateTimeOffset(req.ExceptionDate.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero);
        var dayEnd = dayStart.AddDays(1);
        var existing = await _db.Sessions
            .Include(s => s.Educators)
            .Where(s => s.RecurringScheduleId == req.RecurringScheduleId
                     && (s.Status == "scheduled" || s.Status == "rescheduled")
                     && s.StartsAt >= dayStart && s.StartsAt < dayEnd)
            .ToListAsync(ct);

        foreach (var session in existing)
        {
            if (req.Action == "reschedule")
            {
                var newStart = req.NewStartAt!.Value;
                var newEnd = newStart.Add(session.EndsAt - session.StartsAt);
                if (session.RoomId.HasValue
                    && await _sessions.HasRoomConflictAsync(session.RoomId.Value, newStart, newEnd, session.Id, ct))
                    throw new BusinessRuleViolationException(MsgKeys.Rule.RoomBookedNewSlot, session.RoomId);
                foreach (var e in session.Educators)
                    if (await _sessions.HasEducatorConflictAsync(e.EducatorId, newStart, newEnd, session.Id, ct))
                        throw new BusinessRuleViolationException(MsgKeys.Rule.EducatorBookedSlot, e.EducatorId);
                session.Reschedule(newStart, newEnd, session.RoomId, _currentUser.UserId);
            }
            else
            {
                session.Cancel(req.Reason, _currentUser.UserId);
            }
        }

        await _db.SaveChangesAsync(ct);

        return new BulkOperationResultDto(
            existing.Count, $"Exception added; {existing.Count} existing session(s) updated.");
    }
}

// ── BulkGenerateSessionsCommand ───────────────────────────────────────────────

/// <summary>
/// Materialises concrete session rows from a recurring schedule rule for a given date window.
/// Skips occurrences that already have a session, fall on exception dates (skip/cancel),
/// or would cause a room conflict.
/// </summary>
public record BulkGenerateSessionsCommand(
    Guid RecurringScheduleId,
    DateOnly WindowStart,
    DateOnly WindowEnd) : IRequest<BulkOperationResultDto>;

public class BulkGenerateSessionsCommandValidator : AbstractValidator<BulkGenerateSessionsCommand>
{
    public BulkGenerateSessionsCommandValidator()
    {
        RuleFor(x => x.RecurringScheduleId).NotEmpty();
        RuleFor(x => x.WindowEnd).GreaterThan(x => x.WindowStart)
            .WithKey(MsgKeys.Validation.MustBeAfter, Msg.FieldArg("WindowEnd"), Msg.FieldArg("WindowStart"));
    }
}

public sealed class BulkGenerateSessionsCommandHandler
    : IRequestHandler<BulkGenerateSessionsCommand, BulkOperationResultDto>
{
    private readonly IAppDbContext _db;
    private readonly ISessionRepository _sessions;
    private readonly ICurrentUserService _currentUser;

    public BulkGenerateSessionsCommandHandler(
        IAppDbContext db, ISessionRepository sessions, ICurrentUserService currentUser)
    {
        _db = db;
        _sessions = sessions;
        _currentUser = currentUser;
    }

    public async Task<BulkOperationResultDto> Handle(
        BulkGenerateSessionsCommand req, CancellationToken ct)
    {
        var schedule = await _db.RecurringSchedules
            .AsNoTracking()
            .Include(s => s.Exceptions)
            .Include(s => s.Educators)
            .FirstOrDefaultAsync(s => s.Id == req.RecurringScheduleId, ct)
            ?? throw new NotFoundException(MsgKeys.Error.NotFound, new EnumValue("Entity", "RecurringSchedule"));

        if (!schedule.IsActive)
            throw new BusinessRuleViolationException(MsgKeys.Rule.RecurringScheduleInactive);

        Guid? participantStudentId = null;
        if (schedule.StudentProgramId.HasValue)
        {
            var studentProgram = await _db.StudentPrograms
                .AsNoTracking()
                .Where(sp => sp.Id == schedule.StudentProgramId.Value)
                .Select(sp => new { sp.StudentId, sp.Status })
                .FirstOrDefaultAsync(ct)
                ?? throw new NotFoundException(MsgKeys.Error.NotFound, new EnumValue("Entity", "StudentProgram"));

            if (studentProgram.Status != "active")
                throw new BusinessRuleViolationException(MsgKeys.Rule.StudentProgramInactive);

            participantStudentId = studentProgram.StudentId;
        }

        // Load already-generated sessions for this window to avoid duplicates
        var windowStart = req.WindowStart.ToDateTime(schedule.StartTime, DateTimeKind.Utc);
        var windowEnd   = req.WindowEnd.ToDateTime(TimeOnly.MaxValue, DateTimeKind.Utc);

        var existing = await _db.Sessions
            .Where(s => s.RecurringScheduleId == req.RecurringScheduleId
                     && s.StartsAt >= windowStart
                     && s.StartsAt <= windowEnd)
            .Select(s => DateOnly.FromDateTime(s.StartsAt.Date))
            .ToListAsync(ct);

        var existingDates = existing.ToHashSet();

        // Kapalı gün kayıtları (tatil / kapalı / dönem arası): kurum geneli ya da planın kampüsü.
        // "event" seans üretimini engellemez.
        var closures = await _db.CalendarEntries
            .AsNoTracking()
            .Where(c => (c.EntryType == "holiday" || c.EntryType == "closure" || c.EntryType == "term_break")
                     && (c.CampusId == null || c.CampusId == schedule.CampusId)
                     && c.EndsAt > windowStart.AddDays(-2)
                     && c.StartsAt < windowEnd.AddDays(2))
            .Select(c => new { c.StartsAt, c.EndsAt })
            .ToListAsync(ct);

        var exceptionMap = schedule.Exceptions
            .ToDictionary(e => e.ExceptionDate, e => e);

        // Expand occurrence dates
        var occurrences = ExpandOccurrences(schedule, req.WindowStart, req.WindowEnd);

        int created = 0;
        int roomSkipped = 0;
        int educatorSkipped = 0;
        int closureSkipped = 0;

        foreach (var date in occurrences)
        {
            // Skip already generated
            if (existingDates.Contains(date)) continue;

            // Handle exceptions
            DateTimeOffset startsAt;

            if (exceptionMap.TryGetValue(date, out var ex))
            {
                if (ex.Action is "skip" or "cancel") continue;
                if (ex.Action == "reschedule" && ex.NewStartAt.HasValue)
                    startsAt = ex.NewStartAt.Value;
                else continue;
            }
            else
            {
                startsAt = new DateTimeOffset(
                    date.Year, date.Month, date.Day,
                    schedule.StartTime.Hour, schedule.StartTime.Minute, 0,
                    TimeSpan.Zero);
            }

            var endsAt = startsAt.AddMinutes(schedule.DurationMinutes);

            // Tatil / kapalı gün: seans üretilmez, atlanan tarih sayılır.
            if (closures.Any(c => startsAt < c.EndsAt && endsAt > c.StartsAt))
            {
                closureSkipped++;
                continue;
            }

            // Room conflict check
            if (schedule.RoomId.HasValue)
            {
                var conflict = await _sessions.HasRoomConflictAsync(
                    schedule.RoomId.Value, startsAt, endsAt, null, ct);
                if (conflict) { roomSkipped++; continue; }
            }

            // trg_educator_overlap would abort the whole batch on save, so skip
            // conflicting dates up front instead.
            var educatorConflict = false;
            foreach (var e in schedule.Educators)
            {
                if (await _sessions.HasEducatorConflictAsync(e.EducatorId, startsAt, endsAt, null, ct))
                {
                    educatorConflict = true;
                    break;
                }
            }
            if (educatorConflict) { educatorSkipped++; continue; }

            // The eighth parameter of Session.Schedule is program_service_id, not
            // student_program_id; student_program_id belongs on the participant row.
            var session = Session.Schedule(
                schedule.CorporationId, schedule.SessionTypeId ?? Guid.Empty,
                startsAt, endsAt,
                schedule.CampusId, schedule.RoomId, schedule.Id,
                programServiceId: schedule.ProgramServiceId, title: null, isMakeup: false,
                createdBy: _currentUser.UserId, unitCount: schedule.UnitCount);

            if (participantStudentId.HasValue)
                session.Participants.Add(SessionParticipant.Create(
                    schedule.CorporationId, session.Id,
                    participantStudentId.Value, schedule.StudentProgramId));

            foreach (var e in schedule.Educators)
                session.Educators.Add(SessionEducator.Assign(
                    schedule.CorporationId, session.Id, e.EducatorId, e.Role));

            _db.Sessions.Add(session);
            created++;

            // Respect MaxOccurrences
            if (schedule.MaxOccurrences.HasValue &&
                existingDates.Count + created >= schedule.MaxOccurrences.Value)
                break;
        }

        if (created > 0)
            await _db.SaveChangesAsync(ct);

        return new BulkOperationResultDto(
            created,
            $"{created} session(s) generated; {roomSkipped} skipped due to room conflict; " +
            $"{educatorSkipped} skipped due to educator conflict; " +
            $"{closureSkipped} skipped due to holiday/closure.",
            roomSkipped,
            educatorSkipped,
            closureSkipped);
    }

    /// <summary>
    /// Expands the recurrence rule into concrete occurrence dates within the window.
    /// </summary>
    private static IEnumerable<DateOnly> ExpandOccurrences(
        RecurringSchedule schedule, DateOnly windowStart, DateOnly windowEnd)
    {
        var current = schedule.RangeStart > windowStart ? schedule.RangeStart : windowStart;
        var end     = schedule.RangeEnd.HasValue && schedule.RangeEnd < windowEnd
                        ? schedule.RangeEnd.Value
                        : windowEnd;

        return schedule.Frequency switch
        {
            "weekly"   => ExpandWeekly(current, end, schedule.ByWeekday, schedule.IntervalCount),
            "biweekly" => ExpandWeekly(current, end, schedule.ByWeekday, 2),
            "monthly"  => ExpandMonthly(current, end, schedule.ByMonthday),
            _          => []
        };
    }

    private static IEnumerable<DateOnly> ExpandWeekly(
        DateOnly start, DateOnly end, int[]? byWeekday, int intervalWeeks)
    {
        // If no specific weekday filter, emit one occurrence per interval starting from start
        if (byWeekday is null or { Length: 0 })
        {
            var d = start;
            while (d <= end)
            {
                yield return d;
                d = d.AddDays(7 * intervalWeeks);
            }
            yield break;
        }

        // Haftalar, başlangıç gününün haftasından (Pazar=0) itibaren aralıklarla gezilir; döngü
        // hafta başına bakar, aksi halde pencerenin ortasında biten haftadaki günler kaçardı.
        var weekStart = start.AddDays(-(int)start.DayOfWeek);

        while (weekStart <= end)
        {
            foreach (var dow in byWeekday.OrderBy(x => x))
            {
                var candidate = weekStart.AddDays(dow);

                if (candidate >= start && candidate <= end)
                    yield return candidate;
            }

            weekStart = weekStart.AddDays(7 * intervalWeeks);
        }
    }

    private static IEnumerable<DateOnly> ExpandMonthly(
        DateOnly start, DateOnly end, int[]? byMonthday)
    {
        if (byMonthday is null or { Length: 0 })
        {
            var d = start;
            while (d <= end)
            {
                yield return d;
                d = d.AddMonths(1);
            }
            yield break;
        }

        var current = new DateOnly(start.Year, start.Month, 1);

        while (current <= end)
        {
            foreach (var day in byMonthday.OrderBy(x => x))
            {
                var daysInMonth = DateTime.DaysInMonth(current.Year, current.Month);
                if (day < 1 || day > daysInMonth) continue;

                var candidate = new DateOnly(current.Year, current.Month, day);
                if (candidate >= start && candidate <= end)
                    yield return candidate;
            }

            current = current.AddMonths(1);
        }
    }
}

// ── BulkCancelSessionsCommand ─────────────────────────────────────────────────

/// <summary>
/// Cancels all upcoming scheduled sessions that belong to a recurring schedule.
/// Optionally restrict to a date range.
/// </summary>
public record BulkCancelSessionsCommand(
    Guid RecurringScheduleId,
    string? Reason,
    DateOnly? From,
    DateOnly? To) : IRequest<BulkOperationResultDto>;

public class BulkCancelSessionsCommandValidator : AbstractValidator<BulkCancelSessionsCommand>
{
    public BulkCancelSessionsCommandValidator()
    {
        RuleFor(x => x.RecurringScheduleId).NotEmpty();
        RuleFor(x => x.To).GreaterThanOrEqualTo(x => x.From!.Value)
            .When(x => x.From.HasValue && x.To.HasValue)
            .WithKey(MsgKeys.Validation.MustBeAfter, Msg.FieldArg("To"), Msg.FieldArg("From"));
        RuleFor(x => x.Reason).MaximumLength(500);
    }
}

public sealed class BulkCancelSessionsCommandHandler
    : IRequestHandler<BulkCancelSessionsCommand, BulkOperationResultDto>
{
    private readonly IAppDbContext _db;
    private readonly ICurrentUserService _currentUser;

    public BulkCancelSessionsCommandHandler(IAppDbContext db, ICurrentUserService currentUser)
    {
        _db = db;
        _currentUser = currentUser;
    }

    public async Task<BulkOperationResultDto> Handle(BulkCancelSessionsCommand req, CancellationToken ct)
    {
        if (!await _db.RecurringSchedules.AnyAsync(s => s.Id == req.RecurringScheduleId, ct))
            throw new NotFoundException(MsgKeys.Error.NotFound, new EnumValue("Entity", "RecurringSchedule"));

        var now = DateTimeOffset.UtcNow;

        // Tek tek ertelenmiş ("rescheduled") seanslar da henüz yapılmamıştır; onlar da iptal edilir.
        var q = _db.Sessions.Where(s =>
            s.RecurringScheduleId == req.RecurringScheduleId &&
            (s.Status == "scheduled" || s.Status == "rescheduled") &&
            s.StartsAt > now);

        if (req.From.HasValue)
        {
            var from = new DateTimeOffset(req.From.Value.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero);
            q = q.Where(s => s.StartsAt >= from);
        }

        if (req.To.HasValue)
        {
            var to = new DateTimeOffset(req.To.Value.ToDateTime(TimeOnly.MaxValue), TimeSpan.Zero);
            q = q.Where(s => s.StartsAt <= to);
        }

        var sessions = await q.ToListAsync(ct);

        foreach (var s in sessions)
            s.Cancel(req.Reason, _currentUser.UserId);

        if (sessions.Count > 0)
            await _db.SaveChangesAsync(ct);

        return new BulkOperationResultDto(sessions.Count, $"{sessions.Count} session(s) cancelled.");
    }
}

// ── BulkReassignRoomCommand ───────────────────────────────────────────────────

/// <summary>
/// Reassigns the room for all future scheduled sessions of a recurring schedule from a given date.
/// Conflict-checks each session before moving it.
/// </summary>
public record BulkReassignRoomCommand(
    Guid RecurringScheduleId,
    Guid? NewRoomId,
    DateOnly From) : IRequest<BulkOperationResultDto>;

public sealed class BulkReassignRoomCommandHandler
    : IRequestHandler<BulkReassignRoomCommand, BulkOperationResultDto>
{
    private readonly IAppDbContext _db;
    private readonly ISessionRepository _sessions;
    private readonly ICurrentUserService _currentUser;

    public BulkReassignRoomCommandHandler(
        IAppDbContext db, ISessionRepository sessions, ICurrentUserService currentUser)
    {
        _db = db;
        _sessions = sessions;
        _currentUser = currentUser;
    }

    public async Task<BulkOperationResultDto> Handle(BulkReassignRoomCommand req, CancellationToken ct)
    {
        var schedule = await _db.RecurringSchedules
            .FirstOrDefaultAsync(s => s.Id == req.RecurringScheduleId, ct)
            ?? throw new NotFoundException(MsgKeys.Error.NotFound, new EnumValue("Entity", "RecurringSchedule"));

        if (req.NewRoomId.HasValue
            && !await _db.Rooms.AnyAsync(r => r.Id == req.NewRoomId.Value && r.IsActive, ct))
            throw new NotFoundException(MsgKeys.Error.NotFound, new EnumValue("Entity", "Room"));

        var from = new DateTimeOffset(req.From.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero);

        var upcomingSessions = await _db.Sessions
            .Where(s => s.RecurringScheduleId == req.RecurringScheduleId
                     && (s.Status == "scheduled" || s.Status == "rescheduled")
                     && s.StartsAt >= from)
            .OrderBy(s => s.StartsAt)
            .ToListAsync(ct);

        int updated = 0;
        int skipped = 0;

        foreach (var s in upcomingSessions)
        {
            if (req.NewRoomId.HasValue)
            {
                var conflict = await _sessions.HasRoomConflictAsync(
                    req.NewRoomId.Value, s.StartsAt, s.EndsAt, s.Id, ct);
                if (conflict) { skipped++; continue; }
            }

            // Yalnızca oda değişir; seans "ertelendi" durumuna geçmez.
            s.ChangeRoom(req.NewRoomId, _currentUser.UserId);
            updated++;
        }

        // Bundan sonra üretilecek seanslar da yeni odayı kullansın.
        schedule.ChangeRoom(req.NewRoomId, _currentUser.UserId);

        await _db.SaveChangesAsync(ct);

        return new BulkOperationResultDto(
            updated,
            $"{updated} session(s) reassigned; {skipped} skipped due to room conflict.",
            skipped);
    }
}
