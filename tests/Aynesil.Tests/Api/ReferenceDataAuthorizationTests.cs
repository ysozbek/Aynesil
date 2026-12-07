using System.Reflection;
using Aynesil.Api.Authorization;
using Aynesil.Api.Controllers;
using Aynesil.Shared.Constants;
using FluentAssertions;
using Microsoft.AspNetCore.Authorization;

namespace Aynesil.Tests.Api;

/// <summary>
/// Referans değerleri neredeyse her formun açılır listesini besler. Okuma uçları yalnızca oturum ister:
/// ref_data:read olmayan roller (koordinatör, eğitmen, muhasebe) formlarda boş liste görüyordu.
/// Yazma uçları ref_data:manage ister.
/// </summary>
public class ReferenceDataAuthorizationTests
{
    [Theory]
    [InlineData(nameof(ReferenceDataController.GetValues))]
    [InlineData(nameof(ReferenceDataController.GetDefault))]
    public void Read_endpoints_need_only_an_authenticated_user(string action)
    {
        var method = typeof(ReferenceDataController).GetMethod(action)!;
        method.GetCustomAttribute<HasPermissionAttribute>().Should().BeNull();
        method.GetCustomAttribute<AllowAnonymousAttribute>().Should().BeNull();
        typeof(ReferenceDataController).GetCustomAttribute<AuthorizeAttribute>(inherit: true).Should().NotBeNull();
    }

    [Theory]
    [InlineData(nameof(ReferenceDataController.Create))]
    [InlineData(nameof(ReferenceDataController.Update))]
    [InlineData(nameof(ReferenceDataController.SetActive))]
    public void Write_endpoints_require_ref_data_manage(string action)
    {
        var method = typeof(ReferenceDataController).GetMethod(action)!;
        method.GetCustomAttribute<HasPermissionAttribute>()!.Policy.Should().Be(Permissions.RefData.Manage);
    }
}
