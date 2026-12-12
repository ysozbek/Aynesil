using Aynesil.Application.Common.Exceptions;
using Aynesil.Domain.Common;
using Aynesil.Application.Common.Interfaces;
using Aynesil.Application.Features.Scheduling.Dtos;
using Aynesil.Domain.Modules.Scheduling.Entities;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Aynesil.Application.Features.Scheduling.Commands;

// ── RequestMakeupCommand ──────────────────────────────────────────────────────

public record RequestMakeupCommand(
    Guid StudentId,
    Guid? MissedSessionId,
    Guid? MissedReasonId,
    string? Note,
    DateOnly? ExpiresOn) : IRequest<MakeupRequestDto>;

public class RequestMakeupCommandValidator : AbstractValidator<RequestMakeupCommand>
{
    public RequestMakeupCommandValidator()
    {
        RuleFor(x => x.StudentId).NotEmpty();
        RuleFor(x => x.Note).MaximumLength(2000).When(x => x.Note != null);
    }
}

public sealed class RequestMakeupCommandHandler : IRequestHandler<RequestMakeupCommand, MakeupRequestDto>
{
    private readonly IAppDbContext _db;
    private readonly ITenantContext _tenant;
    private readonly ICurrentUserService _currentUser;

    public RequestMakeupCommandHandler(IAppDbContext db, ICurrentUserService currentUser, ITenantContext tenant)
    {
        _tenant = tenant;
        _db = db;
        _currentUser = currentUser;
    }

    public async Task<MakeupRequestDto> Handle(RequestMakeupCommand req, CancellationToken ct)
    {
        var corporationId = _tenant.RequireCorporationId();

        var makeup = MakeupRequest.Create(
            corporationId, req.StudentId,
            req.MissedSessionId, req.MissedReasonId,
            req.Note, req.ExpiresOn, _currentUser.UserId);

        _db.MakeupRequests.Add(makeup);
        await _db.SaveChangesAsync(ct);

        return await LoadDtoAsync(_db, makeup.Id, ct);
    }

    internal static async Task<MakeupRequestDto> LoadDtoAsync(
        IAppDbContext db, Guid id, CancellationToken ct)
    {
        var m = await db.MakeupRequests.AsNoTracking()
            .FirstOrDefaultAsync(r => r.Id == id, ct)
            ?? throw new NotFoundException(MsgKeys.Error.NotFound, new EnumValue("Entity", "MakeupRequest"));

        var student = await db.Students.AsNoTracking()
            .Where(s => s.Id == m.StudentId)
            .Select(s => new { s.FirstName, s.LastName })
            .FirstOrDefaultAsync(ct);

        var name = student is null ? "" : $"{student.FirstName} {student.LastName}".Trim();
        return SchedulingProjection.ToMakeupDto(m, name);
    }
}

// ── ApproveMakeupCommand ──────────────────────────────────────────────────────

public record ApproveMakeupCommand(Guid Id, int RowVersion) : IRequest<MakeupRequestDto>;

public sealed class ApproveMakeupCommandHandler : IRequestHandler<ApproveMakeupCommand, MakeupRequestDto>
{
    private readonly IAppDbContext _db;

    public ApproveMakeupCommandHandler(IAppDbContext db) => _db = db;

    public async Task<MakeupRequestDto> Handle(ApproveMakeupCommand req, CancellationToken ct)
    {
        var makeup = await _db.MakeupRequests.FirstOrDefaultAsync(m => m.Id == req.Id, ct)
            ?? throw new NotFoundException(MsgKeys.Error.NotFound, new EnumValue("Entity", "MakeupRequest"));

        if (makeup.RowVersion != req.RowVersion)
            throw new BusinessRuleViolationException(MsgKeys.Error.Concurrency);

        makeup.Approve();
        await _db.SaveChangesAsync(ct);
        return await RequestMakeupCommandHandler.LoadDtoAsync(_db, makeup.Id, ct);
    }
}

// ── RejectMakeupCommand ───────────────────────────────────────────────────────

public record RejectMakeupCommand(Guid Id, string? Note, int RowVersion) : IRequest<MakeupRequestDto>;

public sealed class RejectMakeupCommandHandler : IRequestHandler<RejectMakeupCommand, MakeupRequestDto>
{
    private readonly IAppDbContext _db;

    public RejectMakeupCommandHandler(IAppDbContext db) => _db = db;

    public async Task<MakeupRequestDto> Handle(RejectMakeupCommand req, CancellationToken ct)
    {
        var makeup = await _db.MakeupRequests.FirstOrDefaultAsync(m => m.Id == req.Id, ct)
            ?? throw new NotFoundException(MsgKeys.Error.NotFound, new EnumValue("Entity", "MakeupRequest"));

        if (makeup.RowVersion != req.RowVersion)
            throw new BusinessRuleViolationException(MsgKeys.Error.Concurrency);

        makeup.Reject(req.Note);
        await _db.SaveChangesAsync(ct);
        return await RequestMakeupCommandHandler.LoadDtoAsync(_db, makeup.Id, ct);
    }
}

// ── AssignMakeupSessionCommand ────────────────────────────────────────────────

public record AssignMakeupSessionCommand(
    Guid Id,
    Guid MakeupSessionId,
    int RowVersion) : IRequest<MakeupRequestDto>;

public sealed class AssignMakeupSessionCommandHandler
    : IRequestHandler<AssignMakeupSessionCommand, MakeupRequestDto>
{
    private readonly IAppDbContext _db;

    public AssignMakeupSessionCommandHandler(IAppDbContext db) => _db = db;

    public async Task<MakeupRequestDto> Handle(AssignMakeupSessionCommand req, CancellationToken ct)
    {
        var makeup = await _db.MakeupRequests.FirstOrDefaultAsync(m => m.Id == req.Id, ct)
            ?? throw new NotFoundException(MsgKeys.Error.NotFound, new EnumValue("Entity", "MakeupRequest"));

        if (makeup.RowVersion != req.RowVersion)
            throw new BusinessRuleViolationException(MsgKeys.Error.Concurrency);

        var makeupSession = await _db.Sessions.AsNoTracking()
            .Where(s => s.Id == req.MakeupSessionId)
            .Select(s => new { s.ProgramServiceId, s.UnitCount })
            .FirstOrDefaultAsync(ct)
            ?? throw new NotFoundException(MsgKeys.Error.NotFound, new EnumValue("Entity", "Session"));

        // Telafi, kaçırılan seansın hizmetini ve seans sayısını devralır (kredi aynı paketten aynı miktarda düşsün).
        if (makeup.MissedSessionId is { } missedId)
        {
            var missed = await _db.Sessions.AsNoTracking()
                .Where(s => s.Id == missedId)
                .Select(s => new { s.ProgramServiceId, s.UnitCount })
                .FirstOrDefaultAsync(ct);
            if (missed?.ProgramServiceId is not null
                && (missed.ProgramServiceId != makeupSession.ProgramServiceId
                    || missed.UnitCount != makeupSession.UnitCount))
                throw new BusinessRuleViolationException(MsgKeys.Rule.MakeupServiceMismatch);
        }

        // Başka öğrencinin seansı telafi olarak atanamaz.
        var studentInSession = await _db.SessionParticipants.AnyAsync(
            p => p.SessionId == req.MakeupSessionId && p.StudentId == makeup.StudentId, ct);
        if (!studentInSession)
            throw new BusinessRuleViolationException(MsgKeys.Rule.MakeupSessionStudentMismatch);

        makeup.AssignMakeupSession(req.MakeupSessionId);
        await _db.SaveChangesAsync(ct);
        return await RequestMakeupCommandHandler.LoadDtoAsync(_db, makeup.Id, ct);
    }
}

// ── CompleteMakeupCommand ─────────────────────────────────────────────────────

public record CompleteMakeupCommand(Guid Id, int RowVersion) : IRequest<MakeupRequestDto>;

public sealed class CompleteMakeupCommandHandler : IRequestHandler<CompleteMakeupCommand, MakeupRequestDto>
{
    private readonly IAppDbContext _db;

    public CompleteMakeupCommandHandler(IAppDbContext db) => _db = db;

    public async Task<MakeupRequestDto> Handle(CompleteMakeupCommand req, CancellationToken ct)
    {
        var makeup = await _db.MakeupRequests.FirstOrDefaultAsync(m => m.Id == req.Id, ct)
            ?? throw new NotFoundException(MsgKeys.Error.NotFound, new EnumValue("Entity", "MakeupRequest"));

        if (makeup.RowVersion != req.RowVersion)
            throw new BusinessRuleViolationException(MsgKeys.Error.Concurrency);

        makeup.MarkCompleted();
        await _db.SaveChangesAsync(ct);
        return await RequestMakeupCommandHandler.LoadDtoAsync(_db, makeup.Id, ct);
    }
}
