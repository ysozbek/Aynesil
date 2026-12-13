using Aynesil.Application.Common.Interfaces;

namespace Aynesil.Infrastructure.Services.Jobs;

/// <inheritdoc cref="ISystemTenantScope"/>
public sealed class SystemTenantScope : ISystemTenantScope
{
    public Guid? CorporationId { get; private set; }

    public void Enter(Guid corporationId)
    {
        if (CorporationId is { } current && current != corporationId)
            throw new InvalidOperationException("Bir sistem kapsamı yalnızca tek bir kuruma bağlanabilir.");
        CorporationId = corporationId;
    }
}
