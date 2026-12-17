using CmsBlazor.BusinessCommands.BackOffice.NDISRegistrationGroups.Interfaces.Queries;
using CmsBlazor.BusinessCommands.BackOffice.NDISRegistrationGroups.Models.Enums;
using CmsBlazor.BusinessCommands.BackOffice.NDISRegistrationGroups.Models.Responses;
using CmsBlazor.BusinessCommands.BackOffice.NDISRegistrationGroups.Models.Responses.DTOs;
using CmsBlazor.BusinessCommands.BackOffice.NDISRegistrationGroups.Models.Responses.DTOs.Transformations;
using CmsBlazor.Core.Abstracts;
using CmsBlazor.Database.BackOfficeIdentity.Entities;
using CmsBlazor.DataExecutionQueries.ExecutionQueries.QueryExtensions;
using CmsBlazor.DataExecutionQueries.UnitOfWorks.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace CmsBlazor.BusinessCommands.BackOffice.NDISRegistrationGroups.QueryHandlers;

public class GetNDISRegistrationGroupByIdQueryHandler :
    BaseHandler<NDISRegistrationGroupItemResult, NDISRegistrationGroupResponse>,
    IRequestHandler<GetNDISRegistrationGroupByIdQuery, NDISRegistrationGroupResponse>
{
    private readonly ICmsUnitOfWork<BackOfficeIdentityEntity> _unitOfWork;
    private readonly ILogger<GetNDISRegistrationGroupByIdQueryHandler> _logger;

    public GetNDISRegistrationGroupByIdQueryHandler(
        IServiceProvider serviceProvider,
        ICmsUnitOfWork<BackOfficeIdentityEntity> unitOfWork,
        ILogger<GetNDISRegistrationGroupByIdQueryHandler> logger) : base(serviceProvider)
    {
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    public async Task<NDISRegistrationGroupResponse> Handle(GetNDISRegistrationGroupByIdQuery query, CancellationToken cancellationToken)
    {
        try
        {
            var entity = await _unitOfWork.NDISRegistrationGroupRepository.Query
                .AsNoTracking()
                .QueryById(query.Id)
                .FirstAsync(cancellationToken); // it exists -- its validation handler checked

            return await ToResponseAsync(entity.ToItemResult());
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while handling GetNDISRegistrationGroupByIdQuery for {Id}", query.Id);
            return Response.Fail("An error occurred while processing the request.", NDISRegistrationGroupQueryHandlerErrorCodes.InternalError);
        }
    }
}
