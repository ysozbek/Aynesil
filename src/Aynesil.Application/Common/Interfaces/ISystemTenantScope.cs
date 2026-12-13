namespace Aynesil.Application.Common.Interfaces;

/// <summary>
/// Kurum bağlamı, HTTP isteği dışında çalışan sistem işleri için (ör. Hangfire hatırlatma işi).
/// İş kendi DI kapsamını açar, <see cref="Enter"/> ile kurumu verir; o kapsamdaki <see cref="ITenantContext"/>
/// ve dolayısıyla RLS GUC'u bu kurumu kullanır. HTTP isteğinde hiçbir etkisi yoktur: istek varken kurum
/// yalnızca JWT'den okunur. Kullanıcı (app.current_user_id) ve izin (care_team_bypass) vermez.
/// </summary>
public interface ISystemTenantScope
{
    Guid? CorporationId { get; }

    /// <summary>Kapsamı bir kuruma bağlar. Kapsamın DbContext'i bağlantı açmadan önce çağrılmalıdır.</summary>
    void Enter(Guid corporationId);
}
