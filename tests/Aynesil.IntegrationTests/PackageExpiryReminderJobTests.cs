using Aynesil.Infrastructure.Services.Jobs;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;

namespace Aynesil.IntegrationTests;

/// <summary>
/// <see cref="PackageExpiryReminderJob"/> gerçek PostgreSQL üzerinde (V72 <c>finance.due_package_expiry_reminders</c>),
/// kurum açılışındaki varsayılan 'package_expiring' tetikleyicisiyle (7 gün önce): bitişine 7 gün kalan aktif paket için
/// finans görme izni olan veliye kalan krediyle bir bildirim; finans izni olmayan veliye ve bitişi uzak pakete yazmaz;
/// ikinci çalıştırma tekrar yazmaz.
/// </summary>
[Collection(MigratedDatabaseCollection.Name)]
[Trait("Category", "Integration")]
public sealed class PackageExpiryReminderJobTests : IDisposable
{
    private readonly TenantApiHarness _h;
    private readonly string _suffix = Guid.NewGuid().ToString("N")[..8];

    public PackageExpiryReminderJobTests(MigratedDatabaseFixture db) => _h = new TenantApiHarness(db);

    public void Dispose() => _h.Dispose();

    [Fact]
    public async Task Expiring_package_reminds_guardian_with_finance_access_once()
    {
        var admin = $"admin-pe-{_suffix}@example.test";
        var corp = await _h.NewTenantAsync($"pe_{_suffix}", admin);
        var token = TenantApiHarness.Token(await _h.LoginAsync(admin, TenantApiHarness.AdminPassword));
        var financeGuardian = await _h.CreateUserAsync(token, $"veli-pe-{_suffix}@example.test", "Veli#Sifre12");
        var noFinanceGuardian = await _h.CreateUserAsync(token, $"veli2-pe-{_suffix}@example.test", "Veli#Sifre12");

        var expiresOn = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(10);
        var laterOn = expiresOn.AddDays(30);
        var soon = Guid.NewGuid();
        var later = Guid.NewGuid();
        await _h.ExecAsync("""
            with st as (
              insert into students.student (corporation_id, first_name, last_name) values (@c, 'Ayşe', 'Yılmaz') returning id),
            g as (
              insert into students.guardian (corporation_id, first_name, last_name, user_id) values (@c, 'Veli', 'Bir', @g1) returning id),
            g2 as (
              insert into students.guardian (corporation_id, first_name, last_name, user_id) values (@c, 'Veli', 'İki', @g2) returning id),
            pa as (
              insert into students.guardian_portal_access (corporation_id, guardian_id, student_id) select @c, g.id, st.id from g, st),
            pa2 as (
              insert into students.guardian_portal_access (corporation_id, guardian_id, student_id, can_view_finance)
              select @c, g2.id, st.id, false from g2, st),
            pd as (
              insert into finance.package_definition (corporation_id, code, name) values (@c, 'p10', '10 Seans Paketi') returning id),
            sp as (
              insert into finance.student_package (id, corporation_id, student_id, package_definition_id, expires_on, total_credits)
              select x.id, @c, st.id, pd.id, x.expires_on, 10 from st, pd,
                     (values (@soon, @expires::date), (@later, @laterOn::date)) as x(id, expires_on)
              returning id)
            insert into finance.credit_ledger (corporation_id, student_package_id, entry_type, delta)
            select @c, sp.id, x.entry_type, x.delta from sp, (values ('grant', 10), ('consume', -2)) as x(entry_type, delta)
            """,
            ("c", corp), ("g1", financeGuardian), ("g2", noFinanceGuardian),
            ("soon", soon), ("later", later), ("expires", expiresOn), ("laterOn", laterOn));

        // Paketin bitiş anı: son günün sonu, kurum saat diliminde (Europe/Istanbul, UTC+3). 7 gün öncesinin 1 dk sonrası.
        var expiresAt = new DateTimeOffset(expiresOn.AddDays(1).ToDateTime(TimeOnly.MinValue), TimeSpan.FromHours(3));
        var now = expiresAt.AddDays(-7).AddMinutes(1);

        await RunJobAsync(now);

        var recipients = await _h.ScalarAsync<string>(
            "select coalesce(string_agg(recipient_user_id::text || '|' || (payload ->> 'packageId'), ','), '') from core.notification where corporation_id = @c",
            ("c", corp));
        recipients.Should().Be($"{financeGuardian}|{soon}");

        var body = await _h.ScalarAsync<string>(
            "select body from core.notification where recipient_user_id = @u", ("u", financeGuardian));
        body.Should().Be($"Ayşe Yılmaz için 10 Seans Paketi paketi {expiresOn:dd.MM.yyyy} tarihinde sona eriyor. Kalan kredi: 8.");

        await RunJobAsync(now.AddMinutes(15));
        (await _h.ScalarAsync<long>("select count(*) from core.notification where corporation_id = @c", ("c", corp)))
            .Should().Be(1, "aynı hatırlatma ikinci kez yazılmaz");
    }

    private async Task RunJobAsync(DateTimeOffset now)
    {
        using var scope = _h.Factory.Services.CreateScope();
        await scope.ServiceProvider.GetRequiredService<PackageExpiryReminderJob>().RunAsync(now, CancellationToken.None);
    }
}
