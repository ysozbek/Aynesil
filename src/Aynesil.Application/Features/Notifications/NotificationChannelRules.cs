using Aynesil.Application.Common.Interfaces;
using Aynesil.Domain.Modules.Core.Entities;

namespace Aynesil.Application.Features.Notifications;

/// <summary>
/// Bildirim kanalı kuralları: kullanıcı tercihi (<c>core.notification_preference</c>) ve uygulama içi görünürlük.
/// </summary>
public static class NotificationChannelRules
{
    public const string ChannelRefType = "notification_channel";
    public const string InAppChannelCode = "in_app";

    /// <summary>
    /// Kullanıcının bu konu (<paramref name="categoryId"/>) ve kanal için bildirim almak isteyip istemediği.
    /// En özel kayıt kazanır: konu+kanal → yalnız konu (kanal boş) → yalnız kanal (konu boş) → ikisi de boş.
    /// Hiç kayıt yoksa açıktır (<c>is_enabled</c> varsayılanı true).
    /// </summary>
    public static bool IsEnabled(IReadOnlyCollection<NotificationPreference> prefs, Guid? categoryId, Guid? channelId)
    {
        NotificationPreference? Find(Guid? cat, Guid? ch) =>
            prefs.FirstOrDefault(p => p.CategoryId == cat && p.ChannelId == ch);

        var match = Find(categoryId, channelId)
                    ?? Find(categoryId, null)
                    ?? Find(null, channelId)
                    ?? Find(null, null);
        return match?.IsEnabled ?? true;
    }

    /// <summary>Uygulama içi kanalın referans değer kimlikleri (global ve varsa kurum değeri).</summary>
    public static IQueryable<Guid> InAppChannelIds(IAppDbContext db) =>
        from v in db.RefValues
        join t in db.RefTypes on v.RefTypeId equals t.Id
        where t.Code == ChannelRefType && v.Code == InAppChannelCode
        select v.Id;

    /// <summary>
    /// Gelen kutusunda (ve portalda) görünen bildirimler: iptal edilmemiş ve uygulama içi teslimatı olan.
    /// Teslimat kaydı hiç olmayan ya da kanalı boş teslimatlı eski kayıtlar uygulama içi sayılır.
    /// Kullanıcı uygulama içi kanalı kapattıysa <see cref="Commands.SendNotificationCommandHandler"/> o teslimatı
    /// oluşturmaz; bildirim yalnızca diğer kanallardan gider ve burada görünmez.
    /// </summary>
    public static IQueryable<AppNotification> VisibleInInbox(this IQueryable<AppNotification> query, IAppDbContext db)
    {
        var inApp = InAppChannelIds(db);
        return query.Where(n => n.Status != "cancelled"
            && (!n.Deliveries.Any()
                || n.Deliveries.Any(d => d.ChannelId == null || inApp.Contains(d.ChannelId.Value))));
    }
}
