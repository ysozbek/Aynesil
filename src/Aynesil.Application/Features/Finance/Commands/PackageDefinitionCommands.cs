using Aynesil.Application.Common.Exceptions;
using Aynesil.Domain.Common;
using Aynesil.Application.Common.Interfaces;
using Aynesil.Application.Features.Finance.Dtos;
using Aynesil.Domain.Modules.Finance.Entities;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Aynesil.Application.Features.Finance.Commands;

// ── CreatePackageDefinitionCommand ────────────────────────────────────────────

public record CreatePackageDefinitionCommand(
    string Code,
    string Name,
    decimal ListPrice,
    Guid? PackageTypeId,
    Guid? ProgramId,
    decimal? TotalCredits,
    int? ValidityDays,
    string Currency = "TRY",
    Guid? ProgramServiceId = null) : IRequest<PackageDefinitionDto>;

public class CreatePackageDefinitionCommandValidator
    : AbstractValidator<CreatePackageDefinitionCommand>
{
    public CreatePackageDefinitionCommandValidator()
    {
        RuleFor(x => x.Code).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
        RuleFor(x => x.ListPrice).GreaterThanOrEqualTo(0);
        RuleFor(x => x.TotalCredits).GreaterThan(0).When(x => x.TotalCredits.HasValue);
        RuleFor(x => x.ValidityDays).GreaterThan(0).When(x => x.ValidityDays.HasValue);
        RuleFor(x => x.Currency).NotEmpty().Length(3);
    }
}

public sealed class CreatePackageDefinitionCommandHandler
    : IRequestHandler<CreatePackageDefinitionCommand, PackageDefinitionDto>
{
    private readonly IAppDbContext _db;
    private readonly ITenantContext _tenant;

    public CreatePackageDefinitionCommandHandler(IAppDbContext db, ITenantContext tenant)
    {
        _db = db;
        _tenant = tenant;
    }

    public async Task<PackageDefinitionDto> Handle(
        CreatePackageDefinitionCommand req, CancellationToken ct)
    {
        var corporationId = _tenant.RequireCorporationId();

        var duplicate = await _db.PackageDefinitions.AnyAsync(
            p => p.CorporationId == corporationId && p.Code == req.Code, ct);

        if (duplicate)
            throw new BusinessRuleViolationException(MsgKeys.Rule.CodeAlreadyExists, new EnumValue("Entity", "PackageDefinition"), req.Code);

        await PackageServiceRules.EnsureServiceInProgramAsync(_db, req.ProgramId, req.ProgramServiceId, ct);

        var definition = PackageDefinition.Create(
            corporationId, req.Code, req.Name, req.ListPrice,
            req.PackageTypeId, req.ProgramId,
            req.TotalCredits, req.ValidityDays, req.Currency,
            req.ProgramServiceId);

        _db.PackageDefinitions.Add(definition);
        await _db.SaveChangesAsync(ct);

        return new PackageDefinitionDto(
            definition.Id, definition.CorporationId,
            definition.Code, definition.Name,
            definition.PackageTypeId, definition.ProgramId,
            definition.TotalCredits, definition.ValidityDays,
            definition.ListPrice, definition.Currency, definition.IsActive,
            definition.CreatedAt, definition.UpdatedAt, definition.RowVersion,
            definition.ProgramServiceId);
    }
}

// ── UpdatePackageDefinitionCommand ────────────────────────────────────────────

public record UpdatePackageDefinitionCommand(
    Guid Id,
    string Code,
    string Name,
    decimal ListPrice,
    Guid? PackageTypeId,
    Guid? ProgramId,
    decimal? TotalCredits,
    int? ValidityDays,
    string Currency,
    int RowVersion,
    Guid? ProgramServiceId = null) : IRequest<PackageDefinitionDto>;

public class UpdatePackageDefinitionCommandValidator
    : AbstractValidator<UpdatePackageDefinitionCommand>
{
    public UpdatePackageDefinitionCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.Code).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
        RuleFor(x => x.ListPrice).GreaterThanOrEqualTo(0);
        RuleFor(x => x.TotalCredits).GreaterThan(0).When(x => x.TotalCredits.HasValue);
        RuleFor(x => x.ValidityDays).GreaterThan(0).When(x => x.ValidityDays.HasValue);
        RuleFor(x => x.Currency).NotEmpty().Length(3);
    }
}

public sealed class UpdatePackageDefinitionCommandHandler
    : IRequestHandler<UpdatePackageDefinitionCommand, PackageDefinitionDto>
{
    private readonly IAppDbContext _db;

    public UpdatePackageDefinitionCommandHandler(IAppDbContext db) => _db = db;

    public async Task<PackageDefinitionDto> Handle(
        UpdatePackageDefinitionCommand req, CancellationToken ct)
    {
        var definition = await _db.PackageDefinitions
            .FirstOrDefaultAsync(p => p.Id == req.Id, ct)
            ?? throw new NotFoundException(MsgKeys.Error.NotFound, new EnumValue("Entity", "PackageDefinition"));

        if (definition.RowVersion != req.RowVersion)
            throw new BusinessRuleViolationException(MsgKeys.Error.Concurrency);

        await PackageServiceRules.EnsureServiceInProgramAsync(_db, req.ProgramId, req.ProgramServiceId, ct);

        definition.UpdateDetails(
            req.Code, req.Name, req.ListPrice,
            req.PackageTypeId, req.ProgramId,
            req.TotalCredits, req.ValidityDays, req.Currency,
            req.ProgramServiceId);

        await _db.SaveChangesAsync(ct);

        return new PackageDefinitionDto(
            definition.Id, definition.CorporationId,
            definition.Code, definition.Name,
            definition.PackageTypeId, definition.ProgramId,
            definition.TotalCredits, definition.ValidityDays,
            definition.ListPrice, definition.Currency, definition.IsActive,
            definition.CreatedAt, definition.UpdatedAt, definition.RowVersion,
            definition.ProgramServiceId);
    }
}

// ── Paket → hizmet kuralı ─────────────────────────────────────────────────────

internal static class PackageServiceRules
{
    /// <summary>Hizmete bağlı paket: hizmet, paketin programına ait olmalıdır (DB'de composite FK ile de korunur).</summary>
    public static async Task EnsureServiceInProgramAsync(
        IAppDbContext db, Guid? programId, Guid? programServiceId, CancellationToken ct)
    {
        if (programServiceId is null) return;
        if (programId is null)
            throw new BusinessRuleViolationException(MsgKeys.Rule.PackageServiceNotInProgram);

        var belongs = await db.ProgramServices.AsNoTracking()
            .AnyAsync(ps => ps.Id == programServiceId && ps.ProgramId == programId, ct);
        if (!belongs)
            throw new BusinessRuleViolationException(MsgKeys.Rule.PackageServiceNotInProgram);
    }
}

// ── ActivatePackageDefinitionCommand ─────────────────────────────────────────

public record ActivatePackageDefinitionCommand(Guid Id) : IRequest;

public sealed class ActivatePackageDefinitionCommandHandler
    : IRequestHandler<ActivatePackageDefinitionCommand>
{
    private readonly IAppDbContext _db;

    public ActivatePackageDefinitionCommandHandler(IAppDbContext db) => _db = db;

    public async Task Handle(ActivatePackageDefinitionCommand req, CancellationToken ct)
    {
        var definition = await _db.PackageDefinitions
            .FirstOrDefaultAsync(p => p.Id == req.Id, ct)
            ?? throw new NotFoundException(MsgKeys.Error.NotFound, new EnumValue("Entity", "PackageDefinition"));

        definition.Activate();
        await _db.SaveChangesAsync(ct);
    }
}

// ── DeactivatePackageDefinitionCommand ────────────────────────────────────────

public record DeactivatePackageDefinitionCommand(Guid Id) : IRequest;

public sealed class DeactivatePackageDefinitionCommandHandler
    : IRequestHandler<DeactivatePackageDefinitionCommand>
{
    private readonly IAppDbContext _db;

    public DeactivatePackageDefinitionCommandHandler(IAppDbContext db) => _db = db;

    public async Task Handle(DeactivatePackageDefinitionCommand req, CancellationToken ct)
    {
        var definition = await _db.PackageDefinitions
            .FirstOrDefaultAsync(p => p.Id == req.Id, ct)
            ?? throw new NotFoundException(MsgKeys.Error.NotFound, new EnumValue("Entity", "PackageDefinition"));

        definition.Deactivate();
        await _db.SaveChangesAsync(ct);
    }
}

// ── DeletePackageDefinitionCommand ────────────────────────────────────────────

public record DeletePackageDefinitionCommand(Guid Id) : IRequest;

public sealed class DeletePackageDefinitionCommandHandler
    : IRequestHandler<DeletePackageDefinitionCommand>
{
    private readonly IAppDbContext _db;
    private readonly ICurrentUserService _currentUser;

    public DeletePackageDefinitionCommandHandler(
        IAppDbContext db, ICurrentUserService currentUser)
    {
        _db          = db;
        _currentUser = currentUser;
    }

    public async Task Handle(DeletePackageDefinitionCommand req, CancellationToken ct)
    {
        var definition = await _db.PackageDefinitions
            .FirstOrDefaultAsync(p => p.Id == req.Id, ct)
            ?? throw new NotFoundException(MsgKeys.Error.NotFound, new EnumValue("Entity", "PackageDefinition"));

        var hasActivePurchases = await _db.StudentPackages
            .AnyAsync(sp => sp.PackageDefinitionId == req.Id && sp.Status == "active", ct);

        if (hasActivePurchases)
            throw new BusinessRuleViolationException(MsgKeys.Rule.PackageDefinitionInUse);

        definition.SoftDelete(_currentUser.UserId);
        await _db.SaveChangesAsync(ct);
    }
}
