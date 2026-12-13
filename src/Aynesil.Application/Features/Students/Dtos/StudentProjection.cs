using Aynesil.Application.Common.RefData;
using Aynesil.Application.Common.Interfaces;
using Aynesil.Domain.Modules.Students.Entities;
using Microsoft.EntityFrameworkCore;

namespace Aynesil.Application.Features.Students.Dtos;

// ── Student DTOs ──────────────────────────────────────────────────────────────

public record StudentDto(
    Guid Id,
    Guid CorporationId,
    string? StudentNo,
    string FirstName,
    string LastName,
    string FullName,
    string? NationalId,
    DateOnly? BirthDate,
    string? Gender,
    Guid? PrimaryCampusId,
    string? PrimaryCampusName,
    Guid? StatusId,
    string? StatusLabel,
    Guid? LeadId,
    Guid? PhotoFileId,
    string? Notes,
    int RowVersion,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    IReadOnlyList<StudentGuardianDto> Guardians,
    IReadOnlyList<EmergencyContactDto> EmergencyContacts,
    IReadOnlyList<StudentCampusDto> Campuses,
    IReadOnlyList<DiagnosisDto> Diagnoses,
    IReadOnlyList<DevelopmentalProfileDto> DevelopmentalProfiles);

public record StudentListItemDto(
    Guid Id,
    string? StudentNo,
    string FirstName,
    string LastName,
    string FullName,
    DateOnly? BirthDate,
    string? Gender,
    Guid? PrimaryCampusId,
    string? PrimaryCampusName,
    Guid? StatusId,
    string? StatusLabel,
    DateTimeOffset CreatedAt);

public record StudentSummaryDto(
    Guid Id,
    string? StudentNo,
    string FirstName,
    string LastName,
    string FullName,
    DateOnly? BirthDate,
    Guid? PhotoFileId,
    Guid? StatusId,
    string? StatusLabel,
    string? PrimaryCampusName);

// ── Guardian DTOs ─────────────────────────────────────────────────────────────

public record GuardianDto(
    Guid Id,
    Guid CorporationId,
    Guid? UserId,
    string FirstName,
    string LastName,
    string FullName,
    string? NationalId,
    string? Email,
    string? Phone,
    string? Occupation,
    string? AddressLine,
    bool HasPortalAccount,
    int RowVersion,
    DateTimeOffset CreatedAt,
    IReadOnlyList<StudentGuardianDto> Students);

public record GuardianListItemDto(
    Guid Id,
    string FirstName,
    string LastName,
    string FullName,
    string? Email,
    string? Phone,
    bool HasPortalAccount,
    int LinkedStudentCount);

/// <summary>
/// A link between a student and a guardian, enriched with both sides so the DTO
/// can be used from either the student record (`StudentDto.Guardians`) — where the
/// consumer renders the guardian — or the guardian record (`GuardianDto.Students`),
/// where the consumer renders the student and needs the student id to call
/// `/api/guardians/{id}/students/{studentId}/portal-access`.
/// </summary>
public record StudentGuardianDto(
    Guid LinkId,
    Guid GuardianId,
    string GuardianFullName,
    string? GuardianEmail,
    string? GuardianPhone,
    Guid StudentId,
    string StudentFullName,
    Guid? RelationshipId,
    string? RelationshipLabel,
    bool IsPrimary,
    bool HasCustody,
    bool PortalAccess,
    bool FinancialResponsible);

// ── Emergency Contact DTOs ────────────────────────────────────────────────────

public record EmergencyContactDto(
    Guid Id,
    string FullName,
    string? Relationship,
    string Phone,
    int Priority);

// ── Campus DTOs ───────────────────────────────────────────────────────────────

public record StudentCampusDto(
    Guid Id,
    Guid CampusId,
    string? CampusName,
    bool IsPrimary,
    DateOnly ActiveFrom,
    DateOnly? ActiveTo,
    bool IsActive);

// ── Developmental Profile DTOs ────────────────────────────────────────────────

public record DevelopmentalProfileDto(
    Guid Id,
    Guid? DevelopmentAreaId,
    string? DevelopmentAreaLabel,
    string? Summary,
    string? Strengths,
    string? Needs,
    DateOnly? AssessedOn,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    int RowVersion);

// ── Diagnosis DTOs ────────────────────────────────────────────────────────────

public record DiagnosisDto(
    Guid Id,
    Guid StudentId,
    Guid? CategoryId,
    string? CategoryLabel,
    string? IcdCode,
    string? Description,
    DateOnly? DiagnosedOn,
    string? DiagnosedBy,
    Guid? SourceFileId,
    DateTimeOffset CreatedAt,
    int RowVersion);

// ── Report DTOs ───────────────────────────────────────────────────────────────

public record MedicalReportDto(
    Guid Id,
    Guid StudentId,
    string Title,
    DateOnly? ReportDate,
    string? Issuer,
    string? Summary,
    Guid? FileId,
    DateTimeOffset CreatedAt,
    int RowVersion);

public record DevelopmentReportDto(
    Guid Id,
    Guid StudentId,
    string? PeriodLabel,
    DateOnly? ReportDate,
    Guid? AuthoredBy,
    string? Content,
    Guid? FileId,
    DateTimeOffset CreatedAt,
    int RowVersion,
    bool IsFinalized = false,
    DateTimeOffset? FinalizedAt = null);

public record ExternalInstitutionReportDto(
    Guid Id,
    Guid StudentId,
    string InstitutionName,
    Guid? InstitutionTypeId,
    string? InstitutionTypeLabel,
    DateOnly? ReportDate,
    string? Summary,
    Guid? FileId,
    DateTimeOffset CreatedAt,
    int RowVersion);

// ── Case Note DTOs ────────────────────────────────────────────────────────────

public record CaseNoteDto(
    Guid Id,
    Guid StudentId,
    string? NoteType,
    string Body,
    bool IsConfidential,
    Guid? AuthoredBy,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    int RowVersion);

// ── Portal Access DTOs ────────────────────────────────────────────────────────

public record GuardianPortalAccessDto(
    Guid Id,
    Guid GuardianId,
    Guid StudentId,
    bool CanViewSessions,
    bool CanViewAttendance,
    bool CanViewReports,
    bool CanViewPlan,
    bool CanViewFinance,
    bool CanViewCamera,
    DateTimeOffset GrantedAt,
    DateTimeOffset? RevokedAt,
    bool IsActive);

// ── Status History DTO ────────────────────────────────────────────────────────

public record StudentStatusHistoryDto(
    Guid Id,
    Guid StatusId,
    string? StatusLabel,
    string? Reason,
    DateTimeOffset ChangedAt,
    Guid? ChangedBy);

// ── Portal My Students DTO ────────────────────────────────────────────────────

public record PortalStudentDto(
    Guid StudentId,
    string FirstName,
    string LastName,
    string FullName,
    DateOnly? BirthDate,
    Guid? PhotoFileId,
    string? PrimaryCampusName,
    bool CanViewSessions,
    bool CanViewAttendance,
    bool CanViewReports,
    bool CanViewPlan,
    bool CanViewFinance,
    bool CanViewCamera);

// ── Projection Helper ─────────────────────────────────────────────────────────

internal static class StudentProjection
{
    // ── Student ───────────────────────────────────────────────────────────────

    public static async Task<StudentDto?> LoadStudentAsync(
        IAppDbContext db, Guid studentId, CancellationToken ct, string? locale = null)
    {
        var student = await db.Students
            .AsNoTracking()
            .Include(s => s.Guardians)
            .Include(s => s.EmergencyContacts)
            .Include(s => s.Campuses)
            .Include(s => s.Diagnoses)
            .Include(s => s.DevelopmentalProfiles)
            .FirstOrDefaultAsync(s => s.Id == studentId, ct);

        if (student is null) return null;

        var campusName = student.PrimaryCampusId.HasValue
            ? await db.Campuses
                .AsNoTracking()
                .Where(c => c.Id == student.PrimaryCampusId.Value)
                .Select(c => c.Name)
                .FirstOrDefaultAsync(ct)
            : null;

        var statusLabel = student.StatusId.HasValue
            ? (await RefLabelLoader.LoadAsync(db, [student.StatusId.Value], locale, ct))
                .GetValueOrDefault(student.StatusId.Value)
            : null;

        var guardianDtos = await BuildGuardianLinkDtosAsync(db, student.Guardians, ct, locale);
        var campusDtos = await ToStudentCampusDtosAsync(db, student.Campuses, ct);

        return new StudentDto(
            student.Id, student.CorporationId, student.StudentNo,
            student.FirstName, student.LastName,
            $"{student.FirstName} {student.LastName}",
            student.NationalId, student.BirthDate, student.Gender,
            student.PrimaryCampusId, campusName,
            student.StatusId, statusLabel,
            student.LeadId, student.PhotoFileId, student.Notes,
            student.RowVersion, student.CreatedAt, student.UpdatedAt,
            guardianDtos,
            student.EmergencyContacts.Select(ToEmergencyContactDto).ToList(),
            campusDtos,
            student.Diagnoses.Select(ToDiagnosisDto).ToList(),
            student.DevelopmentalProfiles.Select(ToDevelopmentalProfileDto).ToList());
    }

    // ── Guardian ──────────────────────────────────────────────────────────────

    public static async Task<GuardianDto?> LoadGuardianAsync(
        IAppDbContext db, Guid guardianId, CancellationToken ct, string? locale = null)
    {
        var guardian = await db.Guardians
            .AsNoTracking()
            .Include(g => g.Students)
            .FirstOrDefaultAsync(g => g.Id == guardianId, ct);

        if (guardian is null) return null;

        var studentLinks = await BuildGuardianStudentLinkDtosAsync(db, guardian.Students, ct, locale);

        return new GuardianDto(
            guardian.Id, guardian.CorporationId, guardian.UserId,
            guardian.FirstName, guardian.LastName,
            $"{guardian.FirstName} {guardian.LastName}",
            guardian.NationalId, guardian.Email, guardian.Phone,
            guardian.Occupation, guardian.AddressLine,
            guardian.UserId.HasValue,
            guardian.RowVersion, guardian.CreatedAt,
            studentLinks);
    }

    // ── Link helpers ──────────────────────────────────────────────────────────

    private static async Task<IReadOnlyList<StudentGuardianDto>> BuildGuardianLinkDtosAsync(
        IAppDbContext db, IEnumerable<StudentGuardian> links, CancellationToken ct, string? locale = null)
    {
        var linkList = links.ToList();
        var relLabels = await RefLabelLoader.LoadAsync(db,
            linkList.Where(l => l.RelationshipId.HasValue).Select(l => l.RelationshipId!.Value).Distinct().ToList(),
            locale, ct);
        var result = new List<StudentGuardianDto>();
        foreach (var link in linkList)
        {
            var guardian = await db.Guardians.AsNoTracking()
                .FirstOrDefaultAsync(g => g.Id == link.GuardianId, ct);
            if (guardian is null) continue;

            var student = await db.Students.AsNoTracking()
                .FirstOrDefaultAsync(s => s.Id == link.StudentId, ct);

            var relLabel = link.RelationshipId.HasValue ? relLabels.GetValueOrDefault(link.RelationshipId.Value) : null;

            result.Add(new StudentGuardianDto(
                link.Id, link.GuardianId,
                $"{guardian.FirstName} {guardian.LastName}",
                guardian.Email, guardian.Phone,
                link.StudentId,
                student is not null ? $"{student.FirstName} {student.LastName}" : string.Empty,
                link.RelationshipId, relLabel,
                link.IsPrimary, link.HasCustody,
                link.PortalAccess, link.FinancialResponsible));
        }
        return result;
    }

    private static async Task<IReadOnlyList<StudentGuardianDto>> BuildGuardianStudentLinkDtosAsync(
        IAppDbContext db, IEnumerable<StudentGuardian> links, CancellationToken ct, string? locale = null)
    {
        var linkList = links.ToList();
        var relLabels = await RefLabelLoader.LoadAsync(db,
            linkList.Where(l => l.RelationshipId.HasValue).Select(l => l.RelationshipId!.Value).Distinct().ToList(),
            locale, ct);
        var result = new List<StudentGuardianDto>();
        foreach (var link in linkList)
        {
            var guardian = await db.Guardians.AsNoTracking()
                .FirstOrDefaultAsync(g => g.Id == link.GuardianId, ct);
            if (guardian is null) continue;

            var student = await db.Students.AsNoTracking()
                .FirstOrDefaultAsync(s => s.Id == link.StudentId, ct);

            var relLabel = link.RelationshipId.HasValue ? relLabels.GetValueOrDefault(link.RelationshipId.Value) : null;

            result.Add(new StudentGuardianDto(
                link.Id, link.GuardianId,
                $"{guardian.FirstName} {guardian.LastName}",
                guardian.Email, guardian.Phone,
                link.StudentId,
                student is not null ? $"{student.FirstName} {student.LastName}" : string.Empty,
                link.RelationshipId, relLabel,
                link.IsPrimary, link.HasCustody,
                link.PortalAccess, link.FinancialResponsible));
        }
        return result;
    }

    // ── Static DTO mappers ────────────────────────────────────────────────────

    public static StudentGuardianDto ToStudentGuardianDto(
        StudentGuardian link, Guardian? guardian, Student? student = null)
        => new(link.Id, link.GuardianId,
            guardian is not null ? $"{guardian.FirstName} {guardian.LastName}" : string.Empty,
            guardian?.Email, guardian?.Phone,
            link.StudentId,
            student is not null ? $"{student.FirstName} {student.LastName}" : string.Empty,
            link.RelationshipId, null,
            link.IsPrimary, link.HasCustody, link.PortalAccess, link.FinancialResponsible);

    public static EmergencyContactDto ToEmergencyContactDto(EmergencyContact ec)
        => new(ec.Id, ec.FullName, ec.Relationship, ec.Phone, ec.Priority);

    public static StudentCampusDto ToStudentCampusDto(StudentCampus sc, string? campusName = null)
        => new(sc.Id, sc.CampusId, campusName, sc.IsPrimary, sc.ActiveFrom, sc.ActiveTo, sc.IsActive);

    /// <summary>Kampüs kayıtlarını kampüs adlarıyla birlikte (tek sorguda) DTO'ya çevirir.</summary>
    public static async Task<List<StudentCampusDto>> ToStudentCampusDtosAsync(
        IAppDbContext db, IEnumerable<StudentCampus> enrollments, CancellationToken ct)
    {
        var list = enrollments.ToList();
        var ids = list.Select(sc => sc.CampusId).Distinct().ToList();
        var names = ids.Count == 0
            ? new Dictionary<Guid, string>()
            : await db.Campuses
                .AsNoTracking()
                .Where(c => ids.Contains(c.Id))
                .ToDictionaryAsync(c => c.Id, c => c.Name, ct);
        return list.Select(sc => ToStudentCampusDto(sc, names.GetValueOrDefault(sc.CampusId))).ToList();
    }

    public static async Task<StudentCampusDto> ToStudentCampusDtoAsync(
        IAppDbContext db, StudentCampus sc, CancellationToken ct)
        => (await ToStudentCampusDtosAsync(db, [sc], ct))[0];

    public static DevelopmentalProfileDto ToDevelopmentalProfileDto(DevelopmentalProfile p)
        => new(p.Id, p.DevelopmentAreaId, null, p.Summary, p.Strengths, p.Needs,
            p.AssessedOn, p.CreatedAt, p.UpdatedAt, p.RowVersion);

    public static DiagnosisDto ToDiagnosisDto(Diagnosis d)
        => new(d.Id, d.StudentId, d.CategoryId, null, d.IcdCode, d.Description,
            d.DiagnosedOn, d.DiagnosedBy, d.SourceFileId, d.CreatedAt, d.RowVersion);

    public static MedicalReportDto ToMedicalReportDto(MedicalReport r)
        => new(r.Id, r.StudentId, r.Title, r.ReportDate, r.Issuer, r.Summary,
            r.FileId, r.CreatedAt, r.RowVersion);

    public static DevelopmentReportDto ToDevelopmentReportDto(DevelopmentReport r)
        => new(r.Id, r.StudentId, r.PeriodLabel, r.ReportDate, r.AuthoredBy,
            r.Content, r.FileId, r.CreatedAt, r.RowVersion, r.IsFinalized, r.FinalizedAt);

    public static ExternalInstitutionReportDto ToExternalInstitutionReportDto(ExternalInstitutionReport r)
        => new(r.Id, r.StudentId, r.InstitutionName, r.InstitutionTypeId, null,
            r.ReportDate, r.Summary, r.FileId, r.CreatedAt, r.RowVersion);

    public static CaseNoteDto ToCaseNoteDto(CaseNote n)
        => new(n.Id, n.StudentId, n.NoteType, n.Body, n.IsConfidential,
            n.AuthoredBy, n.CreatedAt, n.UpdatedAt, n.RowVersion);

    public static GuardianPortalAccessDto ToPortalAccessDto(GuardianPortalAccess a)
        => new(a.Id, a.GuardianId, a.StudentId,
            a.CanViewSessions, a.CanViewAttendance, a.CanViewReports,
            a.CanViewPlan, a.CanViewFinance, a.CanViewCamera,
            a.GrantedAt, a.RevokedAt, a.IsActive);
}
