using Aynesil.Application.Features.Scheduling.Queries;
using Aynesil.Domain.Modules.Scheduling.Entities;
using FluentAssertions;
using static Aynesil.Tests.TenantScoping.TenantTestContext;

namespace Aynesil.Tests.TenantScoping;

/// <summary>
/// Öğrenci kartı → Seanslar: seans listesi öğrenciye göre süzülür (session_participant üzerinden).
/// Grup seansı her katılımcısında görünür; öğrencinin katılmadığı seans görünmez.
/// </summary>
public class StudentSessionFilterTests
{
    private static readonly DateTimeOffset At = new(2026, 11, 12, 10, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task Lists_only_sessions_the_student_participates_in()
    {
        using var ctx = new TenantTestContext();
        var ada = Guid.CreateVersion7();
        var alp = Guid.CreateVersion7();

        var individual = Session.Schedule(TenantA, Guid.CreateVersion7(), At, At.AddMinutes(40));
        individual.Participants.Add(SessionParticipant.Create(TenantA, individual.Id, ada));

        var group = Session.Schedule(TenantA, Guid.CreateVersion7(), At.AddHours(2), At.AddHours(3));
        group.Participants.Add(SessionParticipant.Create(TenantA, group.Id, ada));
        group.Participants.Add(SessionParticipant.Create(TenantA, group.Id, alp));

        var other = Session.Schedule(TenantA, Guid.CreateVersion7(), At.AddDays(1), At.AddDays(1).AddMinutes(40));
        other.Participants.Add(SessionParticipant.Create(TenantA, other.Id, alp));

        await ctx.SeedAsync(individual, group, other);
        var handler = ctx.Handler<GetSessionsQueryHandler>();

        var forAda = await handler.Handle(new GetSessionsQuery { StudentId = ada }, default);
        forAda.Items.Select(s => s.Id).Should().BeEquivalentTo([individual.Id, group.Id]);

        var forAlp = await handler.Handle(new GetSessionsQuery { StudentId = alp }, default);
        forAlp.Items.Select(s => s.Id).Should().BeEquivalentTo([group.Id, other.Id]);

        var all = await handler.Handle(new GetSessionsQuery(), default);
        all.TotalCount.Should().Be(3);
    }
}
