using Aynesil.Application.Common.Exceptions;
using Aynesil.Domain.Common;
using Aynesil.Application.Common.Interfaces;
using Aynesil.Application.Common.RefData;
using Aynesil.Application.Features.Finance.Dtos;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Aynesil.Application.Features.Finance.Queries;

// ── GetPackageDefinitionsQuery ────────────────────────────────────────────────

public class GetPackageDefinitionsQuery : PagedQuery, IRequest<PaginatedResult<PackageDefinitionListItemDto>>
{
    public Guid? PackageTypeId { get; set; }
    public Guid? ProgramId { get; set; }
    public bool? IsActive { get; set; }
}

public sealed class GetPackageDefinitionsQueryHandler
    : IRequestHandler<GetPackageDefinitionsQuery, PaginatedResult<PackageDefinitionListItemDto>>
{
    private readonly IAppDbContext _db;
    private readonly ITenantContext _tenant;

    public GetPackageDefinitionsQueryHandler(IAppDbContext db, ITenantContext tenant)
    {
        _db = db;
        _tenant = tenant;
    }

    public async Task<PaginatedResult<PackageDefinitionListItemDto>> Handle(
        GetPackageDefinitionsQuery req, CancellationToken ct)
    {
        var corporationId = _tenant.RequireCorporationId();

        var q = _db.PackageDefinitions.AsNoTracking();

        q = q.Where(p => p.CorporationId == corporationId);
        if (req.PackageTypeId.HasValue)  q = q.Where(p => p.PackageTypeId == req.PackageTypeId.Value);
        if (req.ProgramId.HasValue)      q = q.Where(p => p.ProgramId == req.ProgramId.Value);
        if (req.IsActive.HasValue)       q = q.Where(p => p.IsActive == req.IsActive.Value);

        if (!string.IsNullOrWhiteSpace(req.Search))
        {
            var s = req.Search.Trim().ToLower();
            q = q.Where(p => p.Name.ToLower().Contains(s) || p.Code.ToLower().Contains(s));
        }

        // Sort on entity fields before DTO projection — EF cannot translate OrderBy on DTO ctor.
        var sorted = req.SortBy?.ToLower() switch
        {
            "name"      => req.IsDescending ? q.OrderByDescending(p => p.Name)      : q.OrderBy(p => p.Name),
            "listprice" => req.IsDescending ? q.OrderByDescending(p => p.ListPrice)  : q.OrderBy(p => p.ListPrice),
            _           => q.OrderBy(p => p.Name)
        };

        var total = await sorted.CountAsync(ct);
        var items = await sorted
            .Skip(req.Skip)
            .Take(req.PageSize)
            .Select(p => new PackageDefinitionListItemDto(
                p.Id, p.CorporationId, p.Code, p.Name,
                p.PackageTypeId, p.TotalCredits, p.ListPrice, p.Currency, p.IsActive,
                p.ValidityDays,
                _db.EducationPrograms
                    .Where(g => g.Id == p.ProgramId)
                    .Select(g => g.Name)
                    .FirstOrDefault(),
                null,
                _db.ProgramServices
                    .Where(ps => ps.Id == p.ProgramServiceId)
                    .Select(ps => ps.Name)
                    .FirstOrDefault()))
            .ToListAsync(ct);

        var typeIds = items.Where(i => i.PackageTypeId.HasValue)
            .Select(i => i.PackageTypeId!.Value).Distinct().ToList();
        var typeNames = await RefLabelLoader.LoadAsync(_db, typeIds, _tenant.Locale, ct);
        items = items
            .Select(i => i.PackageTypeId.HasValue
                ? i with { PackageTypeName = typeNames.GetValueOrDefault(i.PackageTypeId.Value) }
                : i)
            .ToList();
        return PaginatedResult<PackageDefinitionListItemDto>.Create(items, total, req.Page, req.PageSize);
    }
}

// ── GetPackageDefinitionQuery ─────────────────────────────────────────────────

public record GetPackageDefinitionQuery(Guid Id) : IRequest<PackageDefinitionDto>;

public sealed class GetPackageDefinitionQueryHandler
    : IRequestHandler<GetPackageDefinitionQuery, PackageDefinitionDto>
{
    private readonly IAppDbContext _db;

    public GetPackageDefinitionQueryHandler(IAppDbContext db) => _db = db;

    public async Task<PackageDefinitionDto> Handle(
        GetPackageDefinitionQuery req, CancellationToken ct)
    {
        var p = await _db.PackageDefinitions.AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == req.Id, ct)
            ?? throw new NotFoundException(MsgKeys.Error.NotFound, new EnumValue("Entity", "PackageDefinition"));

        return new PackageDefinitionDto(
            p.Id, p.CorporationId, p.Code, p.Name,
            p.PackageTypeId, p.ProgramId, p.TotalCredits, p.ValidityDays,
            p.ListPrice, p.Currency, p.IsActive,
            p.CreatedAt, p.UpdatedAt, p.RowVersion,
            p.ProgramServiceId);
    }
}
