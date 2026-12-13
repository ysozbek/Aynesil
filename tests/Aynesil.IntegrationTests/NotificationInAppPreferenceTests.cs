using System.Net;
using System.Security.Claims;
using System.Text.Json;
using Aynesil.Application.Features.Notifications.Commands;
using FluentAssertions;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

namespace Aynesil.IntegrationTests;

/// <summary>
/// Uygulama içi bildirim tercihi, gerçek PostgreSQL üzerinde: kullanıcı bir konuda uygulama içi kanalı kapatınca
/// <see cref="SendNotificationCommand"/> bildirimi 'cancelled' kaydeder, teslimat açmaz; gelen kutusu ve okunmamış
/// sayısı onu göstermez. Diğer konudaki bildirim uygulama içi teslimatla gelir.
/// </summary>
[Collection(MigratedDatabaseCollection.Name)]
[Trait("Category", "Integration")]
public sealed class NotificationInAppPreferenceTests : IDisposable
{
    private readonly TenantApiHarness _h;
    private readonly string _suffix = Guid.NewGuid().ToString("N")[..8];

    public NotificationInAppPreferenceTests(MigratedDatabaseFixture db) => _h = new TenantApiHarness(db);

    public void Dispose() => _h.Dispose();

    [Fact]
    public async Task Disabled_in_app_category_is_not_delivered_or_listed()
    {
        var username = $"admin-np-{_suffix}@example.test";
        var corp = await _h.NewTenantAsync($"np_{_suffix}", username);
        var token = TenantApiHarness.Token(await _h.LoginAsync(username, TenantApiHarness.AdminPassword));
        var userId = await _h.ScalarAsync<Guid>("select id from iam.user_account where username = @u", ("u", username));

        var sessions = await RefIdAsync(token, "NOTIFICATION_CATEGORY", "sessions");
        var finance = await RefIdAsync(token, "NOTIFICATION_CATEGORY", "finance");
        var inApp = await RefIdAsync(token, "NOTIFICATION_CHANNEL", "in_app");

        (await _h.SendAsync(HttpMethod.Put, "/api/notifications/preferences", token, new
        {
            preferences = new[]
            {
                new { categoryId = sessions, channelId = inApp, isEnabled = false },
                new { categoryId = finance, channelId = inApp, isEnabled = true },
            },
        })).Status.Should().BeOneOf(HttpStatusCode.OK, HttpStatusCode.NoContent);

        var suppressed = await SendAsync(corp, userId, sessions, "Seans bildirimi");
        var delivered = await SendAsync(corp, userId, finance, "Finans bildirimi");

        (await _h.ScalarAsync<string>("select status from core.notification where id = @n", ("n", suppressed)))
            .Should().Be("cancelled");
        (await _h.ScalarAsync<long>("select count(*) from core.notification_delivery where notification_id = @n", ("n", suppressed)))
            .Should().Be(0);
        (await _h.ScalarAsync<Guid>("select channel_id from core.notification_delivery where notification_id = @n", ("n", delivered)))
            .Should().Be(inApp);

        var (ls, list) = await _h.SendAsync(HttpMethod.Get, "/api/notifications?page=1&pageSize=50", token);
        ls.Should().Be(HttpStatusCode.OK, list.ToString());
        var ids = list.GetProperty("data").GetProperty("items").EnumerateArray().Select(i => i.GetProperty("id").GetGuid()).ToList();
        ids.Should().Contain(delivered).And.NotContain(suppressed);

        var (cs, count) = await _h.SendAsync(HttpMethod.Get, "/api/notifications/unread-count", token);
        cs.Should().Be(HttpStatusCode.OK, count.ToString());
        count.GetProperty("data").GetProperty("count").GetInt32().Should().Be(1);
    }

    private async Task<Guid> RefIdAsync(string token, string type, string code)
    {
        var (status, body) = await _h.SendAsync(HttpMethod.Get, $"/api/reference-data/{type}", token);
        status.Should().Be(HttpStatusCode.OK, body.ToString());
        return body.GetProperty("data").EnumerateArray()
            .First(v => v.GetProperty("code").GetString() == code).GetProperty("id").GetGuid();
    }

    /// <summary>Komutun uç noktası yok (sistem olayları çağırır); kiracı bağlamı HttpContext ile verilir.</summary>
    private async Task<Guid> SendAsync(Guid corp, Guid userId, Guid category, string body)
    {
        using var scope = _h.Factory.Services.CreateScope();
        scope.ServiceProvider.GetRequiredService<IHttpContextAccessor>().HttpContext = new DefaultHttpContext
        {
            RequestServices = scope.ServiceProvider,
            User = new ClaimsPrincipal(new ClaimsIdentity(
                [new Claim("corporation_id", corp.ToString()), new Claim("sub", userId.ToString())], "test")),
        };
        return await scope.ServiceProvider.GetRequiredService<ISender>().Send(
            new SendNotificationCommand(corp, userId, TriggerCode: null, BodyOverride: body, CategoryId: category));
    }
}
