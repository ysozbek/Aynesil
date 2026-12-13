using Aynesil.Application.Features.Notifications;
using Aynesil.Domain.Modules.Core.Entities;
using FluentAssertions;

namespace Aynesil.Tests.Notifications;

/// <summary><see cref="NotificationChannelRules.IsEnabled"/>: en özel tercih kaydı kazanır, kayıt yoksa açık.</summary>
public sealed class NotificationPreferenceRuleTests
{
    private static readonly Guid Sessions = Guid.NewGuid();
    private static readonly Guid Finance = Guid.NewGuid();
    private static readonly Guid InApp = Guid.NewGuid();
    private static readonly Guid Email = Guid.NewGuid();

    private static NotificationPreference Pref(Guid? category, Guid? channel, bool enabled) =>
        new() { CategoryId = category, ChannelId = channel, IsEnabled = enabled };

    [Fact]
    public void No_preference_means_enabled() =>
        NotificationChannelRules.IsEnabled([], Sessions, InApp).Should().BeTrue();

    [Fact]
    public void Exact_category_and_channel_applies_only_to_that_cell()
    {
        var prefs = new[] { Pref(Sessions, InApp, false) };
        NotificationChannelRules.IsEnabled(prefs, Sessions, InApp).Should().BeFalse();
        NotificationChannelRules.IsEnabled(prefs, Finance, InApp).Should().BeTrue();
        NotificationChannelRules.IsEnabled(prefs, Sessions, Email).Should().BeTrue();
    }

    [Fact]
    public void Most_specific_record_wins()
    {
        var prefs = new[]
        {
            Pref(null, null, false),        // hepsi kapalı
            Pref(null, InApp, true),        // ama uygulama içi açık
            Pref(Sessions, null, false),    // seanslar her kanalda kapalı
            Pref(Sessions, Email, true),    // seanslar e-postayla açık
        };
        NotificationChannelRules.IsEnabled(prefs, Sessions, Email).Should().BeTrue();
        NotificationChannelRules.IsEnabled(prefs, Sessions, InApp).Should().BeFalse();
        NotificationChannelRules.IsEnabled(prefs, Finance, InApp).Should().BeTrue();
        NotificationChannelRules.IsEnabled(prefs, Finance, Email).Should().BeFalse();
    }

    [Fact]
    public void Uncategorised_notification_uses_channel_then_global_record()
    {
        var prefs = new[] { Pref(null, InApp, false) };
        NotificationChannelRules.IsEnabled(prefs, null, InApp).Should().BeFalse();
        NotificationChannelRules.IsEnabled(prefs, null, Email).Should().BeTrue();
    }
}
