using Aynesil.Application.Common.Interfaces;
using Aynesil.Domain.Modules.Assessment.Entities;
using Microsoft.EntityFrameworkCore;

namespace Aynesil.Application.Features.Assessment.Dtos;

/// <summary>
/// Reusable LINQ projection helpers for the Assessment feature.
/// Template detail is fetched via Include/ThenInclude (one round-trip).
/// List queries use raw-projection selects to avoid loading child collections.
/// Session detail is fetched via Include/ThenInclude with responses + items.
/// </summary>
internal static class AssessmentProjection
{
    // ── Template ──────────────────────────────────────────────────────────────

    /// <summary>
    /// Loads full template detail: sections, items, translations, type/category codes.
    /// Returns null when not found.
    /// </summary>
    internal static async Task<AssessmentTemplateDto?> LoadTemplateAsync(
        IAppDbContext db, Guid templateId, CancellationToken ct)
    {
        var template = await db.AssessmentTemplates
            .Include(t => t.Translations)
            .Include(t => t.Sections.OrderBy(s => s.SortOrder))
                .ThenInclude(s => s.Items.OrderBy(i => i.SortOrder))
            .FirstOrDefaultAsync(t => t.Id == templateId, ct);

        if (template is null) return null;

        var typeCode = template.TypeId.HasValue
            ? await db.RefValues.Where(r => r.Id == template.TypeId).Select(r => r.Code).FirstOrDefaultAsync(ct)
            : null;

        var categoryCode = template.CategoryId.HasValue
            ? await db.RefValues.Where(r => r.Id == template.CategoryId).Select(r => r.Code).FirstOrDefaultAsync(ct)
            : null;

        var devAreaIds = template.Sections
            .Where(s => s.DevelopmentAreaId.HasValue)
            .Select(s => s.DevelopmentAreaId!.Value)
            .Distinct()
            .ToList();

        var devAreaCodes = devAreaIds.Count > 0
            ? await db.RefValues
                .Where(r => devAreaIds.Contains(r.Id))
                .Select(r => new { r.Id, r.Code })
                .ToListAsync(ct)
            : [];

        var devAreaMap = devAreaCodes.ToDictionary(x => x.Id, x => x.Code);

        return ToTemplateDto(template, typeCode, categoryCode, devAreaMap);
    }

    /// <summary>
    /// Projects a pre-filtered template query into list DTOs.
    /// Callers must apply Where/OrderBy on the entity queryable before projecting —
    /// filtering after this Select cannot be translated by EF (nested Count + joins).
    /// </summary>
    internal static IQueryable<AssessmentTemplateListItemDto> ProjectTemplateList(
        IAppDbContext db, IQueryable<AssessmentTemplate> templates)
        => from t in templates
           join typ in db.RefValues on t.TypeId     equals typ.Id into typG from typ in typG.DefaultIfEmpty()
           join cat in db.RefValues on t.CategoryId equals cat.Id into catG from cat in catG.DefaultIfEmpty()
           select new AssessmentTemplateListItemDto(
               t.Id, t.CorporationId,
               t.Code, t.Name,
               t.TypeId, typ == null ? null : typ.Code,
               t.CategoryId, cat == null ? null : cat.Code,
               t.ScoringModel, t.Version, t.IsActive,
               t.Sections.Count(),
               t.CreatedAt);

    // ── Session ───────────────────────────────────────────────────────────────

    /// <summary>
    /// Loads full session detail: responses + item codes, template name, campus name.
    /// Returns null when not found.
    /// </summary>
    internal static async Task<AssessmentSessionDto?> LoadSessionAsync(
        IAppDbContext db, Guid sessionId, CancellationToken ct)
    {
        var session = await db.AssessmentSessions
            .Include(s => s.Responses)
                .ThenInclude(r => r.Item)
            .FirstOrDefaultAsync(s => s.Id == sessionId, ct);

        if (session is null) return null;

        var templateName = await db.AssessmentTemplates
            .Where(t => t.Id == session.TemplateId)
            .Select(t => t.Name)
            .FirstOrDefaultAsync(ct);

        var campusName = session.CampusId.HasValue
            ? await db.Campuses.Where(c => c.Id == session.CampusId).Select(c => c.Name).FirstOrDefaultAsync(ct)
            : null;

        var subjectName = session.StudentId.HasValue
            ? await db.Students.Where(x => x.Id == session.StudentId)
                .Select(x => x.FirstName + " " + x.LastName).FirstOrDefaultAsync(ct)
            : session.LeadId.HasValue
                ? await db.Leads.Where(x => x.Id == session.LeadId)
                    .Select(x => x.ChildName ?? x.ContactName).FirstOrDefaultAsync(ct)
                : null;

        var assessorName = session.AssessorId.HasValue
            ? await db.Educators.Where(e => e.Id == session.AssessorId)
                .Select(e => e.FirstName + " " + e.LastName).FirstOrDefaultAsync(ct)
            : null;

        return ToSessionDto(session, templateName, campusName, subjectName, assessorName);
    }

    /// <summary>
    /// Projects a pre-filtered session query into list DTOs.
    /// Callers must apply Where/OrderBy on the entity queryable before projecting.
    /// </summary>
    internal static IQueryable<AssessmentSessionListItemDto> ProjectSessionList(
        IAppDbContext db, IQueryable<AssessmentSession> sessions)
        => from s in sessions
           join t    in db.AssessmentTemplates on s.TemplateId equals t.Id  into tG   from t    in tG.DefaultIfEmpty()
           join camp in db.Campuses            on s.CampusId   equals camp.Id into campG from camp in campG.DefaultIfEmpty()
           join st   in db.Students            on s.StudentId  equals st.Id   into stG   from st   in stG.DefaultIfEmpty()
           join ld   in db.Leads               on s.LeadId     equals ld.Id   into ldG   from ld   in ldG.DefaultIfEmpty()
           join ed   in db.Educators           on s.AssessorId equals ed.Id   into edG   from ed   in edG.DefaultIfEmpty()
           select new AssessmentSessionListItemDto(
               s.Id, s.CorporationId,
               s.TemplateId, t == null ? null : t.Name, s.TemplateVersion,
               s.LeadId, s.StudentId,
               st != null ? st.FirstName + " " + st.LastName : ld != null ? (ld.ChildName ?? ld.ContactName) : null,
               s.CampusId, camp == null ? null : camp.Name,
               s.AssessorId, ed == null ? null : ed.FirstName + " " + ed.LastName,
               s.ScheduledAt,
               s.Status, s.TotalScore,
               s.CreatedAt);

    // ── Report ────────────────────────────────────────────────────────────────

    internal static AssessmentReportDto ToReportDto(AssessmentReport r)
        => new(r.Id, r.CorporationId, r.AssessmentSessionId,
               r.Summary, r.Findings, r.FileId,
               r.FinalizedAt, r.FinalizedBy, r.IsFinalized,
               r.CreatedAt, r.UpdatedAt, r.RowVersion);

    // ── Recommendation ────────────────────────────────────────────────────────

    internal static ProgramRecommendationDto ToRecommendationDto(ProgramRecommendation r)
        => new(r.Id, r.CorporationId,
               r.AssessmentSessionId, r.LeadId, r.StudentId,
               r.RecommendedProgramId, r.RecommendedIntensity,
               r.Rationale, r.RecommendedBy,
               r.CreatedAt, r.UpdatedAt, r.RowVersion);

    // ── Private mappers ───────────────────────────────────────────────────────

    private static AssessmentTemplateDto ToTemplateDto(
        AssessmentTemplate t,
        string? typeCode,
        string? categoryCode,
        Dictionary<Guid, string> devAreaMap)
        => new(
            t.Id, t.CorporationId,
            t.Code, t.Name,
            t.TypeId, typeCode,
            t.CategoryId, categoryCode,
            t.ScoringModel, t.Version, t.IsActive,
            t.Translations.Select(tr => new AssessmentTranslationDto(tr.Locale, tr.Name, tr.Description))
                          .ToList().AsReadOnly(),
            t.Sections.OrderBy(s => s.SortOrder)
                      .Select(s => ToSectionDto(s, devAreaMap))
                      .ToList().AsReadOnly(),
            t.CreatedAt, t.UpdatedAt, t.RowVersion);

    private static AssessmentSectionDto ToSectionDto(
        AssessmentSection s, Dictionary<Guid, string> devAreaMap)
        => new(s.Id, s.TemplateId, s.Code, s.SortOrder,
               s.DevelopmentAreaId,
               s.DevelopmentAreaId.HasValue && devAreaMap.TryGetValue(s.DevelopmentAreaId.Value, out var code) ? code : null,
               s.Items.OrderBy(i => i.SortOrder).Select(ToItemDto).ToList().AsReadOnly());

    private static AssessmentItemDto ToItemDto(AssessmentItem i)
        => new(i.Id, i.SectionId, i.Code, i.Prompt,
               i.ResponseType, i.Choices, i.Weight, i.SortOrder);

    private static AssessmentSessionDto ToSessionDto(
        AssessmentSession s, string? templateName, string? campusName, string? subjectName, string? assessorName)
        => new(s.Id, s.CorporationId,
               s.TemplateId, templateName, s.TemplateVersion,
               s.LeadId, s.StudentId, subjectName,
               s.CampusId, campusName,
               s.AssessorId, assessorName, s.ScheduledAt, s.PerformedAt,
               s.Status, s.TotalScore,
               s.Responses.Select(ToResponseDto).ToList().AsReadOnly(),
               s.CreatedAt, s.UpdatedAt, s.RowVersion);

    internal static AssessmentResponseDto ToResponseDto(AssessmentResponse r)
        => new(r.Id, r.AssessmentSessionId, r.ItemId,
               r.Item?.Code,
               r.NumericValue, r.TextValue, r.ChoiceValue, r.Note);
}
