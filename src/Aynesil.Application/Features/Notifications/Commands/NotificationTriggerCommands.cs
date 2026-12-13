using Aynesil.Application.Common.Exceptions;
using Aynesil.Domain.Common;
using Aynesil.Application.Common.Interfaces;
using Aynesil.Application.Common.Validation;
using Aynesil.Application.Features.Notifications.Dtos;
using Aynesil.Domain.Modules.Core.Entities;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Aynesil.Application.Features.Notifications.Commands;

// ── UpsertNotificationTriggerConfigCommand ────────────────────────────────────
// Create or update a trigger config for (corporation_id, trigger_code).
// ChannelIds: list of ref_value(notification_channel) IDs — replaces existing channels.

public record UpsertNotificationTriggerConfigCommand(
    string TriggerCode,
    Guid? TemplateId,
    int OffsetMinutes,
    bool IsActive,
    IReadOnlyList<Guid> ChannelIds) : IRequest<NotificationTriggerConfigDto>;

public class UpsertNotificationTriggerConfigCommandValidator
    : AbstractValidator<UpsertNotificationTriggerConfigCommand>
{
    public UpsertNotificationTriggerConfigCommandValidator()
    {
        RuleFor(x => x.TriggerCode).NotEmpty().MaximumLength(100);
    }
}

public sealed class UpsertNotificationTriggerConfigCommandHandler
    : IRequestHandler<UpsertNotificationTriggerConfigCommand, NotificationTriggerConfigDto>
{
    private readonly IAppDbContext _db;
    private readonly ICurrentUserService _currentUser;
    private readonly ITenantContext _tenant;

    public UpsertNotificationTriggerConfigCommandHandler(IAppDbContext db, ITenantContext tenant, ICurrentUserService currentUser)
    {
        _currentUser = currentUser;
        _db = db;
        _tenant = tenant;
    }

    public async Task<NotificationTriggerConfigDto> Handle(
        UpsertNotificationTriggerConfigCommand req, CancellationToken ct)
    {
        var corporationId = _tenant.RequireCorporationId();

        var config = await _db.NotificationTriggerConfigs
            .Include(c => c.Channels)
            .FirstOrDefaultAsync(c =>
                c.TriggerCode == req.TriggerCode &&
                c.CorporationId == corporationId, ct);

        if (config is null)
        {
            config = NotificationTriggerConfig.Create(
                req.TriggerCode, req.TemplateId, req.OffsetMinutes,
                corporationId, _currentUser.UserId);
            _db.NotificationTriggerConfigs.Add(config);
            if (!req.IsActive) config.Deactivate();   // Create always starts active
        }
        else
        {
            config.Update(req.TemplateId, req.OffsetMinutes, req.IsActive);

            // Replace channels
            foreach (var ch in config.Channels.ToList())
                _db.NotificationTriggerChannels.Remove(ch);
        }

        foreach (var channelId in req.ChannelIds.Distinct())
        {
            _db.NotificationTriggerChannels.Add(
                NotificationTriggerChannel.Create(config.Id, channelId));
        }

        await _db.SaveChangesAsync(ct);

        return new NotificationTriggerConfigDto(
            config.Id, config.CorporationId, config.TriggerCode,
            config.TemplateId, null,
            config.OffsetMinutes, config.IsActive,
            req.ChannelIds.ToList(),
            config.UpdatedAt, config.RowVersion);
    }
}

// ── SetNotificationTriggerActiveCommand ───────────────────────────────────────
// Pause / resume one of the tenant's own triggers without touching template, timing or channels.
// A paused trigger sends nothing (e.g. SessionReminderJob skips the tenant); resuming picks up again,
// reminders whose time passed within SessionReminderJob.Lookback are still sent.

public record SetNotificationTriggerActiveCommand(Guid Id, bool IsActive) : IRequest<NotificationTriggerConfigListItemDto>;

public sealed class SetNotificationTriggerActiveCommandHandler
    : IRequestHandler<SetNotificationTriggerActiveCommand, NotificationTriggerConfigListItemDto>
{
    private readonly IAppDbContext _db;
    private readonly ITenantContext _tenant;

    public SetNotificationTriggerActiveCommandHandler(IAppDbContext db, ITenantContext tenant)
    {
        _db = db;
        _tenant = tenant;
    }

    public async Task<NotificationTriggerConfigListItemDto> Handle(SetNotificationTriggerActiveCommand req, CancellationToken ct)
    {
        var corporationId = _tenant.RequireCorporationId();

        var config = await _db.NotificationTriggerConfigs
            .Include(c => c.Template)
            .Include(c => c.Channels)
            .FirstOrDefaultAsync(c => c.Id == req.Id, ct)
            ?? throw new NotFoundException(MsgKeys.Error.NotFound, new EnumValue("Entity", "NotificationTriggerConfig"));
        // Platform default rows (corporation_id IS NULL) are shared by every tenant and are not paused here.
        TenantOwnership.EnsureWritable(config.CorporationId, corporationId, "NotificationTriggerConfig");

        if (config.IsActive != req.IsActive)
        {
            if (req.IsActive) config.Activate(); else config.Deactivate();
            await _db.SaveChangesAsync(ct);
        }

        return new NotificationTriggerConfigListItemDto(
            config.Id, config.CorporationId, config.TriggerCode, config.Template?.Code,
            config.OffsetMinutes, config.IsActive, config.Channels.Count);
    }
}

// ── DeleteNotificationTriggerConfigCommand ────────────────────────────────────

public record DeleteNotificationTriggerConfigCommand(Guid Id) : IRequest;

public sealed class DeleteNotificationTriggerConfigCommandHandler
    : IRequestHandler<DeleteNotificationTriggerConfigCommand>
{
    private readonly IAppDbContext _db;
    private readonly ITenantContext _tenant;

    public DeleteNotificationTriggerConfigCommandHandler(IAppDbContext db, ITenantContext tenant)
    {
        _db = db;
        _tenant = tenant;
    }

    public async Task Handle(DeleteNotificationTriggerConfigCommand req, CancellationToken ct)
    {
        var corporationId = _tenant.RequireCorporationId();

        var config = await _db.NotificationTriggerConfigs
            .FirstOrDefaultAsync(c => c.Id == req.Id, ct)
            ?? throw new NotFoundException(MsgKeys.Error.NotFound, new EnumValue("Entity", "NotificationTriggerConfig"));
        // Platform default configs (corporation_id IS NULL) apply to every tenant; their channels cascade on delete.
        TenantOwnership.EnsureWritable(config.CorporationId, corporationId, "NotificationTriggerConfig");

        _db.NotificationTriggerConfigs.Remove(config);
        await _db.SaveChangesAsync(ct);
    }
}

// ── UpdateNotificationPreferencesCommand ──────────────────────────────────────

/// <summary>
/// Updates the authenticated user's own preferences. CorporationId and UserId are taken
/// from the request context (JWT), never from the client.
/// </summary>
public record UpdateNotificationPreferencesCommand(
    IReadOnlyList<PreferenceInput> Preferences) : IRequest;

public record PreferenceInput(Guid? CategoryId, Guid? ChannelId, bool IsEnabled);

public class UpdateNotificationPreferencesCommandValidator
    : AbstractValidator<UpdateNotificationPreferencesCommand>
{
    public UpdateNotificationPreferencesCommandValidator()
    {
        RuleFor(x => x.Preferences).NotNull();
    }
}

public sealed class UpdateNotificationPreferencesCommandHandler
    : IRequestHandler<UpdateNotificationPreferencesCommand>
{
    private readonly IAppDbContext _db;
    private readonly ITenantContext _tenant;
    private readonly ICurrentUserService _currentUser;

    public UpdateNotificationPreferencesCommandHandler(
        IAppDbContext db, ITenantContext tenant, ICurrentUserService currentUser)
    {
        _db = db;
        _tenant = tenant;
        _currentUser = currentUser;
    }

    public async Task Handle(UpdateNotificationPreferencesCommand req, CancellationToken ct)
    {
        var corporationId = _tenant.RequireCorporationId();
        var userId = _currentUser.RequireUserId();

        foreach (var pref in req.Preferences)
        {
            var existing = await _db.NotificationPreferences.FirstOrDefaultAsync(
                p => p.UserId == userId
                  && p.CategoryId == pref.CategoryId
                  && p.ChannelId == pref.ChannelId, ct);

            if (existing is null)
            {
                _db.NotificationPreferences.Add(new NotificationPreference
                {
                    CorporationId = corporationId,
                    UserId        = userId,
                    CategoryId    = pref.CategoryId,
                    ChannelId     = pref.ChannelId,
                    IsEnabled     = pref.IsEnabled
                });
            }
            else
            {
                existing.IsEnabled = pref.IsEnabled;
            }
        }

        await _db.SaveChangesAsync(ct);
    }
}
