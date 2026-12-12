using Aynesil.Application.Common.Exceptions;
using Aynesil.Application.Common.Interfaces;
using Aynesil.Domain.Common;
using Microsoft.EntityFrameworkCore;

namespace Aynesil.Application.Features.Scheduling;

/// <summary>
/// Hizmete bağlı seansın süresi (V67 kararı): süre elle girilmez,
/// süre = seans sayısı (unit_count) × hizmetin standart seans süresi (program_service.default_duration_minutes).
/// Standart dışı süre gerekiyorsa ayrı hizmet tanımlanır. Hizmetin standart süresi yoksa seans planlanamaz.
/// </summary>
internal static class ServiceSessionLength
{
    public sealed record ServiceLength(Guid ProgramId, int UnitMinutes)
    {
        public int TotalMinutes(int unitCount) => UnitMinutes * unitCount;
    }

    public static async Task<ServiceLength> LoadAsync(IAppDbContext db, Guid programServiceId, CancellationToken ct)
    {
        var service = await db.ProgramServices.AsNoTracking()
            .Where(ps => ps.Id == programServiceId)
            .Select(ps => new { ps.ProgramId, ps.DefaultDurationMinutes })
            .FirstOrDefaultAsync(ct)
            ?? throw new NotFoundException(MsgKeys.Error.NotFound, new EnumValue("Entity", "ProgramService"));

        if (service.DefaultDurationMinutes is not > 0)
            throw new BusinessRuleViolationException(MsgKeys.Rule.ServiceDurationMissing);

        return new ServiceLength(service.ProgramId, service.DefaultDurationMinutes.Value);
    }
}
