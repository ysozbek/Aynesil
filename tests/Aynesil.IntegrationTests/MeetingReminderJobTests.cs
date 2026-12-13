using Aynesil.Infrastructure.Services.Jobs;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;

namespace Aynesil.IntegrationTests;

/// <summary>
/// <see cref="MeetingReminderJob"/> gerçek PostgreSQL üzerinde (V70 <c>ops.due_meeting_reminders</c>), kurum
/// açılışındaki varsayılan 'meeting_reminder' tetikleyicisi ve şablonuyla: zamanı gelmiş toplantı için düzenleyene
/// (aynı zamanda katılımcı: tek bildirim), davetli kullanıcıya ve hesabı bağlı veliye birer bildirim; katılmadı
/// işaretli kullanıcıya, iptal edilmiş ve zamanı gelmemiş toplantıya yazmaz; ikinci çalıştırma tekrar yazmaz.
/// </summary>
[Collection(MigratedDatabaseCollection.Name)]
[Trait("Category", "Integration")]
public sealed class MeetingReminderJobTests : IDisposable
{
    private readonly TenantApiHarness _h;
    private readonly string _suffix = Guid.NewGuid().ToString("N")[..8];

    public MeetingReminderJobTests(MigratedDatabaseFixture db) => _h = new TenantApiHarness(db);

    public void Dispose() => _h.Dispose();

    [Fact]
    public async Task Due_meeting_reminds_organizer_participants_and_guardian_once()
    {
        var admin = $"admin-mr-{_suffix}@example.test";
        var corp = await _h.NewTenantAsync($"mr_{_suffix}", admin);
        var token = TenantApiHarness.Token(await _h.LoginAsync(admin, TenantApiHarness.AdminPassword));
        var organizer = await _h.ScalarAsync<Guid>("select id from iam.user_account where username = @u", ("u", admin));
        var invited = await _h.CreateUserAsync(token, $"katilimci-mr-{_suffix}@example.test", "Katilimci#Sifre1");
        var absent = await _h.CreateUserAsync(token, $"gelmeyen-mr-{_suffix}@example.test", "Katilimci#Sifre1");
        var guardianUser = await _h.CreateUserAsync(token, $"veli-mr-{_suffix}@example.test", "Veli#Sifre12");

        var now = DateTimeOffset.UtcNow;
        var due = Guid.NewGuid();
        var cancelled = Guid.NewGuid();
        var later = Guid.NewGuid();
        await _h.ExecAsync("""
            with m as (
              insert into ops.meeting (id, corporation_id, title, scheduled_at, status, organizer_id)
              values (@due,       @c, 'Veli görüşmesi', @now::timestamptz + interval '20 hours', 'scheduled', @org),
                     (@cancelled, @c, 'İptal',          @now::timestamptz + interval '20 hours', 'cancelled', @org),
                     (@later,     @c, 'Sonraki',        @now::timestamptz + interval '30 hours', 'scheduled', @org)
              returning id),
            g as (
              insert into students.guardian (corporation_id, first_name, last_name, user_id) values (@c, 'Veli', 'Bir', @gu) returning id),
            l as (
              insert into crm.lead (corporation_id, contact_name) values (@c, 'Aday Bir') returning id)
            insert into ops.meeting_participant (corporation_id, meeting_id, participant_type, user_id, guardian_id, lead_id, attendance)
            select @c, m.id, x.ptype, x.uid, case when x.ptype = 'guardian' then g.id end, case when x.ptype = 'lead' then l.id end, x.att
              from m, g, l,
                   (values ('user', @org::uuid, 'invited'), ('user', @inv::uuid, 'invited'), ('user', @abs::uuid, 'absent'),
                           ('guardian', null::uuid, 'invited'), ('lead', null::uuid, 'invited')) as x(ptype, uid, att)
            """,
            ("c", corp), ("org", organizer), ("inv", invited), ("abs", absent), ("gu", guardianUser),
            ("due", due), ("cancelled", cancelled), ("later", later), ("now", now));

        await RunJobAsync(now);

        var recipients = await RecipientsAsync(corp);
        recipients.Should().BeEquivalentTo([organizer, invited, guardianUser]);

        var body = await _h.ScalarAsync<string>(
            "select body from core.notification where recipient_user_id = @u and payload ->> 'meetingId' = @m",
            ("u", guardianUser), ("m", due.ToString()));
        body.Should().StartWith("Veli görüşmesi toplantısı ").And.NotContain("{{");
        (await _h.ScalarAsync<long>(
            "select count(*) from core.notification where corporation_id = @c and payload ->> 'meetingId' <> @m",
            ("c", corp), ("m", due.ToString()))).Should().Be(0, "iptal edilmiş ve zamanı gelmemiş toplantı hatırlatılmaz");

        await RunJobAsync(now.AddMinutes(15));
        (await RecipientsAsync(corp)).Should().HaveCount(3, "aynı hatırlatma ikinci kez yazılmaz");
    }

    private async Task<List<Guid>> RecipientsAsync(Guid corp)
    {
        var csv = await _h.ScalarAsync<string>(
            "select coalesce(string_agg(recipient_user_id::text, ','), '') from core.notification where corporation_id = @c",
            ("c", corp));
        return csv.Length == 0 ? [] : csv.Split(',').Select(Guid.Parse).ToList();
    }

    private async Task RunJobAsync(DateTimeOffset now)
    {
        using var scope = _h.Factory.Services.CreateScope();
        await scope.ServiceProvider.GetRequiredService<MeetingReminderJob>().RunAsync(now, CancellationToken.None);
    }
}
