using Aynesil.Application.Common.Exceptions;
using Aynesil.Domain.Common;
using Aynesil.Application.Common.Interfaces;
using Aynesil.Application.Features.Legal.Dtos;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Aynesil.Application.Features.Legal.Queries;

// ── GetStudentConsentsQuery ───────────────────────────────────────────────────

public record GetStudentConsentsQuery(
    Guid? StudentId = null,
    Guid? ConsentTypeId = null,
    string? State = null,
    bool IncludeExpired = false,
    int Page = 1,
    int PageSize = 20) : IRequest<PaginatedResult<StudentConsentListItemDto>>;

public sealed class GetStudentConsentsQueryHandler
    : IRequestHandler<GetStudentConsentsQuery, PaginatedResult<StudentConsentListItemDto>>
{
    private readonly IAppDbContext _db;
    private readonly ITenantContext _tenant;

    public GetStudentConsentsQueryHandler(IAppDbContext db, ITenantContext tenant)
    {
        _db = db;
        _tenant = tenant;
    }

    public async Task<PaginatedResult<StudentConsentListItemDto>> Handle(
        GetStudentConsentsQuery req, CancellationToken ct)
    {
        var corporationId = _tenant.RequireCorporationId();

        // Base query — optionally include expired via IgnoreQueryFilters.
        var baseQuery = req.IncludeExpired
            ? _db.StudentConsents.AsNoTracking().IgnoreQueryFilters()
              .Where(c => c.CorporationId == corporationId)
            : _db.StudentConsents.AsNoTracking()
              .Where(c => c.CorporationId == corporationId);

        if (req.StudentId.HasValue)      baseQuery = baseQuery.Where(c => c.StudentId == req.StudentId);
        if (req.ConsentTypeId.HasValue)  baseQuery = baseQuery.Where(c => c.ConsentTypeId == req.ConsentTypeId);
        if (!string.IsNullOrEmpty(req.State)) baseQuery = baseQuery.Where(c => c.State == req.State);

        var total = await baseQuery.CountAsync(ct);

        var items = await baseQuery
            .OrderByDescending(c => c.GrantedAt)
            .Skip((req.Page - 1) * req.PageSize)
            .Take(req.PageSize)
            .ToListAsync(ct);

        var studentIds = items.Select(c => c.StudentId).Distinct().ToList();
        var typeIds    = items.Where(c => c.ConsentTypeId.HasValue)
            .Select(c => c.ConsentTypeId!.Value).Distinct().ToList();
        var studentNames = studentIds.Count > 0
            ? await _db.Students.AsNoTracking()
                .Where(s => studentIds.Contains(s.Id))
                .Select(s => new { s.Id, Name = s.FirstName + " " + s.LastName })
                .ToDictionaryAsync(s => s.Id, s => s.Name, ct)
            : new Dictionary<Guid, string>();

        var typeCodes = typeIds.Count > 0
            ? await _db.RefValues.AsNoTracking()
                .Where(r => typeIds.Contains(r.Id))
                .Select(r => new { r.Id, r.Code })
                .ToDictionaryAsync(r => r.Id, r => r.Code, ct)
            : new Dictionary<Guid, string>();

        var templateNames = await LegalTemplateNames.ConsentAsync(_db, items.Select(c => c.TemplateId), ct);

        var results = items.Select(c => new StudentConsentListItemDto(
            c.Id, c.CorporationId, c.StudentId,
            studentNames.GetValueOrDefault(c.StudentId),
            c.ConsentTypeId,
            c.ConsentTypeId.HasValue ? typeCodes.GetValueOrDefault(c.ConsentTypeId.Value) : null,
            c.TemplateId,
            templateNames.For(c.TemplateId).Code, templateNames.For(c.TemplateId).Title,
            c.TemplateVersion, c.GuardianId, c.State,
            c.GrantedAt, c.WithdrawnAt, c.ValidUntil,
            c.EvidenceFileId.HasValue, c.CreatedAt)).ToList();

        return PaginatedResult<StudentConsentListItemDto>.Create(results, total, req.Page, req.PageSize);
    }
}

// ── GetStudentConsentQuery ────────────────────────────────────────────────────

public record GetStudentConsentQuery(Guid Id) : IRequest<StudentConsentDto>;

public sealed class GetStudentConsentQueryHandler
    : IRequestHandler<GetStudentConsentQuery, StudentConsentDto>
{
    private readonly IAppDbContext _db;

    public GetStudentConsentQueryHandler(IAppDbContext db) => _db = db;

    public async Task<StudentConsentDto> Handle(GetStudentConsentQuery req, CancellationToken ct)
    {
        var c = await _db.StudentConsents.AsNoTracking()
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(x => x.Id == req.Id, ct)
            ?? throw new NotFoundException(MsgKeys.Error.NotFound, new EnumValue("Entity", "StudentConsent"));

        var studentName = await _db.Students.AsNoTracking()
            .Where(s => s.Id == c.StudentId)
            .Select(s => s.FirstName + " " + s.LastName)
            .FirstOrDefaultAsync(ct);

        string? typeCode = null;
        if (c.ConsentTypeId.HasValue)
            typeCode = await _db.RefValues.AsNoTracking()
                .Where(r => r.Id == c.ConsentTypeId.Value)
                .Select(r => r.Code)
                .FirstOrDefaultAsync(ct);

        var (templateCode, templateTitle) =
            (await LegalTemplateNames.ConsentAsync(_db, [c.TemplateId], ct)).For(c.TemplateId);

        return new StudentConsentDto(
            c.Id, c.CorporationId, c.StudentId, studentName,
            c.ConsentTypeId, typeCode,
            c.TemplateId, templateCode, templateTitle, c.TemplateVersion,
            c.GuardianId, c.State,
            c.GrantedAt, c.WithdrawnAt, c.ValidUntil, c.EvidenceFileId,
            c.CreatedAt, c.CreatedBy, c.UpdatedAt, c.RowVersion);
    }
}
