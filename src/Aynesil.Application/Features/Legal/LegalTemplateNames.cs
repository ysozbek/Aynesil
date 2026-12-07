using Aynesil.Application.Common.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace Aynesil.Application.Features.Legal;

/// <summary>
/// Sözleşme/onam kayıtlarında gösterilen şablon adı: kod (teknik anahtar) ve başlık
/// (tr çevirisi, yoksa ilk çeviri). Arşivlenmiş (silinmiş) sürümler de çözülür,
/// çünkü imzalı kayıtlar eski sürüme bağlı kalır.
/// </summary>
internal static class LegalTemplateNames
{
    public sealed record Name(string Code, string? Title);

    public static Task<Dictionary<Guid, Name>> ContractAsync(
        IAppDbContext db, IEnumerable<Guid?> templateIds, CancellationToken ct)
    {
        var ids = Distinct(templateIds);
        if (ids.Count == 0) return Task.FromResult(new Dictionary<Guid, Name>());

        return db.ContractTemplates.AsNoTracking()
            .IgnoreQueryFilters()
            .Where(t => ids.Contains(t.Id))
            .Select(t => new
            {
                t.Id,
                t.Code,
                Title = t.Translations
                    .OrderBy(x => x.Locale == "tr" ? 0 : 1).ThenBy(x => x.Locale)
                    .Select(x => x.Title).FirstOrDefault(),
            })
            .ToDictionaryAsync(t => t.Id, t => new Name(t.Code, t.Title), ct);
    }

    public static Task<Dictionary<Guid, Name>> ConsentAsync(
        IAppDbContext db, IEnumerable<Guid?> templateIds, CancellationToken ct)
    {
        var ids = Distinct(templateIds);
        if (ids.Count == 0) return Task.FromResult(new Dictionary<Guid, Name>());

        return db.ConsentTemplates.AsNoTracking()
            .IgnoreQueryFilters()
            .Where(t => ids.Contains(t.Id))
            .Select(t => new
            {
                t.Id,
                t.Code,
                Title = t.Translations
                    .OrderBy(x => x.Locale == "tr" ? 0 : 1).ThenBy(x => x.Locale)
                    .Select(x => x.Title).FirstOrDefault(),
            })
            .ToDictionaryAsync(t => t.Id, t => new Name(t.Code, t.Title), ct);
    }

    /// <summary>Kayıttaki şablon kimliğinin adı; şablon yoksa (null, null).</summary>
    public static (string? Code, string? Title) For(this Dictionary<Guid, Name> names, Guid? templateId) =>
        templateId.HasValue && names.TryGetValue(templateId.Value, out var n) ? (n.Code, n.Title) : (null, null);

    private static List<Guid> Distinct(IEnumerable<Guid?> ids) =>
        ids.Where(x => x.HasValue).Select(x => x!.Value).Distinct().ToList();
}
