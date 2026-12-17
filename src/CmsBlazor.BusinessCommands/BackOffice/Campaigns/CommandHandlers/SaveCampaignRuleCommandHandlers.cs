using CmsBlazor.BusinessCommands.BackOffice.Campaigns.Interfaces.Commands;
using CmsBlazor.BusinessCommands.BackOffice.Campaigns.Models.Enums;
using CmsBlazor.BusinessCommands.BackOffice.Campaigns.Models.Responses;
using CmsBlazor.BusinessCommands.BackOffice.Campaigns.Triggers;
using CmsBlazor.BusinessCommands.BackOffice.Campaigns.Validations;
using CmsBlazor.BusinessCommands.Extensions;
using CmsBlazor.Database.BackOfficeIdentity.Entities;
using CmsBlazor.Database.Cms.Entities;
using CmsBlazor.Database.Cms.Enums;
using CmsBlazor.DataExecutionQueries.UnitOfWorks.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace CmsBlazor.BusinessCommands.BackOffice.Campaigns.CommandHandlers;

// A rule is saved WHOLE -- its trigger, priority, conditions and reward events together -- and only
// on a Draft: once a campaign is Active consumers qualify on its rules, so they're locked (clone the
// campaign to change them). Conditions are stored normalised against CampaignConditionCatalogue and
// the trigger's definition (CampaignRuleWrites). Each answers with the whole campaign.
public class CreateCampaignRuleCommandHandler :
    CampaignCommandHandlerBase,
    IRequestHandler<CreateCampaignRuleCommand, CampaignResponse>
{
    private readonly CampaignTriggerRegistry _triggers;
    private readonly ILogger<CreateCampaignRuleCommandHandler> _logger;

    public CreateCampaignRuleCommandHandler(
        IServiceProvider serviceProvider,
        ICmsUnitOfWork<BackOfficeIdentityEntity> unitOfWork,
        CampaignTriggerRegistry triggers,
        ILogger<CreateCampaignRuleCommandHandler> logger)
        : base(serviceProvider, unitOfWork)
    {
        _triggers = triggers;
        _logger = logger;
    }

    public async Task<CampaignResponse> Handle(CreateCampaignRuleCommand command, CancellationToken cancellationToken)
    {
        // Validated before it gets here: annotations on the request (trigger, conditions, reward events),
        // CreateCampaignRuleCommandValidationHandler (a Draft campaign, a free priority).
        try
        {
            var conditions = command.Request.ToConditionEntities(_triggers);
            var rewardEvents = command.Request.ToRewardEventEntities();
            try
            {
                await _unitOfWork.ExecuteInTransactionAsync(async (uow, ct) =>
                {
                    await uow.CampaignRuleRepository.AddWithChildrenAsync(
                        new CampaignRuleEntity
                        {
                            CampaignId = command.CampaignId,
                            Name = command.Request.Name.Trim(),
                            TriggerType = command.Request.TriggerType,
                            Priority = command.Request.Priority
                        },
                        conditions,
                        rewardEvents);
                    await uow.SaveChangesAsync(ct);
                }, cancellationToken);
            }
            catch (Exception ex) when (ex.Has<DbUpdateException>())
            {
                return Response.Fail(CampaignRuleWrites.PriorityTaken(command.Request.Priority), CampaignCommandHandlerErrorCodes.ValidationFailed);
            }

            return await ToResponseAsync(CampaignItem(command.CampaignId), cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while handling CreateCampaignRuleCommand for campaign {CampaignId}", command.CampaignId);
            return Response.Fail("An error occurred while processing the request.", CampaignCommandHandlerErrorCodes.InternalError);
        }
    }
}

// Replaces the rule's conditions and reward events with the ones sent (Drafts only, so no redemption
// points at them yet).
public class UpdateCampaignRuleCommandHandler :
    CampaignCommandHandlerBase,
    IRequestHandler<UpdateCampaignRuleCommand, CampaignResponse>
{
    private readonly CampaignTriggerRegistry _triggers;
    private readonly ILogger<UpdateCampaignRuleCommandHandler> _logger;

    public UpdateCampaignRuleCommandHandler(
        IServiceProvider serviceProvider,
        ICmsUnitOfWork<BackOfficeIdentityEntity> unitOfWork,
        CampaignTriggerRegistry triggers,
        ILogger<UpdateCampaignRuleCommandHandler> logger)
        : base(serviceProvider, unitOfWork)
    {
        _triggers = triggers;
        _logger = logger;
    }

    public async Task<CampaignResponse> Handle(UpdateCampaignRuleCommand command, CancellationToken cancellationToken)
    {
        // Validated before it gets here: annotations on the request (trigger, conditions, reward events),
        // UpdateCampaignRuleCommandValidationHandler (the rule is in that campaign, a Draft; a free priority).
        try
        {
            var rule = await _unitOfWork.CampaignRuleRepository.Query.FirstAsync(r => r.Id == command.RuleId, cancellationToken);
            var conditions = command.Request.ToConditionEntities(_triggers);
            var rewardEvents = command.Request.ToRewardEventEntities();
            try
            {
                await _unitOfWork.ExecuteInTransactionAsync(async (uow, ct) =>
                {
                    await uow.CampaignRuleConditionRepository.Query.Where(c => c.RuleId == rule.Id).ExecuteDeleteAsync(ct);
                    await uow.CampaignRewardEventRepository.Query.Where(e => e.RuleId == rule.Id).ExecuteDeleteAsync(ct);

                    rule.Name = command.Request.Name.Trim();
                    rule.TriggerType = command.Request.TriggerType;
                    rule.Priority = command.Request.Priority;
                    await uow.CampaignRuleRepository.AddChildrenAsync(rule.Id, conditions, rewardEvents);
                    await uow.SaveChangesAsync(ct);
                }, cancellationToken);
            }
            catch (Exception ex) when (ex.Has<DbUpdateException>())
            {
                return Response.Fail(CampaignRuleWrites.PriorityTaken(command.Request.Priority), CampaignCommandHandlerErrorCodes.ValidationFailed);
            }

            return await ToResponseAsync(CampaignItem(command.CampaignId), cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while handling UpdateCampaignRuleCommand for rule {RuleId}", command.RuleId);
            return Response.Fail("An error occurred while processing the request.", CampaignCommandHandlerErrorCodes.InternalError);
        }
    }
}

// Drafts only; its conditions and reward events go with it (cascade).
public class DeleteCampaignRuleCommandHandler :
    CampaignCommandHandlerBase,
    IRequestHandler<DeleteCampaignRuleCommand, CampaignResponse>
{
    private readonly ILogger<DeleteCampaignRuleCommandHandler> _logger;

    public DeleteCampaignRuleCommandHandler(
        IServiceProvider serviceProvider,
        ICmsUnitOfWork<BackOfficeIdentityEntity> unitOfWork,
        ILogger<DeleteCampaignRuleCommandHandler> logger)
        : base(serviceProvider, unitOfWork)
    {
        _logger = logger;
    }

    public async Task<CampaignResponse> Handle(DeleteCampaignRuleCommand command, CancellationToken cancellationToken)
    {
        try
        {
            // The rule is in that campaign, a Draft -- DeleteCampaignRuleCommandValidationHandler checked;
            // the delete is conditional on that still holding.
            await _unitOfWork.CampaignRuleRepository.Query
                .Where(r => r.Id == command.RuleId && r.Campaign.Status == CampaignStatus.Draft)
                .ExecuteDeleteAsync(cancellationToken);

            return await ToResponseAsync(CampaignItem(command.CampaignId), cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while handling DeleteCampaignRuleCommand for rule {RuleId}", command.RuleId);
            return Response.Fail("An error occurred while processing the request.", CampaignCommandHandlerErrorCodes.InternalError);
        }
    }
}
