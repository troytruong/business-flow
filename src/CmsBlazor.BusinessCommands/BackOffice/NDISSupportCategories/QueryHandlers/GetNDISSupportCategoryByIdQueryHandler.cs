using CmsBlazor.BusinessCommands.BackOffice.NDISSupportCategories.Interfaces.Queries;
using CmsBlazor.BusinessCommands.BackOffice.NDISSupportCategories.Models.Enums;
using CmsBlazor.BusinessCommands.BackOffice.NDISSupportCategories.Models.Responses;
using CmsBlazor.BusinessCommands.BackOffice.NDISSupportCategories.Models.Responses.DTOs;
using CmsBlazor.BusinessCommands.BackOffice.NDISSupportCategories.Models.Responses.DTOs.Transformations;
using CmsBlazor.Core.Abstracts;
using CmsBlazor.Database.BackOfficeIdentity.Entities;
using CmsBlazor.DataExecutionQueries.ExecutionQueries.QueryExtensions;
using CmsBlazor.DataExecutionQueries.UnitOfWorks.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace CmsBlazor.BusinessCommands.BackOffice.NDISSupportCategories.QueryHandlers;

public class GetNDISSupportCategoryByIdQueryHandler :
    BaseHandler<NDISSupportCategoryItemResult, NDISSupportCategoryResponse>,
    IRequestHandler<GetNDISSupportCategoryByIdQuery, NDISSupportCategoryResponse>
{
    private readonly ICmsUnitOfWork<BackOfficeIdentityEntity> _unitOfWork;
    private readonly ILogger<GetNDISSupportCategoryByIdQueryHandler> _logger;

    public GetNDISSupportCategoryByIdQueryHandler(
        IServiceProvider serviceProvider,
        ICmsUnitOfWork<BackOfficeIdentityEntity> unitOfWork,
        ILogger<GetNDISSupportCategoryByIdQueryHandler> logger) : base(serviceProvider)
    {
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    public async Task<NDISSupportCategoryResponse> Handle(GetNDISSupportCategoryByIdQuery query, CancellationToken cancellationToken)
    {
        try
        {
            var entity = await _unitOfWork.NDISSupportCategoryRepository.Query
                .AsNoTracking()
                .Include(e => e.NDISSupportBudgetType)
                .QueryById(query.Id)
                .FirstAsync(cancellationToken); // it exists -- its validation handler checked

            return await ToResponseAsync(entity.ToItemResult());
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while handling GetNDISSupportCategoryByIdQuery for {Id}", query.Id);
            return Response.Fail("An error occurred while processing the request.", NDISSupportCategoryQueryHandlerErrorCodes.InternalError);
        }
    }
}
