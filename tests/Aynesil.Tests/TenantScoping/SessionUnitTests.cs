using Aynesil.Application.Common.Exceptions;
using Aynesil.Domain.Common;
using Aynesil.Application.Features.Finance.Commands;
using Aynesil.Application.Features.Scheduling.Commands;
using Aynesil.Domain.Modules.Education.Entities;
using Aynesil.Domain.Modules.Finance.Entities;
using Aynesil.Domain.Modules.Scheduling.Entities;
using Aynesil.Domain.Modules.Students.Entities;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using static Aynesil.Tests.TenantScoping.TenantTestContext;

namespace Aynesil.Tests.TenantScoping;

/// <summary>
/// V67 seans birimi: hizmetli seansın süresi = seans sayısı × hizmetin standart süresi (elle girilmez),
/// kredi seans sayısı kadar düşer (önce hizmete bağlı paket, sonra program geneli), hizmetsiz seans düşmez,
/// telafi kaçırılan seansın hizmetini ve seans sayısını taşır, paketin hizmeti paketin programına aittir.
/// </summary>
public class SessionUnitTests
{
    private static readonly DateTimeOffset At = new(2026, 12, 14, 9, 0, 0, TimeSpan.Zero);

    private sealed record Fixture(EducationProgram Program, ProgramService Service, ProgramService OtherService, Student Student);

    private static async Task<Fixture> SeedProgramAsync(TenantTestContext ctx, int? minutes = 60)
    {
        var program = EducationProgram.Create(TenantA, "SPOR", "Spor");
        var service = new ProgramService { CorporationId = TenantA, ProgramId = program.Id, Name = "Masa tenisi", DefaultDurationMinutes = minutes };
        var other = new ProgramService { CorporationId = TenantA, ProgramId = program.Id, Name = "Yüzme", DefaultDurationMinutes = 45 };
        var student = Student.Create(TenantA, "Ada", "Yıldız");
        await ctx.SeedAsync(program, service, other, student);
        return new Fixture(program, service, other, student);
    }

    private static async Task<StudentPackage> SeedPackageAsync(
        TenantTestContext ctx, Fixture f, decimal credits, Guid? serviceId, DateOnly? expiresOn = null)
    {
        var definition = PackageDefinition.Create(TenantA, $"P{Guid.NewGuid():N}"[..8], "Paket", 1000m,
            programId: f.Program.Id, totalCredits: credits, programServiceId: serviceId);
        var package = StudentPackage.Purchase(TenantA, f.Student.Id, credits, 1000m, definition.Id, expiresOn);
        var grant = package.GrantCredits(credits, "test");
        await ctx.SeedAsync(definition, package, grant);
        return package;
    }

    private static async Task<SessionDtoLite> ScheduleAsync(
        TenantTestContext ctx, Guid? serviceId, int unitCount = 1, DateTimeOffset? endsAt = null, params Guid[] students)
    {
        var dto = await ctx.Handler<ScheduleSessionCommandHandler>().Handle(
            new ScheduleSessionCommand(Guid.CreateVersion7(), At, endsAt, null, null, null, serviceId,
                "Ders", false, students.ToList(), [], unitCount), default);
        return new SessionDtoLite(dto.Id, dto.StartsAt, dto.EndsAt, dto.UnitCount, dto.RowVersion);
    }

    private sealed record SessionDtoLite(Guid Id, DateTimeOffset StartsAt, DateTimeOffset EndsAt, int UnitCount, int RowVersion);

    private static async Task CompleteWithAttendanceAsync(TenantTestContext ctx, SessionDtoLite s, Guid studentId)
    {
        await ctx.SeedAsync(Attendance.Record(TenantA, s.Id, studentId, "present"));
        await ctx.Handler<CompleteSessionCommandHandler>().Handle(new CompleteSessionCommand(s.Id, s.RowVersion), default);
        ctx.Db.ChangeTracker.Clear();
    }

    private static async Task<decimal> RemainingAsync(TenantTestContext ctx, Guid packageId)
        => await ctx.Db.CreditLedgerEntries.Where(e => e.StudentPackageId == packageId).SumAsync(e => e.Delta);

    // ── Süre ─────────────────────────────────────────────────────────────────

    [Fact]
    public async Task Service_session_length_is_unit_count_times_standard_and_client_end_is_ignored()
    {
        using var ctx = new TenantTestContext();
        var f = await SeedProgramAsync(ctx, minutes: 60);

        var s = await ScheduleAsync(ctx, f.Service.Id, unitCount: 2, endsAt: At.AddHours(5), f.Student.Id);

        s.EndsAt.Should().Be(At.AddMinutes(120));
        s.UnitCount.Should().Be(2);
        (await ctx.Db.Sessions.SingleAsync()).UnitCount.Should().Be(2);
    }

    [Fact]
    public async Task Service_without_standard_length_cannot_be_scheduled()
    {
        using var ctx = new TenantTestContext();
        var f = await SeedProgramAsync(ctx, minutes: null);

        var act = () => ScheduleAsync(ctx, f.Service.Id, 1, null, f.Student.Id);

        await act.Should().ThrowAsync<BusinessRuleViolationException>();
    }

    [Fact]
    public async Task Session_without_service_keeps_manual_end_and_counts_as_one_unit()
    {
        using var ctx = new TenantTestContext();
        var f = await SeedProgramAsync(ctx);

        var s = await ScheduleAsync(ctx, null, unitCount: 3, endsAt: At.AddMinutes(30), f.Student.Id);

        s.EndsAt.Should().Be(At.AddMinutes(30));
        s.UnitCount.Should().Be(1);
    }

    [Fact]
    public async Task Rescheduling_a_service_session_keeps_its_length()
    {
        using var ctx = new TenantTestContext();
        var f = await SeedProgramAsync(ctx, minutes: 45);
        var s = await ScheduleAsync(ctx, f.Service.Id, 2, null, f.Student.Id);
        ctx.Db.ChangeTracker.Clear();

        var moved = await ctx.Handler<RescheduleSessionCommandHandler>().Handle(
            new RescheduleSessionCommand(s.Id, At.AddDays(1), At.AddDays(1).AddMinutes(10), null, s.RowVersion), default);

        moved.StartsAt.Should().Be(At.AddDays(1));
        moved.EndsAt.Should().Be(At.AddDays(1).AddMinutes(90));
    }

    [Fact]
    public async Task Recurring_plan_with_service_derives_duration_from_unit_count()
    {
        using var ctx = new TenantTestContext();
        var f = await SeedProgramAsync(ctx, minutes: 40);

        var plan = await ctx.Handler<CreateRecurringScheduleCommandHandler>().Handle(
            new CreateRecurringScheduleCommand("weekly", new TimeOnly(10, 0), 999, new DateOnly(2026, 12, 14),
                null, null, null, null, 1, [1], null, null, 4, f.Service.Id, null, UnitCount: 2), default);

        plan.DurationMinutes.Should().Be(80);
        plan.UnitCount.Should().Be(2);
    }

    // ── Kredi ────────────────────────────────────────────────────────────────

    [Fact]
    public async Task Completion_consumes_unit_count_from_service_package_before_program_package()
    {
        using var ctx = new TenantTestContext();
        var f = await SeedProgramAsync(ctx);
        var programWide = await SeedPackageAsync(ctx, f, 10, null, new DateOnly(2026, 12, 20));   // expires sooner
        var servicePkg = await SeedPackageAsync(ctx, f, 8, f.Service.Id);

        var s = await ScheduleAsync(ctx, f.Service.Id, 2, null, f.Student.Id);
        await CompleteWithAttendanceAsync(ctx, s, f.Student.Id);

        (await RemainingAsync(ctx, servicePkg.Id)).Should().Be(6);
        (await RemainingAsync(ctx, programWide.Id)).Should().Be(10);
    }

    [Fact]
    public async Task Package_bound_to_another_service_is_not_used()
    {
        using var ctx = new TenantTestContext();
        var f = await SeedProgramAsync(ctx);
        var swimming = await SeedPackageAsync(ctx, f, 8, f.OtherService.Id);

        var s = await ScheduleAsync(ctx, f.Service.Id, 1, null, f.Student.Id);
        await CompleteWithAttendanceAsync(ctx, s, f.Student.Id);

        (await RemainingAsync(ctx, swimming.Id)).Should().Be(8);
    }

    [Fact]
    public async Task Consumption_spills_over_to_the_next_package_when_one_runs_out()
    {
        using var ctx = new TenantTestContext();
        var f = await SeedProgramAsync(ctx);
        var first = await SeedPackageAsync(ctx, f, 1, f.Service.Id);
        var second = await SeedPackageAsync(ctx, f, 5, null);

        var s = await ScheduleAsync(ctx, f.Service.Id, 3, null, f.Student.Id);
        await CompleteWithAttendanceAsync(ctx, s, f.Student.Id);

        (await RemainingAsync(ctx, first.Id)).Should().Be(0);
        (await RemainingAsync(ctx, second.Id)).Should().Be(3);
        (await ctx.Db.StudentPackages.SingleAsync(p => p.Id == first.Id)).Status.Should().Be("exhausted");
    }

    [Fact]
    public async Task Session_without_service_consumes_nothing()
    {
        using var ctx = new TenantTestContext();
        var f = await SeedProgramAsync(ctx);
        var pkg = await SeedPackageAsync(ctx, f, 8, null);

        var s = await ScheduleAsync(ctx, null, 1, At.AddMinutes(60), f.Student.Id);
        await CompleteWithAttendanceAsync(ctx, s, f.Student.Id);

        (await RemainingAsync(ctx, pkg.Id)).Should().Be(8);
    }

    // ── Telafi ───────────────────────────────────────────────────────────────

    [Fact]
    public async Task Makeup_session_must_match_missed_service_and_unit_count()
    {
        using var ctx = new TenantTestContext();
        var f = await SeedProgramAsync(ctx);
        var missed = await ScheduleAsync(ctx, f.Service.Id, 1, null, f.Student.Id);
        var wrongCount = await ScheduleAsync(ctx, f.Service.Id, 2, null, f.Student.Id);
        var match = await ScheduleAsync(ctx, f.Service.Id, 1, null, f.Student.Id);
        var request = MakeupRequest.Create(TenantA, f.Student.Id, missed.Id);
        request.Approve();
        await ctx.SeedAsync(request);
        var rv = (await ctx.Db.MakeupRequests.AsNoTracking().SingleAsync()).RowVersion;

        var bad = () => ctx.Handler<AssignMakeupSessionCommandHandler>().Handle(
            new AssignMakeupSessionCommand(request.Id, wrongCount.Id, rv), default);
        await bad.Should().ThrowAsync<BusinessRuleViolationException>();
        ctx.Db.ChangeTracker.Clear();

        var ok = await ctx.Handler<AssignMakeupSessionCommandHandler>().Handle(
            new AssignMakeupSessionCommand(request.Id, match.Id, rv), default);
        ok.Should().NotBeNull();
    }

    // ── Paket → hizmet ───────────────────────────────────────────────────────

    [Fact]
    public async Task Package_service_must_belong_to_package_program()
    {
        using var ctx = new TenantTestContext();
        var f = await SeedProgramAsync(ctx);
        var otherProgram = EducationProgram.Create(TenantA, "DIL", "Dil");
        await ctx.SeedAsync(otherProgram);

        var act = () => ctx.Handler<CreatePackageDefinitionCommandHandler>().Handle(
            new CreatePackageDefinitionCommand("MT4", "Masa Tenisi 4", 400m, null, otherProgram.Id, 4m, 90,
                ProgramServiceId: f.Service.Id), default);
        await act.Should().ThrowAsync<BusinessRuleViolationException>();

        var created = await ctx.Handler<CreatePackageDefinitionCommandHandler>().Handle(
            new CreatePackageDefinitionCommand("MT4", "Masa Tenisi 4", 400m, null, f.Program.Id, 4m, 90,
                ProgramServiceId: f.Service.Id), default);
        created.ProgramServiceId.Should().Be(f.Service.Id);
    }
}
