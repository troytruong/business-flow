using CmsBlazor.BusinessCommands.BackOffice.Consumers.Interfaces.Queries;
using CmsBlazor.BusinessCommands.BackOffice.Consumers.Models.Enums;
using CmsBlazor.BusinessCommands.BackOffice.Consumers.Models.Responses;
using CmsBlazor.BusinessCommands.BackOffice.Consumers.Models.Responses.DTOs;
using CmsBlazor.BusinessCommands.BackOffice.Consumers.Models.Responses.DTOs.Transformations;
using CmsBlazor.Core.Abstracts;
using CmsBlazor.Database.BackOfficeIdentity.Entities;
using CmsBlazor.Database.Cms.Enums;
using CmsBlazor.DataExecutionQueries.UnitOfWorks.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace CmsBlazor.BusinessCommands.BackOffice.Consumers.QueryHandlers;

public class GetConsumerCreditQueryHandler :
    BaseHandler<ConsumerCreditItemResult, ConsumerCreditResponse>,
    IRequestHandler<GetConsumerCreditQuery, ConsumerCreditResponse>
{
    private readonly ICmsUnitOfWork<BackOfficeIdentityEntity> _unitOfWork;
    private readonly IConsumerUnitOfWork<BackOfficeIdentityEntity> _consumerUnitOfWork;
    private readonly ILogger<GetConsumerCreditQueryHandler> _logger;

    public GetConsumerCreditQueryHandler(
        IServiceProvider serviceProvider,
        ICmsUnitOfWork<BackOfficeIdentityEntity> unitOfWork,
        IConsumerUnitOfWork<BackOfficeIdentityEntity> consumerUnitOfWork,
        ILogger<GetConsumerCreditQueryHandler> logger)
        : base(serviceProvider)
    {
        _unitOfWork = unitOfWork;
        _consumerUnitOfWork = consumerUnitOfWork;
        _logger = logger;
    }

    public async Task<ConsumerCreditResponse> Handle(GetConsumerCreditQuery query, CancellationToken cancellationToken)
    {
        try
        {
            var credit = await _unitOfWork.CreditRepository.Query
                .AsNoTracking()
                .FirstOrDefaultAsync(c => c.OwnerId == query.ConsumerId && c.OwnerType == PartyType.Consumer, cancellationToken);

            // A consumer who has never had a credit transaction still gets a 200 with Balance 0,
            // not a 404 -- "zero credits" is a normal state, not an error, same reasoning as
            // GetConsumerConsentHistoryQueryHandler returning an empty list rather than 404 for a
            // consumer with no consent history yet.
            var itemResult = credit == null
                ? new ConsumerCreditItemResult { ConsumerId = query.ConsumerId, Balance = 0m }
                : credit.ToItemResult();

            return await ToResponseAsync(itemResult);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while handling GetConsumerCreditQuery for {ConsumerId}", query.ConsumerId);
            return Response.Fail("An error occurred while processing the request.", ConsumerCommandHandlerErrorCodes.InternalError);
        }
    }
}
