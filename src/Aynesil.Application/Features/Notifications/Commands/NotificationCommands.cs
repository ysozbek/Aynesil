using Aynesil.Application.Common.Exceptions;
using Aynesil.Domain.Common;
using Aynesil.Application.Common.Localization;
using Aynesil.Application.Common.Validation;
using Aynesil.Application.Common.Interfaces;
using Aynesil.Domain.Modules.Core.Entities;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Aynesil.Application.Features.Notifications.Commands;

// ── MarkNotificationReadCommand ───────────────────────────────────────────────

public record MarkNotificationReadCommand(Guid NotificationId, Guid RecipientUserId) : IRequest;

public sealed class MarkNotificationReadCommandHandler : IRequestHandler<MarkNotificationReadCommand>
{
    private readonly IAppDbContext _db;

    public MarkNotificationReadCommandHandler(IAppDbContext db) => _db = db;

    public async Task Handle(MarkNotificationReadCommand req, CancellationToken ct)
    {
        var notification = await _db.Notifications
            .FirstOrDefaultAsync(n => n.Id == req.NotificationId
                                   && n.RecipientUserId == req.RecipientUserId, ct)
            ?? throw new NotFoundException(MsgKeys.Error.NotFound, new EnumValue("Entity", "Notification"));

        if (notification.ReadAt is null)
        {
            notification.ReadAt = DateTimeOffset.UtcNow;
            notification.Status = "read";
            await _db.SaveChangesAsync(ct);
        }
    }
}

// ── MarkAllNotificationsReadCommand ──────────────────────────────────────────

public record MarkAllNotificationsReadCommand(Guid RecipientUserId) : IRequest<int>;

public sealed class MarkAllNotificationsReadCommandHandler
    : IRequestHandler<MarkAllNotificationsReadCommand, int>
{
    private readonly IAppDbContext _db;

    public MarkAllNotificationsReadCommandHandler(IAppDbContext db) => _db = db;

    public async Task<int> Handle(MarkAllNotificationsReadCommand req, CancellationToken ct)
    {
        var unread = await _db.Notifications
            .Where(n => n.RecipientUserId == req.RecipientUserId && n.ReadAt == null)
            .ToListAsync(ct);

        var now = DateTimeOffset.UtcNow;
        foreach (var n in unread)
        {
            n.ReadAt = now;
            n.Status = "read";
        }

        await _db.SaveChangesAsync(ct);
        return unread.Count;
    }
}

// ── SendNotificationCommand ────────────────────────────────────────────────────
// Workflow:
//  1. Optionally resolve template by trigger_code (if TriggerCode is provided).
//  2. Render subject/body using the resolved template (or raw subject/body).
//  3. Keep the channels (trigger config, or in_app by default) the recipient's preferences allow.
//  4. Persist core.notification + one core.notification_delivery per allowed channel
//     (none allowed → status 'cancelled', no delivery, no outbox event).
//  5. Persist outbox_event for reliable async dispatch (Hangfire/background worker picks up).

public record SendNotificationCommand(
    Guid CorporationId,
    Guid RecipientUserId,
    /// <summary>If provided, trigger config + template are resolved automatically.</summary>
    string? TriggerCode,
    /// <summary>Template variables for body interpolation (JSON-serialisable).</summary>
    string Payload = "{}",
    /// <summary>Fallback subject when no template is found.</summary>
    string? SubjectOverride = null,
    /// <summary>Fallback body when no template is found.</summary>
    string? BodyOverride = null,
    Guid? CategoryId = null) : IRequest<Guid>;

public class SendNotificationCommandValidator : AbstractValidator<SendNotificationCommand>
{
    public SendNotificationCommandValidator()
    {
        RuleFor(x => x.CorporationId).NotEmpty();
        RuleFor(x => x.RecipientUserId).NotEmpty();
        RuleFor(x => x).Must(x =>
            !string.IsNullOrWhiteSpace(x.TriggerCode) ||
            !string.IsNullOrWhiteSpace(x.BodyOverride))
            .WithKey(MsgKeys.Validation.AtLeastOneOf, Msg.FieldList("TriggerCode", "BodyOverride"));
    }
}

public sealed class SendNotificationCommandHandler
    : IRequestHandler<SendNotificationCommand, Guid>
{
    private readonly IAppDbContext _db;

    public SendNotificationCommandHandler(IAppDbContext db) => _db = db;

    public async Task<Guid> Handle(SendNotificationCommand req, CancellationToken ct)
    {
        string? subject = req.SubjectOverride;
        string body = req.BodyOverride ?? string.Empty;
        Guid? templateId = null;
        Guid? categoryId = req.CategoryId;
        var deliveryChannelIds = new List<Guid?>();

        // 1. Resolve trigger config and template (if trigger code provided)
        if (!string.IsNullOrWhiteSpace(req.TriggerCode))
        {
            var triggerConfig = await _db.NotificationTriggerConfigs
                .AsNoTracking()
                .Include(c => c.Channels)
                .Include(c => c.Template)
                    .ThenInclude(t => t!.Translations)
                .Where(c => c.TriggerCode == req.TriggerCode && c.IsActive
                         && (c.CorporationId == null || c.CorporationId == req.CorporationId))
                // Tenant override wins over the platform default (NULL). Not ORDER BY corporation_id DESC:
                // PostgreSQL sorts NULLs first in DESC, which would pick the platform row.
                .OrderBy(c => c.CorporationId == null)
                .FirstOrDefaultAsync(ct);

            if (triggerConfig?.Template is not null)
            {
                templateId = triggerConfig.Template.Id;
                categoryId ??= triggerConfig.Template.CategoryId;

                // Prefer 'tr' locale, fallback to 'en', fallback to any
                var translation = triggerConfig.Template.Translations
                    .OrderBy(t => t.Locale == "tr" ? 0 : t.Locale == "en" ? 1 : 2)
                    .FirstOrDefault();

                if (translation is not null)
                {
                    subject = translation.Subject ?? subject;
                    body    = translation.Body;
                }
            }

            if (triggerConfig is not null)
                deliveryChannelIds.AddRange(triggerConfig.Channels.Select(ch => (Guid?)ch.ChannelId));
        }

        // Body is required — use override if template resolution produced nothing
        if (string.IsNullOrWhiteSpace(body))
            body = req.BodyOverride ?? throw new BusinessRuleViolationException(MsgKeys.Rule.NotificationBodyUnresolved);

        // Template variables ({{studentName}} …) come from the payload.
        subject = NotificationTemplateRenderer.Render(subject, req.Payload);
        body    = NotificationTemplateRenderer.Render(body, req.Payload) ?? body;

        // 2. Channels: trigger config, or in_app by default. Each is kept only if the recipient's
        //    preference (core.notification_preference) allows it for this category.
        if (!deliveryChannelIds.Any())
        {
            var inAppId = await NotificationChannelRules.InAppChannelIds(_db)
                .OrderBy(id => id)
                .Select(id => (Guid?)id)
                .FirstOrDefaultAsync(ct);
            deliveryChannelIds.Add(inAppId);
        }

        var prefs = await _db.NotificationPreferences.AsNoTracking()
            .Where(p => p.UserId == req.RecipientUserId && p.CorporationId == req.CorporationId)
            .ToListAsync(ct);
        var allowedChannelIds = deliveryChannelIds
            .Distinct()
            .Where(ch => NotificationChannelRules.IsEnabled(prefs, categoryId, ch))
            .ToList();

        // 3. Persist notification. Every channel turned off → kept as 'cancelled' (not delivered, not in the inbox).
        var notification = new AppNotification
        {
            CorporationId   = req.CorporationId,
            TemplateId      = templateId,
            CategoryId      = categoryId,
            RecipientUserId = req.RecipientUserId,
            Subject         = subject,
            Body            = body,
            Payload         = req.Payload,
            Status          = allowedChannelIds.Count == 0 ? "cancelled" : "pending"
        };
        _db.Notifications.Add(notification);

        if (allowedChannelIds.Count == 0)
        {
            await _db.SaveChangesAsync(ct);
            return notification.Id;
        }

        foreach (var channelId in allowedChannelIds)
        {
            _db.NotificationDeliveries.Add(new NotificationDelivery
            {
                NotificationId = notification.Id,
                ChannelId      = channelId,
                Status         = "queued"
            });
        }

        // 4. Outbox event for reliable async dispatch
        _db.OutboxEvents.Add(new OutboxEvent
        {
            AggregateType = "Notification",
            AggregateId   = notification.Id,
            EventType     = "NotificationQueued",
            Payload       = System.Text.Json.JsonSerializer.Serialize(new
            {
                NotificationId  = notification.Id,
                CorporationId   = req.CorporationId,
                RecipientUserId = req.RecipientUserId,
                TriggerCode     = req.TriggerCode
            }),
            CorporationId = req.CorporationId
        });

        await _db.SaveChangesAsync(ct);
        return notification.Id;
    }
}
