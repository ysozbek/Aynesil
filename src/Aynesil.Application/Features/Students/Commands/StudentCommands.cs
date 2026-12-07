using Aynesil.Application.Common.Exceptions;
using Aynesil.Domain.Common;
using Aynesil.Application.Common.Interfaces;
using Aynesil.Application.Features.Students.Dtos;
using Aynesil.Domain.Modules.Students.Entities;
using Aynesil.Domain.Modules.Students.Events;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Aynesil.Application.Features.Students.Commands;

// ── CreateStudentCommand ──────────────────────────────────────────────────────

public record CreateStudentCommand(
    string FirstName,
    string LastName,
    string? StudentNo,
    string? NationalId,
    DateOnly? BirthDate,
    string? Gender,
    Guid? PrimaryCampusId,
    Guid? StatusId,
    Guid? LeadId,
    string? Notes) : IRequest<StudentDto>;

public class CreateStudentCommandValidator : AbstractValidator<CreateStudentCommand>
{
    public CreateStudentCommandValidator()
    {
        RuleFor(x => x.FirstName).NotEmpty().MaximumLength(200);
        RuleFor(x => x.LastName).NotEmpty().MaximumLength(200);
        RuleFor(x => x.StudentNo).MaximumLength(50).When(x => x.StudentNo is not null);
    }
}

public sealed class CreateStudentCommandHandler
    : IRequestHandler<CreateStudentCommand, StudentDto>
{
    private readonly IAppDbContext _db;
    private readonly ITenantContext _tenant;
    private readonly ICurrentUserService _currentUser;
    private readonly IRefDataService _refData;

    public CreateStudentCommandHandler(
        IAppDbContext db, ICurrentUserService currentUser, ITenantContext tenant, IRefDataService refData)
    {
        _tenant = tenant;
        _db = db;
        _currentUser = currentUser;
        _refData = refData;
    }

    public async Task<StudentDto> Handle(CreateStudentCommand req, CancellationToken ct)
    {
        var corporationId = _tenant.RequireCorporationId();

        if (req.StudentNo is not null)
        {
            var taken = await _db.Students
                .AnyAsync(s => s.CorporationId == corporationId && s.StudentNo == req.StudentNo, ct);
            if (taken)
                throw new BusinessRuleViolationException(MsgKeys.Rule.StudentNumberInUse, req.StudentNo);
        }

        if (req.StatusId.HasValue)
        {
            var validStatus = await _db.RefValues.AnyAsync(
                r => r.Id == req.StatusId.Value && r.RefType!.Code == "student_status", ct);
            if (!validStatus)
                throw new NotFoundException(MsgKeys.Rule.InvalidRefValue, new EnumValue("RefType", "student_status"), req.StatusId);
        }

        // Durum verilmezse (ör. adaydan dönüşüm) student_status'un varsayılan değeri ("Aday") atanır;
        // yoksa öğrenci durumsuz kalır, listede durum boş görünür ve durum filtresine takılmaz.
        var statusId = req.StatusId ?? (await _refData.GetDefaultAsync("student_status", ct))?.Id;

        var student = Student.Create(
            corporationId, req.FirstName, req.LastName,
            req.StudentNo, req.NationalId, req.BirthDate, req.Gender,
            req.PrimaryCampusId, statusId, req.LeadId, req.Notes,
            _currentUser.UserId);

        _db.Students.Add(student);

        // Keep primary_campus_id and student_campus in sync on create.
        if (req.PrimaryCampusId.HasValue)
        {
            var enrollment = new StudentCampus
            {
                CorporationId = corporationId,
                StudentId     = student.Id,
                CampusId      = req.PrimaryCampusId.Value,
                IsPrimary     = true,
                ActiveFrom    = DateOnly.FromDateTime(DateTime.UtcNow)
            };
            enrollment.AddDomainEvent(new StudentEnrolledEvent(
                student.Id, corporationId, req.PrimaryCampusId.Value, true, _currentUser.UserId));
            _db.StudentCampuses.Add(enrollment);
        }

        await _db.SaveChangesAsync(ct);

        return (await StudentProjection.LoadStudentAsync(_db, student.Id, ct))!;
    }
}

// ── UpdateStudentCommand ──────────────────────────────────────────────────────

public record UpdateStudentCommand(
    Guid Id,
    string FirstName,
    string LastName,
    string? StudentNo,
    string? NationalId,
    DateOnly? BirthDate,
    string? Gender,
    Guid? PrimaryCampusId,
    string? Notes,
    int RowVersion) : IRequest<StudentDto>;

public class UpdateStudentCommandValidator : AbstractValidator<UpdateStudentCommand>
{
    public UpdateStudentCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.FirstName).NotEmpty().MaximumLength(200);
        RuleFor(x => x.LastName).NotEmpty().MaximumLength(200);
        RuleFor(x => x.StudentNo).MaximumLength(50).When(x => x.StudentNo is not null);
    }
}

public sealed class UpdateStudentCommandHandler
    : IRequestHandler<UpdateStudentCommand, StudentDto>
{
    private readonly IAppDbContext _db;
    private readonly ICurrentUserService _currentUser;

    public UpdateStudentCommandHandler(IAppDbContext db, ICurrentUserService currentUser)
    {
        _db = db;
        _currentUser = currentUser;
    }

    public async Task<StudentDto> Handle(UpdateStudentCommand req, CancellationToken ct)
    {
        var student = await _db.Students
            .FirstOrDefaultAsync(s => s.Id == req.Id, ct)
            ?? throw new NotFoundException(MsgKeys.Error.NotFound, new EnumValue("Entity", "Student"));

        if (student.RowVersion != req.RowVersion)
            throw new BusinessRuleViolationException(MsgKeys.Error.Concurrency);

        if (req.StudentNo is not null)
        {
            var taken = await _db.Students.AnyAsync(
                s => s.CorporationId == student.CorporationId
                  && s.StudentNo == req.StudentNo
                  && s.Id != req.Id, ct);
            if (taken)
                throw new BusinessRuleViolationException(MsgKeys.Rule.StudentNumberInUse, req.StudentNo);
        }

        student.UpdateProfile(
            req.FirstName, req.LastName, req.StudentNo,
            req.NationalId, req.BirthDate, req.Gender,
            req.PrimaryCampusId, req.Notes, _currentUser.UserId);

        await _db.SaveChangesAsync(ct);

        return (await StudentProjection.LoadStudentAsync(_db, student.Id, ct))!;
    }
}

// ── DeleteStudentCommand ──────────────────────────────────────────────────────

public record DeleteStudentCommand(Guid Id) : IRequest;

public sealed class DeleteStudentCommandHandler : IRequestHandler<DeleteStudentCommand>
{
    private readonly IAppDbContext _db;
    private readonly ICurrentUserService _currentUser;

    public DeleteStudentCommandHandler(IAppDbContext db, ICurrentUserService currentUser)
    {
        _db = db;
        _currentUser = currentUser;
    }

    public async Task Handle(DeleteStudentCommand req, CancellationToken ct)
    {
        var student = await _db.Students
            .FirstOrDefaultAsync(s => s.Id == req.Id, ct)
            ?? throw new NotFoundException(MsgKeys.Error.NotFound, new EnumValue("Entity", "Student"));

        student.SoftDelete(_currentUser.UserId);
        await _db.SaveChangesAsync(ct);
    }
}
