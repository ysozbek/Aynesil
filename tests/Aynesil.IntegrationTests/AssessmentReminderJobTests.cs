using Aynesil.Infrastructure.Services.Jobs;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;

namespace Aynesil.IntegrationTests;

/// <summary>
/// <see cref="AssessmentReminderJob"/> gerçek PostgreSQL üzerinde (V73 <c>assessment.due_assessment_reminders</c>), kurum
/// açılışındaki varsayılan 'assessment_reminder' tetikleyicisiyle (24 saat önce): öğrenci değerlendirmesinde eğitmene ve
/// portal erişimli veliye, aday değerlendirmesinde yalnızca eğitmene birer bildirim (adayda çocuk adıyla); tamamlanmış
/// ve zamanı gelmemiş değerlendirmeye yazmaz; ikinci çalıştırma tekrar yazmaz.
/// </summary>
[Collection(MigratedDatabaseCollection.Name)]
[Trait("Category", "Integration")]
public sealed class AssessmentReminderJobTests : IDisposable
{
    private readonly TenantApiHarness _h;
    private readonly string _suffix = Guid.NewGuid().ToString("N")[..8];

    public AssessmentReminderJobTests(MigratedDatabaseFixture db) => _h = new TenantApiHarness(db);

    public void Dispose() => _h.Dispose();

    [Fact]
    public async Task Planned_assessment_reminds_assessor_and_guardian_once()
    {
        var admin = $"admin-ar-{_suffix}@example.test";
        var corp = await _h.NewTenantAsync($"ar_{_suffix}", admin);
        var token = TenantApiHarness.Token(await _h.LoginAsync(admin, TenantApiHarness.AdminPassword));
        var guardianUser = await _h.CreateUserAsync(token, $"veli-ar-{_suffix}@example.test", "Veli#Sifre12");
        var educatorUser = await _h.CreateUserAsync(token, $"egitmen-ar-{_suffix}@example.test", "Egitmen#Sifre12");

        var now = DateTimeOffset.UtcNow;
        var studentAssessment = Guid.NewGuid();
        var leadAssessment = Guid.NewGuid();
        var completed = Guid.NewGuid();
        var later = Guid.NewGuid();
        await _h.ExecAsync("""
            with st as (
              insert into students.student (corporation_id, first_name, last_name) values (@c, 'Ayşe', 'Yılmaz') returning id),
            g as (
              insert into students.guardian (corporation_id, first_name, last_name, user_id) values (@c, 'Veli', 'Bir', @gu) returning id),
            pa as (
              insert into students.guardian_portal_access (corporation_id, guardian_id, student_id) select @c, g.id, st.id from g, st),
            e as (
              insert into educators.educator (corporation_id, first_name, last_name, user_id) values (@c, 'Eğitmen', 'Bir', @eu) returning id),
            l as (
              insert into crm.lead (corporation_id, contact_name, child_name) values (@c, 'Anne Aday', 'Can Aday') returning id),
            tpl as (
              insert into assessment.assessment_template (corporation_id, code, name) values (@c, 'gelisim', 'Gelisim Template') returning id),
            tr as (
              insert into assessment.assessment_template_translation (template_id, locale, name) select tpl.id, 'tr', 'Gelişim Değerlendirmesi' from tpl)
            insert into assessment.assessment_session (id, corporation_id, template_id, student_id, lead_id, assessor_id, scheduled_at, status)
            select x.id, @c, tpl.id, case when x.subj = 'student' then st.id end, case when x.subj = 'lead' then l.id end, e.id, x.at, x.status
              from tpl, st, l, e,
                   (values (@sa, 'student', @now::timestamptz + interval '20 hours', 'planned'),
                           (@la, 'lead',    @now::timestamptz + interval '21 hours', 'planned'),
                           (@done, 'student', @now::timestamptz + interval '20 hours', 'completed'),
                           (@later, 'student', @now::timestamptz + interval '30 hours', 'planned')) as x(id, subj, at, status)
            """,
            ("c", corp), ("gu", guardianUser), ("eu", educatorUser),
            ("sa", studentAssessment), ("la", leadAssessment), ("done", completed), ("later", later), ("now", now));

        await RunJobAsync(now);

        (await RecipientsAsync(studentAssessment)).Should().BeEquivalentTo([educatorUser, guardianUser]);
        (await RecipientsAsync(leadAssessment)).Should().BeEquivalentTo([educatorUser], "aday değerlendirmesinde yalnızca eğitmen");
        (await RecipientsAsync(completed)).Should().BeEmpty();
        (await RecipientsAsync(later)).Should().BeEmpty("zamanı gelmedi");

        (await BodyAsync(guardianUser, studentAssessment))
            .Should().StartWith("Ayşe Yılmaz için Gelişim Değerlendirmesi değerlendirmesi ").And.NotContain("{{");
        (await BodyAsync(educatorUser, leadAssessment))
            .Should().StartWith("Can Aday için Gelişim Değerlendirmesi değerlendirmesi ");

        await RunJobAsync(now.AddMinutes(15));
        (await _h.ScalarAsync<long>("select count(*) from core.notification where corporation_id = @c", ("c", corp)))
            .Should().Be(3, "aynı hatırlatma ikinci kez yazılmaz");
    }

    private Task<string> BodyAsync(Guid user, Guid assessment) => _h.ScalarAsync<string>(
        "select body from core.notification where recipient_user_id = @u and payload ->> 'assessmentId' = @a",
        ("u", user), ("a", assessment.ToString()));

    private async Task<List<Guid>> RecipientsAsync(Guid assessment)
    {
        var csv = await _h.ScalarAsync<string>(
            "select coalesce(string_agg(recipient_user_id::text, ','), '') from core.notification where payload ->> 'assessmentId' = @a",
            ("a", assessment.ToString()));
        return csv.Length == 0 ? [] : csv.Split(',').Select(Guid.Parse).ToList();
    }

    private async Task RunJobAsync(DateTimeOffset now)
    {
        using var scope = _h.Factory.Services.CreateScope();
        await scope.ServiceProvider.GetRequiredService<AssessmentReminderJob>().RunAsync(now, CancellationToken.None);
    }
}
