using Aynesil.Application.Common.Exceptions;
using Aynesil.Domain.Common;
using Aynesil.Application.Common.Interfaces;
using Aynesil.Application.Features.Legal.Dtos;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Aynesil.Application.Features.Legal.Queries;

// ── GetConsentTemplatesQuery ──────────────────────────────────────────────────

public record GetConsentTemplatesQuery(
    Guid? ConsentTypeId = null,
    bool? IsCurrent = null,
    bool? IsMandatory = null,
    int Page = 1,
    int PageSize = 20) : IRequest<PaginatedResult<ConsentTemplateListItemDto>>;

public sealed class GetConsentTemplatesQueryHandler
    : IRequestHandler<GetConsentTemplatesQuery, PaginatedResult<ConsentTemplateListItemDto>>
{
    private readonly IAppDbContext _db;
    private readonly ITenantContext _tenant;

    public GetConsentTemplatesQueryHandler(IAppDbContext db, ITenantContext tenant)
    {
        _db = db;
        _tenant = tenant;
    }

    public async Task<PaginatedResult<ConsentTemplateListItemDto>> Handle(
        GetConsentTemplatesQuery req, CancellationToken ct)
    {
        var corporationId = _tenant.RequireCorporationId();

        var query = _db.ConsentTemplates
            .AsNoTracking()
            .Where(t => t.CorporationId == corporationId);

        if (req.ConsentTypeId.HasValue)
            query = query.Where(t => t.ConsentTypeId == req.ConsentTypeId);

        if (req.IsCurrent.HasValue)
            query = query.Where(t => t.IsCurrent == req.IsCurrent.Value);

        if (req.IsMandatory.HasValue)
            query = query.Where(t => t.IsMandatory == req.IsMandatory.Value);

        var total = await query.CountAsync(ct);

        var items = await query
            .OrderByDescending(t => t.CreatedAt)
            .Skip((req.Page - 1) * req.PageSize)
            .Take(req.PageSize)
            .Select(t => new
            {
                t.Id, t.CorporationId, t.Code, t.ConsentTypeId,
                Title = t.Translations.OrderBy(x => x.Locale == "tr" ? 0 : 1).ThenBy(x => x.Locale).Select(x => x.Title).FirstOrDefault(),
                t.Version, t.IsCurrent, t.IsMandatory, t.EffectiveFrom, t.CreatedAt, t.UpdatedAt
            })
            .ToListAsync(ct);

        var typeIds = items.Where(t => t.ConsentTypeId.HasValue)
            .Select(t => t.ConsentTypeId!.Value).Distinct().ToList();

        var typeCodes = typeIds.Count > 0
            ? await _db.RefValues.AsNoTracking()
                .Where(r => typeIds.Contains(r.Id))
                .Select(r => new { r.Id, r.Code })
                .ToDictionaryAsync(r => r.Id, r => r.Code, ct)
            : new Dictionary<Guid, string>();

        var results = items.Select(t => new ConsentTemplateListItemDto(
            t.Id, t.CorporationId, t.Code, t.Title,
            t.ConsentTypeId, t.ConsentTypeId.HasValue ? typeCodes.GetValueOrDefault(t.ConsentTypeId.Value) : null,
            t.Version, t.IsCurrent, t.IsMandatory, t.EffectiveFrom, t.CreatedAt, t.UpdatedAt)).ToList();

        return PaginatedResult<ConsentTemplateListItemDto>.Create(results, total, req.Page, req.PageSize);
    }
}

// ── GetConsentTemplateQuery ───────────────────────────────────────────────────

public record GetConsentTemplateQuery(Guid Id) : IRequest<ConsentTemplateDto>;

public sealed class GetConsentTemplateQueryHandler
    : IRequestHandler<GetConsentTemplateQuery, ConsentTemplateDto>
{
    private readonly IAppDbContext _db;

    public GetConsentTemplateQueryHandler(IAppDbContext db) => _db = db;

    public async Task<ConsentTemplateDto> Handle(GetConsentTemplateQuery req, CancellationToken ct)
    {
        var t = await _db.ConsentTemplates
            .Include(x => x.Translations)
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == req.Id, ct)
            ?? throw new NotFoundException(MsgKeys.Error.NotFound, new EnumValue("Entity", "ConsentTemplate"));

        string? typeCode = null;
        if (t.ConsentTypeId.HasValue)
            typeCode = await _db.RefValues.AsNoTracking()
                .Where(r => r.Id == t.ConsentTypeId.Value)
                .Select(r => r.Code)
                .FirstOrDefaultAsync(ct);

        return new ConsentTemplateDto(
            t.Id, t.CorporationId, t.Code,
            t.ConsentTypeId, typeCode,
            t.Version, t.IsCurrent, t.IsMandatory, t.EffectiveFrom,
            t.Translations.Select(x => new ConsentTemplateTranslationDto(x.Locale, x.Title, x.Body)).ToList(),
            t.CreatedAt, t.UpdatedAt, t.RowVersion);
    }
}

// ── GetConsentTemplateVersionsQuery ──────────────────────────────────────────

public record GetConsentTemplateVersionsQuery(
    string Code) : IRequest<IReadOnlyList<ConsentTemplateListItemDto>>;

public sealed class GetConsentTemplateVersionsQueryHandler
    : IRequestHandler<GetConsentTemplateVersionsQuery, IReadOnlyList<ConsentTemplateListItemDto>>
{
    private readonly IAppDbContext _db;
    private readonly ITenantContext _tenant;

    public GetConsentTemplateVersionsQueryHandler(IAppDbContext db, ITenantContext tenant)
    {
        _db = db;
        _tenant = tenant;
    }

    public async Task<IReadOnlyList<ConsentTemplateListItemDto>> Handle(
        GetConsentTemplateVersionsQuery req, CancellationToken ct)
    {
        var corporationId = _tenant.RequireCorporationId();

        var items = await _db.ConsentTemplates
            .AsNoTracking()
            .IgnoreQueryFilters()
            .Where(t => t.CorporationId == corporationId
                     && t.Code == req.Code.ToLowerInvariant())
            .OrderByDescending(t => t.Version)
            .Select(t => new
            {
                t.Id, t.CorporationId, t.Code, t.ConsentTypeId,
                Title = t.Translations.OrderBy(x => x.Locale == "tr" ? 0 : 1).ThenBy(x => x.Locale).Select(x => x.Title).FirstOrDefault(),
                t.Version, t.IsCurrent, t.IsMandatory, t.EffectiveFrom, t.CreatedAt, t.UpdatedAt
            })
            .ToListAsync(ct);

        var typeIds = items.Where(t => t.ConsentTypeId.HasValue)
            .Select(t => t.ConsentTypeId!.Value).Distinct().ToList();

        var typeCodes = typeIds.Count > 0
            ? await _db.RefValues.AsNoTracking()
                .Where(r => typeIds.Contains(r.Id))
                .Select(r => new { r.Id, r.Code })
                .ToDictionaryAsync(r => r.Id, r => r.Code, ct)
            : new Dictionary<Guid, string>();

        return items.Select(t => new ConsentTemplateListItemDto(
            t.Id, t.CorporationId, t.Code, t.Title,
            t.ConsentTypeId, t.ConsentTypeId.HasValue ? typeCodes.GetValueOrDefault(t.ConsentTypeId.Value) : null,
            t.Version, t.IsCurrent, t.IsMandatory, t.EffectiveFrom, t.CreatedAt, t.UpdatedAt)).ToList();
    }
}
