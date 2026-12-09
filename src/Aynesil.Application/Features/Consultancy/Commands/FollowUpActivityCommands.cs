using Aynesil.Application.Common.Exceptions;
using Aynesil.Domain.Common;
using Aynesil.Application.Common.Localization;
using Aynesil.Application.Common.Validation;
using Aynesil.Application.Common.Interfaces;
using Aynesil.Application.Features.Consultancy.Dtos;
using Aynesil.Domain.Modules.Consultancy.Entities;
using FluentValidation;
using ValidationException = Aynesil.Application.Common.Exceptions.ValidationException;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Aynesil.Application.Features.Consultancy.Commands;

// ── CreateFollowUpActivityCommand ─────────────────────────────────────────────

public record CreateFollowUpActivityCommand(
    string Title,
    Guid? ConsultancyPlanId,
    Guid? SchoolVisitId,
    Guid? ObservationRecordId,
    string? Description,
    DateOnly? DueDate,
    Guid? AssignedTo) : IRequest<FollowUpActivityDto>;

public class CreateFollowUpActivityCommandValidator
    : AbstractValidator<CreateFollowUpActivityCommand>
{
    public CreateFollowUpActivityCommandValidator()
    {
        RuleFor(x => x.Title).NotEmpty().MaximumLength(300);
        RuleFor(x => x)
            .Must(x => x.ConsultancyPlanId.HasValue || x.SchoolVisitId.HasValue)
            .WithKey(MsgKeys.Validation.AtLeastOneOf, Msg.FieldList("ConsultancyPlanId", "SchoolVisitId"));
    }
}

public sealed class CreateFollowUpActivityCommandHandler
    : IRequestHandler<CreateFollowUpActivityCommand, FollowUpActivityDto>
{
    private readonly IAppDbContext _db;
    private readonly ICurrentUserService _currentUser;
    private readonly ITenantContext _tenant;

    public CreateFollowUpActivityCommandHandler(IAppDbContext db, ITenantContext tenant, ICurrentUserService currentUser)
    {
        _currentUser = currentUser;
        _db = db;
        _tenant = tenant;
    }

    public async Task<FollowUpActivityDto> Handle(
        CreateFollowUpActivityCommand req, CancellationToken ct)
    {
        var corporationId = _tenant.RequireCorporationId();

        if (req.ConsultancyPlanId.HasValue)
        {
            var planExists = await _db.ConsultancyPlans
                .AnyAsync(p => p.CorporationId == corporationId && p.Id == req.ConsultancyPlanId.Value, ct);
            if (!planExists)
                throw new NotFoundException(MsgKeys.Error.NotFound, new EnumValue("Entity", "ConsultancyPlan"));
        }

        if (req.SchoolVisitId.HasValue)
        {
            var visitExists = await _db.SchoolVisits
                .AnyAsync(v => v.CorporationId == corporationId && v.Id == req.SchoolVisitId.Value, ct);
            if (!visitExists)
                throw new NotFoundException(MsgKeys.Error.NotFound, new EnumValue("Entity", "SchoolVisit"));
        }

        var activity = FollowUpActivity.Create(
            corporationId, req.Title,
            req.ConsultancyPlanId, req.SchoolVisitId, req.ObservationRecordId,
            req.Description, req.DueDate, req.AssignedTo, _currentUser.UserId);

        _db.FollowUpActivities.Add(activity);
        await _db.SaveChangesAsync(ct);

        return await BuildDto(activity.Id, ct);
    }

    internal async Task<FollowUpActivityDto> BuildDto(Guid id, CancellationToken ct)
        => await ProjectFollowUpDto(_db, id, ct)
           ?? throw new NotFoundException(MsgKeys.Rule.FollowUpNotFoundAfterSave);

    internal static async Task<FollowUpActivityDto?> ProjectFollowUpDto(
        IAppDbContext db, Guid id, CancellationToken ct)
        => await (
            from a in db.FollowUpActivities.AsNoTracking()
            where a.Id == id
            join p in db.ConsultancyPlans.AsNoTracking()
                on a.ConsultancyPlanId equals p.Id into planGrp
            from p in planGrp.DefaultIfEmpty()
            join v in db.SchoolVisits.AsNoTracking()
                on a.SchoolVisitId equals v.Id into visitGrp
            from v in visitGrp.DefaultIfEmpty()
            join e in db.Educators.AsNoTracking()
                on a.AssignedTo equals (Guid?)e.Id into eduGrp
            from e in eduGrp.DefaultIfEmpty()
            select new FollowUpActivityDto(
                a.Id, a.CorporationId,
                a.ConsultancyPlanId, p != null ? p.Name : null,
                a.SchoolVisitId, v != null ? v.VisitDate : (DateOnly?)null,
                a.ObservationRecordId,
                a.Title, a.Description, a.DueDate, a.AssignedTo,
                a.Status, a.CompletedAt, a.CompletedBy, a.Notes,
                a.CreatedAt, a.UpdatedAt, a.RowVersion,
                e != null ? e.FirstName + " " + e.LastName : null)
        ).FirstOrDefaultAsync(ct);
}

// ── UpdateFollowUpActivityCommand ─────────────────────────────────────────────

public record UpdateFollowUpActivityCommand(
    Guid Id,
    string Title,
    string? Description,
    DateOnly? DueDate,
    Guid? AssignedTo,
    string? Notes,
    int RowVersion) : IRequest;

public class UpdateFollowUpActivityCommandValidator
    : AbstractValidator<UpdateFollowUpActivityCommand>
{
    public UpdateFollowUpActivityCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.Title).NotEmpty().MaximumLength(300);
        RuleFor(x => x.RowVersion).GreaterThan(0);
    }
}

public sealed class UpdateFollowUpActivityCommandHandler
    : IRequestHandler<UpdateFollowUpActivityCommand>
{
    private readonly IAppDbContext _db;
    private readonly ICurrentUserService _currentUser;

    public UpdateFollowUpActivityCommandHandler(IAppDbContext db, ICurrentUserService currentUser)
    {
        _db = db;
        _currentUser = currentUser;
    }

    public async Task Handle(UpdateFollowUpActivityCommand req, CancellationToken ct)
    {
        var activity = await _db.FollowUpActivities
            .FirstOrDefaultAsync(a => a.Id == req.Id, ct)
            ?? throw new NotFoundException(MsgKeys.Error.NotFound, new EnumValue("Entity", "FollowUpActivity"));
        if (activity.RowVersion != req.RowVersion)
            throw new ValidationException([ValidationFailures.For(nameof(req.RowVersion), MsgKeys.Error.Concurrency)]);

        activity.Update(req.Title, req.Description, req.DueDate,
            req.AssignedTo, req.Notes, _currentUser.UserId);

        await _db.SaveChangesAsync(ct);
    }
}

// ── StartFollowUpActivityCommand ──────────────────────────────────────────────

public record StartFollowUpActivityCommand(Guid Id) : IRequest;

public sealed class StartFollowUpActivityCommandHandler
    : IRequestHandler<StartFollowUpActivityCommand>
{
    private readonly IAppDbContext _db;
    private readonly ICurrentUserService _currentUser;

    public StartFollowUpActivityCommandHandler(IAppDbContext db, ICurrentUserService currentUser)
    {
        _db = db;
        _currentUser = currentUser;
    }

    public async Task Handle(StartFollowUpActivityCommand req, CancellationToken ct)
    {
        var activity = await _db.FollowUpActivities
            .FirstOrDefaultAsync(a => a.Id == req.Id, ct)
            ?? throw new NotFoundException(MsgKeys.Error.NotFound, new EnumValue("Entity", "FollowUpActivity"));

        activity.StartProgress(_currentUser.UserId);
        await _db.SaveChangesAsync(ct);
    }
}

// ── CompleteFollowUpActivityCommand ───────────────────────────────────────────

public record CompleteFollowUpActivityCommand(
    Guid Id,
    string? Notes) : IRequest;

public sealed class CompleteFollowUpActivityCommandHandler
    : IRequestHandler<CompleteFollowUpActivityCommand>
{
    private readonly IAppDbContext _db;
    private readonly ICurrentUserService _currentUser;

    public CompleteFollowUpActivityCommandHandler(IAppDbContext db, ICurrentUserService currentUser)
    {
        _db = db;
        _currentUser = currentUser;
    }

    public async Task Handle(CompleteFollowUpActivityCommand req, CancellationToken ct)
    {
        var activity = await _db.FollowUpActivities
            .FirstOrDefaultAsync(a => a.Id == req.Id, ct)
            ?? throw new NotFoundException(MsgKeys.Error.NotFound, new EnumValue("Entity", "FollowUpActivity"));

        activity.Complete(req.Notes, _currentUser.UserId);
        await _db.SaveChangesAsync(ct);
    }
}

// ── CancelFollowUpActivityCommand ─────────────────────────────────────────────

public record CancelFollowUpActivityCommand(Guid Id) : IRequest;

public sealed class CancelFollowUpActivityCommandHandler
    : IRequestHandler<CancelFollowUpActivityCommand>
{
    private readonly IAppDbContext _db;
    private readonly ICurrentUserService _currentUser;

    public CancelFollowUpActivityCommandHandler(IAppDbContext db, ICurrentUserService currentUser)
    {
        _db = db;
        _currentUser = currentUser;
    }

    public async Task Handle(CancelFollowUpActivityCommand req, CancellationToken ct)
    {
        var activity = await _db.FollowUpActivities
            .FirstOrDefaultAsync(a => a.Id == req.Id, ct)
            ?? throw new NotFoundException(MsgKeys.Error.NotFound, new EnumValue("Entity", "FollowUpActivity"));

        activity.Cancel(_currentUser.UserId);
        await _db.SaveChangesAsync(ct);
    }
}

// ── DeleteFollowUpActivityCommand ─────────────────────────────────────────────

public record DeleteFollowUpActivityCommand(Guid Id) : IRequest;

public sealed class DeleteFollowUpActivityCommandHandler
    : IRequestHandler<DeleteFollowUpActivityCommand>
{
    private readonly IAppDbContext _db;

    public DeleteFollowUpActivityCommandHandler(IAppDbContext db) => _db = db;

    public async Task Handle(DeleteFollowUpActivityCommand req, CancellationToken ct)
    {
        var activity = await _db.FollowUpActivities
            .FirstOrDefaultAsync(a => a.Id == req.Id, ct)
            ?? throw new NotFoundException(MsgKeys.Error.NotFound, new EnumValue("Entity", "FollowUpActivity"));

        if (activity.Status is "completed")
            throw new BusinessRuleViolationException(MsgKeys.Rule.FollowUpDeleteCompleted);

        _db.FollowUpActivities.Remove(activity);
        await _db.SaveChangesAsync(ct);
    }
}
