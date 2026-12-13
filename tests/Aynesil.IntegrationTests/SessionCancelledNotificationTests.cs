using System.Net;
using FluentAssertions;

namespace Aynesil.IntegrationTests;

/// <summary>
/// Seans iptal bildirimi (<c>SessionCancelledNotificationHandler</c>, V71), gerçek PostgreSQL ve API üzerinden, kurum
/// açılışındaki varsayılan 'session_cancelled' tetikleyicisiyle: gelecekteki seans iptal edilince portal erişimli
/// veliye ve eğitmene bildirim yazılır, iptali yapan kullanıcıya (seansın eğitmeni olsa da) yazılmaz; başlamış seansın
/// iptali ve durdurulmuş tetikleyici bildirim üretmez.
/// </summary>
[Collection(MigratedDatabaseCollection.Name)]
[Trait("Category", "Integration")]
public sealed class SessionCancelledNotificationTests : IDisposable
{
    private readonly TenantApiHarness _h;
    private readonly string _suffix = Guid.NewGuid().ToString("N")[..8];

    public SessionCancelledNotificationTests(MigratedDatabaseFixture db) => _h = new TenantApiHarness(db);

    public void Dispose() => _h.Dispose();

    [Fact]
    public async Task Cancelling_a_future_session_notifies_guardian_and_educator_but_not_the_actor()
    {
        var admin = $"admin-sc-{_suffix}@example.test";
        var corp = await _h.NewTenantAsync($"sc_{_suffix}", admin);
        var token = TenantApiHarness.Token(await _h.LoginAsync(admin, TenantApiHarness.AdminPassword));
        var adminId = await _h.ScalarAsync<Guid>("select id from iam.user_account where username = @u", ("u", admin));
        var guardianUser = await _h.CreateUserAsync(token, $"veli-sc-{_suffix}@example.test", "Veli#Sifre12");
        var educatorUser = await _h.CreateUserAsync(token, $"egitmen-sc-{_suffix}@example.test", "Egitmen#Sifre12");

        var now = DateTimeOffset.UtcNow;
        var future = Guid.NewGuid();
        var started = Guid.NewGuid();
        var paused = Guid.NewGuid();
        await _h.ExecAsync("""
            with st as (
              insert into students.student (corporation_id, first_name, last_name) values (@c, 'Ayşe', 'Yılmaz') returning id),
            g as (
              insert into students.guardian (corporation_id, first_name, last_name, user_id) values (@c, 'Veli', 'Bir', @gu) returning id),
            pa as (
              insert into students.guardian_portal_access (corporation_id, guardian_id, student_id) select @c, g.id, st.id from g, st),
            e as (
              insert into educators.educator (corporation_id, first_name, last_name, user_id)
              values (@c, 'Eğitmen', 'Bir', @eu), (@c, 'Yönetici', 'Eğitmen', @au) returning id),
            s as (
              insert into scheduling.session (id, corporation_id, session_type_id, starts_at, ends_at)
              select x.id, @c, (select id from ref.ref_value where ref_type_id = ref.type_id('session_type') and corporation_id is null order by sort_order limit 1),
                     x.starts_at, x.starts_at + interval '45 minutes'
                from (values (@future,  @now::timestamptz + interval '2 days'),
                             (@started, @now::timestamptz - interval '10 minutes'),
                             (@paused,  @now::timestamptz + interval '3 days')) as x(id, starts_at)
              returning id),
            sp as (
              insert into scheduling.session_participant (corporation_id, session_id, student_id) select @c, s.id, st.id from s, st)
            insert into scheduling.session_educator (corporation_id, session_id, educator_id) select @c, s.id, e.id from s, e
            """,
            ("c", corp), ("gu", guardianUser), ("eu", educatorUser), ("au", adminId),
            ("future", future), ("started", started), ("paused", paused), ("now", now));

        await CancelAsync(token, future);
        (await RecipientsAsync(future)).Should().BeEquivalentTo([guardianUser, educatorUser], "iptali yapan yöneticiye gitmez");
        var body = await _h.ScalarAsync<string>(
            "select body from core.notification where recipient_user_id = @u and payload ->> 'sessionId' = @s",
            ("u", guardianUser), ("s", future.ToString()));
        body.Should().StartWith("Ayşe Yılmaz için ").And.EndWith(" tarihli seans iptal edildi.").And.NotContain("{{");

        await CancelAsync(token, started);
        (await RecipientsAsync(started)).Should().BeEmpty("başlamış seansın iptali bildirilmez");

        var triggerId = await _h.ScalarAsync<Guid>(
            "select id from core.notification_trigger_config where corporation_id = @c and trigger_code = 'session_cancelled'", ("c", corp));
        (await _h.SendAsync(HttpMethod.Patch, $"/api/notification-triggers/{triggerId}/active", token, new { isActive = false }))
            .Status.Should().Be(HttpStatusCode.OK);
        await CancelAsync(token, paused);
        (await RecipientsAsync(paused)).Should().BeEmpty("durdurulmuş tetikleyici bildirim üretmez");
    }

    private async Task CancelAsync(string token, Guid sessionId)
    {
        var rowVersion = await _h.ScalarAsync<int>("select row_version from scheduling.session where id = @s", ("s", sessionId));
        var (status, body) = await _h.SendAsync(HttpMethod.Post, $"/api/scheduling/sessions/{sessionId}/cancel", token,
            new { reason = "Eğitmen raporlu", rowVersion });
        status.Should().Be(HttpStatusCode.OK, body.ToString());
    }

    private async Task<List<Guid>> RecipientsAsync(Guid sessionId)
    {
        var csv = await _h.ScalarAsync<string>(
            "select coalesce(string_agg(recipient_user_id::text, ','), '') from core.notification where payload ->> 'sessionId' = @s",
            ("s", sessionId.ToString()));
        return csv.Length == 0 ? [] : csv.Split(',').Select(Guid.Parse).ToList();
    }
}
