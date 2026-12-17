using CmsBlazor.Database.ConsumerIdentity.Entities;
using CmsBlazor.Database.Cms.Entities;
using CmsBlazor.Database.ConsumerIdentity.Enums;

namespace CmsBlazor.BusinessCommands.BackOffice.Consumers.Models.Responses.DTOs.Transformations;

public static class ConsumerTransformationExtensions
{
    // Reads entity.Roles in-memory -- accurate only if the caller loaded it (.Include(u => u.Roles)
    // or just added to it, e.g. CreateConsumerCommandHandler/SetConsumerRoleCommandHandler); an
    // entity fetched without that Include exposes its default empty collection, not a DB NULL, so
    // this can't tell "no role" apart from "not loaded" -- every current caller does load it.
    public static ConsumerItemResult ToItemResult(this ConsumerIdentityEntity entity)
    {
        return new ConsumerItemResult
        {
            Id = entity.Id,
            ClientId = entity.ClientId,
            FullName = entity.FullName,
            Email = entity.Email ?? string.Empty,
            UserName = entity.UserName ?? string.Empty,
            IsDeleted = entity.IsDeleted,
            MustChangePassword = entity.MustChangePassword,
            Role = entity.Roles.Select(r => r.Name).FirstOrDefault() ?? string.Empty,
            CreatedDate = entity.CreatedDate,
            ModifiedDate = entity.ModifiedDate
        };
    }

    public static IQueryable<ConsumerItemResult> ToItemResultQueryable(this IQueryable<ConsumerIdentityEntity> queryable)
    {
        return queryable.Select(entity => new ConsumerItemResult
        {
            Id = entity.Id,
            ClientId = entity.ClientId,
            FullName = entity.FullName,
            Email = entity.Email ?? string.Empty,
            UserName = entity.UserName ?? string.Empty,
            IsDeleted = entity.IsDeleted,
            MustChangePassword = entity.MustChangePassword,
            Role = entity.Roles.Select(r => r.Name).FirstOrDefault() ?? string.Empty,
            CreatedDate = entity.CreatedDate,
            ModifiedDate = entity.ModifiedDate
        });
    }

    public static ConsumerCreditItemResult ToItemResult(this CreditEntity entity)
    {
        return new ConsumerCreditItemResult
        {
            Id = entity.Id,
            ConsumerId = entity.OwnerId,
            Balance = entity.Balance,
            Reserved = entity.Reserved,
            Available = entity.Balance - entity.Reserved,
            CreatedDate = entity.CreatedDate,
            ModifiedDate = entity.ModifiedDate
        };
    }

    // One row of a consent type's own history table, as the merged consent history lists it.
    public static ConsumerConsentHistoryItemResult ToConsentHistoryItemResult(this ConsumerConsentHistoryEntityBase history, ConsumerConsentType consentType)
        => new()
        {
            Id = history.Id,
            ConsentType = consentType.ToString(),
            Status = history.Status.ToString(),
            InteractionDate = history.InteractionDate,
            ChangedDate = history.CreatedDate,
            CreatedDate = history.CreatedDate,
            ModifiedDate = history.ModifiedDate
        };
}
