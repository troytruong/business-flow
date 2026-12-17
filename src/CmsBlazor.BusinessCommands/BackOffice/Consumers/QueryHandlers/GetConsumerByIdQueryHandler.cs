using CmsBlazor.BusinessCommands.BackOffice.Consumers.Interfaces.Queries;
using CmsBlazor.BusinessCommands.BackOffice.Consumers.Models.Enums;
using CmsBlazor.BusinessCommands.BackOffice.Consumers.Models.Responses;
using CmsBlazor.BusinessCommands.BackOffice.Consumers.Models.Responses.DTOs;
using CmsBlazor.Core.Abstracts;
using CmsBlazor.Database.BackOfficeIdentity.Entities;
using CmsBlazor.DataExecutionQueries.ExecutionQueries.QueryExtensions;
using CmsBlazor.DataExecutionQueries.UnitOfWorks.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace CmsBlazor.BusinessCommands.BackOffice.Consumers.QueryHandlers;

public class GetConsumerByIdQueryHandler :
    BaseHandler<ConsumerItemResult, ConsumerResponse>,
    IRequestHandler<GetConsumerByIdQuery, ConsumerResponse>
{
    private readonly IConsumerUnitOfWork<BackOfficeIdentityEntity> _unitOfWork;
    private readonly ILogger<GetConsumerByIdQueryHandler> _logger;

    public GetConsumerByIdQueryHandler(
        IServiceProvider serviceProvider,
        IConsumerUnitOfWork<BackOfficeIdentityEntity> unitOfWork,
        ILogger<GetConsumerByIdQueryHandler> logger)
        : base(serviceProvider)
    {
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    public async Task<ConsumerResponse> Handle(GetConsumerByIdQuery query, CancellationToken cancellationToken)
    {
        try
        {
            var consumer = await _unitOfWork.ConsumerRepository.Query
                .AsNoTracking()
                .Include(u => u.Roles)
                .Include(u => u.Consents)
                .QueryById(query.Id)
                .Where(u => !u.IsDeleted)
                .FirstAsync(cancellationToken); // it exists -- its validation handler checked

            var itemResult = new ConsumerItemResult
            {
                Id = consumer.Id,
                ClientId = consumer.ClientId,
                FullName = consumer.FullName,
                Email = consumer.Email ?? string.Empty,
                UserName = consumer.UserName ?? string.Empty,
                IsDeleted = consumer.IsDeleted,
                MustChangePassword = consumer.MustChangePassword,
                Role = consumer.Roles.Select(r => r.Name).FirstOrDefault() ?? string.Empty,
                Consents = consumer.Consents.Select(c => new ConsumerConsentSummaryItemResult
                {
                    ConsentType = c.ConsentType.ToString(),
                    Status = c.Status.ToString(),
                    InteractionDate = c.InteractionDate,
                    LastUpdatedDate = c.ModifiedDate ?? c.CreatedDate
                }).ToList(),
                CreatedDate = consumer.CreatedDate,
                ModifiedDate = consumer.ModifiedDate
            };

            return await ToResponseAsync(itemResult);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while handling GetConsumerByIdQuery for {ConsumerId}", query.Id);
            return Response.Fail("An error occurred while processing the request.", ConsumerCommandHandlerErrorCodes.InternalError);
        }
    }
}
