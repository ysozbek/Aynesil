using Aynesil.Application.Features.Notifications;
using FluentAssertions;

namespace Aynesil.Tests.Notifications;

public sealed class NotificationTemplateRendererTests
{
    [Fact]
    public void Fills_placeholders_from_payload() =>
        NotificationTemplateRenderer.Render("{{studentName}} için seans {{ startsAt }}.",
                """{"studentName":"Ayşe Yılmaz","startsAt":"15.12.2026 14:00"}""")
            .Should().Be("Ayşe Yılmaz için seans 15.12.2026 14:00.");

    [Fact]
    public void Unknown_placeholder_stays() =>
        NotificationTemplateRenderer.Render("{{title}} yaklaşıyor", """{"studentName":"A"}""")
            .Should().Be("{{title}} yaklaşıyor");

    [Theory]
    [InlineData("not json")]
    [InlineData("[1,2]")]
    [InlineData("")]
    public void Invalid_payload_leaves_text_unchanged(string payload) =>
        NotificationTemplateRenderer.Render("Merhaba {{name}}", payload).Should().Be("Merhaba {{name}}");

    [Fact]
    public void Null_text_stays_null() =>
        NotificationTemplateRenderer.Render(null, "{}").Should().BeNull();
}
