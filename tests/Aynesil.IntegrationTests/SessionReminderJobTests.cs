using Aynesil.Infrastructure.Services.Jobs;
using System.Net;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;

namespace Aynesil.IntegrationTests;

/// <summary>
/// <see cref="SessionReminderJob"/> gerçek PostgreSQL üzerinde (V68 <c>scheduling.due_session_reminders</c>):
/// HTTP isteği olmadan çalışır; 24 saat önce hatırlatan tetikleyicisi olan kurumda, zamanı gelmiş seans için
/// portal erişimli veliye ve eğitmene (kurum açılışındaki varsayılan tetikleyici ve şablonla) şablondan doldurulmuş birer bildirim yazar; zamanı gelmemiş seansa ve
/// portal erişimi iptal edilmiş veliye yazmaz; ikinci çalıştırma aynı hatırlatmayı tekrar yazmaz.
/// </summary>
[Collection(MigratedDatabaseCollection.Name)]
[Trait("Category", "Integration")]
public sealed class SessionReminderJobTests : IDisposable
{
    private readonly TenantApiHarness _h;
    private readonly string _suffix = Guid.NewGuid().ToString("N")[..8];

    public SessionReminderJobTests(MigratedDatabaseFixture db) => _h = new TenantApiHarness(db);

    public void Dispose() => _h.Dispose();

    [Fact]
    public async Task Due_session_reminds_guardian_and_educator_once()
    {
        var admin = $"admin-sr-{_suffix}@example.test";
        var corp = await _h.NewTenantAsync($"sr_{_suffix}", admin);
        var token = TenantApiHarness.Token(await _h.LoginAsync(admin, TenantApiHarness.AdminPassword));
        var guardianUser = await _h.CreateUserAsync(token, $"veli-sr-{_suffix}@example.test", "Veli#Sifre12");
        var revokedUser = await _h.CreateUserAsync(token, $"veli2-sr-{_suffix}@example.test", "Veli#Sifre12");
        var educatorUser = await _h.CreateUserAsync(token, $"egitmen-sr-{_suffix}@example.test", "Egitmen#Sifre12");

        var now = DateTimeOffset.UtcNow;
        var (dueSession, laterSession) = await SeedSessionsAsync(corp, guardianUser, revokedUser, educatorUser, now);

        // Kurum new_tenant.py ile açıldı: varsayılan 'session_reminder' tetikleyicisi (24 saat önce, uygulama içi) hazır.
        await RunJobAsync(now);
        (await CountAsync(corp)).Should().Be(2);

        (await _h.ScalarAsync<long>(
            "select count(*) from core.notification where corporation_id = @c and payload ->> 'sessionId' = @s",
            ("c", corp), ("s", laterSession.ToString()))).Should().Be(0, "30 saat sonraki seansın hatırlatma anı gelmedi");
        (await _h.ScalarAsync<long>(
            "select count(*) from core.notification where recipient_user_id = @u", ("u", revokedUser))).Should().Be(0);

        foreach (var user in new[] { guardianUser, educatorUser })
        {
            var body = await _h.ScalarAsync<string>(
                "select body from core.notification where recipient_user_id = @u and payload ->> 'sessionId' = @s",
                ("u", user), ("s", dueSession.ToString()));
            body.Should().StartWith("Ayşe Yılmaz için seans ").And.NotContain("{{");
            (await _h.ScalarAsync<string>(
                """
                select v.code from core.notification n join core.notification_delivery d on d.notification_id = n.id
                  join ref.ref_value v on v.id = d.channel_id
                 where n.recipient_user_id = @u and n.payload ->> 'sessionId' = @s
                """, ("u", user), ("s", dueSession.ToString()))).Should().Be("in_app");
        }

        await RunJobAsync(now.AddMinutes(15));
        (await CountAsync(corp)).Should().Be(2, "aynı hatırlatma ikinci kez yazılmaz");
    }

    [Fact]
    public async Task Paused_trigger_sends_nothing_until_resumed()
    {
        var admin = $"admin-sp-{_suffix}@example.test";
        var corp = await _h.NewTenantAsync($"sp_{_suffix}", admin);
        var token = TenantApiHarness.Token(await _h.LoginAsync(admin, TenantApiHarness.AdminPassword));
        var guardianUser = await _h.CreateUserAsync(token, $"veli-sp-{_suffix}@example.test", "Veli#Sifre12");
        var revokedUser = await _h.CreateUserAsync(token, $"veli2-sp-{_suffix}@example.test", "Veli#Sifre12");
        var educatorUser = await _h.CreateUserAsync(token, $"egitmen-sp-{_suffix}@example.test", "Egitmen#Sifre12");
        var now = DateTimeOffset.UtcNow;
        await SeedSessionsAsync(corp, guardianUser, revokedUser, educatorUser, now);

        var (ls, list) = await _h.SendAsync(HttpMethod.Get, "/api/notification-triggers", token);
        ls.Should().Be(HttpStatusCode.OK, list.ToString());
        var trigger = list.GetProperty("data").GetProperty("items").EnumerateArray()
            .Single(i => i.GetProperty("triggerCode").GetString() == "session_reminder");
        trigger.GetProperty("templateCode").GetString().Should().Be("seans_hatirlatma");
        trigger.GetProperty("offsetMinutes").GetInt32().Should().Be(-1440);
        trigger.GetProperty("isActive").GetBoolean().Should().BeTrue();
        var triggerId = trigger.GetProperty("id").GetGuid();

        // Başka bir kurum bu tetikleyiciyi göremez, durduramaz.
        var other = $"admin-so2-{_suffix}@example.test";
        await _h.NewTenantAsync($"so2_{_suffix}", other);
        var otherToken = TenantApiHarness.Token(await _h.LoginAsync(other, TenantApiHarness.AdminPassword));
        (await _h.SendAsync(HttpMethod.Patch, $"/api/notification-triggers/{triggerId}/active", otherToken, new { isActive = false }))
            .Status.Should().Be(HttpStatusCode.NotFound);

        var (ps, paused) = await _h.SendAsync(HttpMethod.Patch, $"/api/notification-triggers/{triggerId}/active", token, new { isActive = false });
        ps.Should().Be(HttpStatusCode.OK, paused.ToString());
        paused.GetProperty("data").GetProperty("isActive").GetBoolean().Should().BeFalse();

        await RunJobAsync(now);
        (await CountAsync(corp)).Should().Be(0, "durdurulmuş tetikleyici bildirim yazmaz");

        (await _h.SendAsync(HttpMethod.Patch, $"/api/notification-triggers/{triggerId}/active", token, new { isActive = true }))
            .Status.Should().Be(HttpStatusCode.OK);
        await RunJobAsync(now.AddMinutes(15));
        (await CountAsync(corp)).Should().Be(2, "yeniden başlatınca kaçan hatırlatma telafi süresi içinde gider");
    }

    private Task<long> CountAsync(Guid corp) =>
        _h.ScalarAsync<long>("select count(*) from core.notification where corporation_id = @c", ("c", corp));

    private async Task<(Guid Due, Guid Later)> SeedSessionsAsync(
        Guid corp, Guid guardianUser, Guid revokedUser, Guid educatorUser, DateTimeOffset now)
    {
        var dueSession = Guid.NewGuid();
        var laterSession = Guid.NewGuid();
        await _h.ExecAsync("""
            with st as (
              insert into students.student (corporation_id, first_name, last_name) values (@c, 'Ayşe', 'Yılmaz') returning id),
            g as (
              insert into students.guardian (corporation_id, first_name, last_name, user_id) values (@c, 'Veli', 'Bir', @gu) returning id),
            g2 as (
              insert into students.guardian (corporation_id, first_name, last_name, user_id) values (@c, 'Veli', 'İki', @ru) returning id),
            pa as (
              insert into students.guardian_portal_access (corporation_id, guardian_id, student_id)
              select @c, g.id, st.id from g, st),
            pa2 as (
              insert into students.guardian_portal_access (corporation_id, guardian_id, student_id, revoked_at)
              select @c, g2.id, st.id, now() from g2, st),
            e as (
              insert into educators.educator (corporation_id, first_name, last_name, user_id) values (@c, 'Eğitmen', 'Bir', @eu) returning id),
            s as (
              insert into scheduling.session (id, corporation_id, session_type_id, starts_at, ends_at)
              select x.id, @c, (select id from ref.ref_value where ref_type_id = ref.type_id('session_type') and corporation_id is null order by sort_order limit 1),
                     x.starts_at, x.starts_at + interval '45 minutes'
                from (values (@due, @now::timestamptz + interval '20 hours'), (@later, @now::timestamptz + interval '30 hours')) as x(id, starts_at)
              returning id),
            sp as (
              insert into scheduling.session_participant (corporation_id, session_id, student_id) select @c, s.id, st.id from s, st)
            insert into scheduling.session_educator (corporation_id, session_id, educator_id) select @c, s.id, e.id from s, e
            """,
            ("c", corp), ("gu", guardianUser), ("ru", revokedUser), ("eu", educatorUser),
            ("due", dueSession), ("later", laterSession), ("now", now));
        return (dueSession, laterSession);
    }

    private async Task<int> RunJobAsync(DateTimeOffset now)
    {
        using var scope = _h.Factory.Services.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<SessionReminderJob>().RunAsync(now, CancellationToken.None);
    }
}
