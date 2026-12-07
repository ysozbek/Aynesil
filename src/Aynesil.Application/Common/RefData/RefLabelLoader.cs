using Aynesil.Application.Common.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace Aynesil.Application.Common.RefData;

/// <summary>
/// Modüller arası paylaşılan ref_value etiket çözümleyici.
/// Aktif/pasif ayrımı yapmaz: pasifleştirilmiş değerler de geçmiş kayıtlarda çözülür.
/// </summary>
public static class RefLabelLoader
{
    /// <summary>
    /// ref_value adları: kullanıcı dili → 'tr' → herhangi bir çeviri → kod.
    /// Bulunamayan kimlik sözlükte yer almaz.
    /// </summary>
    public static async Task<Dictionary<Guid, string>> LoadAsync(
        IAppDbContext db, IReadOnlyCollection<Guid> ids, string? locale, CancellationToken ct)
    {
        if (ids.Count == 0) return new Dictionary<Guid, string>();

        var codes = await db.RefValues.AsNoTracking()
            .Where(v => ids.Contains(v.Id))
            .Select(v => new { v.Id, v.Code })
            .ToDictionaryAsync(v => v.Id, v => v.Code, ct);

        var translations = (await db.RefValueTranslations.AsNoTracking()
                .Where(t => ids.Contains(t.RefValueId))
                .Select(t => new { t.RefValueId, t.Locale, t.Label })
                .ToListAsync(ct))
            .GroupBy(t => t.RefValueId)
            .ToDictionary(
                g => g.Key,
                g => (g.FirstOrDefault(t => t.Locale == locale)
                      ?? g.FirstOrDefault(t => t.Locale == "tr")
                      ?? g.First()).Label);

        return codes.ToDictionary(c => c.Key, c => translations.GetValueOrDefault(c.Key) ?? c.Value);
    }

    /// <summary>
    /// Liste DTO'larındaki *Label alanlarını tek sorguda etiketler. Her alan için (kimlik okuyucu, etiket yazıcı)
    /// verilir; yazıcı genellikle <c>(x, l) => x with { CategoryLabel = l }</c> biçimindedir. Kimliği olmayan ya da
    /// çözülemeyen alan olduğu gibi kalır.
    /// </summary>
    public static async Task<List<T>> RelabelAsync<T>(
        IAppDbContext db, IEnumerable<T> items, string? locale, CancellationToken ct,
        params (Func<T, Guid?> Id, Func<T, string, T> Set)[] fields)
    {
        var list = items.ToList();
        var ids = list.SelectMany(i => fields.Select(f => f.Id(i)))
            .Where(x => x.HasValue).Select(x => x!.Value).Distinct().ToList();
        if (ids.Count == 0) return list;

        var labels = await LoadAsync(db, ids, locale, ct);
        return list.Select(i => fields.Aggregate(i, (acc, f) =>
            f.Id(acc) is Guid id && labels.TryGetValue(id, out var l) ? f.Set(acc, l) : acc)).ToList();
    }

    /// <summary>Tek bir ref_value'nun adı (aynı sıra: kullanıcı dili → 'tr' → herhangi → kod); bulunamazsa null.</summary>
    public static async Task<string?> LabelAsync(
        IAppDbContext db, Guid id, CancellationToken ct, string? locale = null)
        => (await LoadAsync(db, [id], locale, ct)).GetValueOrDefault(id);
}
