using CmsBlazor.BusinessCommands.BackOffice.NDISSupportCatalogueImports.Interfaces.Queries;
using CmsBlazor.BusinessCommands.BackOffice.NDISSupportCatalogueImports.Models.Enums;
using CmsBlazor.BusinessCommands.BackOffice.NDISSupportCatalogueImports.Models.Responses;
using CmsBlazor.BusinessCommands.BackOffice.NDISSupportCatalogueImports.Models.Responses.DTOs;
using CmsBlazor.BusinessCommands.BackOffice.NDISSupportCatalogueImports.Models.Responses.DTOs.Transformations;
using CmsBlazor.Core.Abstracts;
using CmsBlazor.Database.BackOfficeIdentity.Entities;
using CmsBlazor.DataExecutionQueries.ExecutionQueries.QueryExtensions;
using CmsBlazor.DataExecutionQueries.UnitOfWorks.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace CmsBlazor.BusinessCommands.BackOffice.NDISSupportCatalogueImports.QueryHandlers;

public class GetNDISSupportCatalogueImportByIdQueryHandler :
    BaseHandler<NDISSupportCatalogueImportItemResult, NDISSupportCatalogueImportResponse>,
    IRequestHandler<GetNDISSupportCatalogueImportByIdQuery, NDISSupportCatalogueImportResponse>
{
    private readonly ICmsUnitOfWork<BackOfficeIdentityEntity> _unitOfWork;
    private readonly ILogger<GetNDISSupportCatalogueImportByIdQueryHandler> _logger;

    public GetNDISSupportCatalogueImportByIdQueryHandler(
        IServiceProvider serviceProvider,
        ICmsUnitOfWork<BackOfficeIdentityEntity> unitOfWork,
        ILogger<GetNDISSupportCatalogueImportByIdQueryHandler> logger) : base(serviceProvider)
    {
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    public async Task<NDISSupportCatalogueImportResponse> Handle(GetNDISSupportCatalogueImportByIdQuery query, CancellationToken cancellationToken)
    {
        try
        {
            var entity = await _unitOfWork.NDISSupportCatalogueImportRepository.Query
                .AsNoTracking()
                .QueryById(query.Id)
                .FirstAsync(cancellationToken); // it exists -- its validation handler checked

            return await ToResponseAsync(entity.ToItemResult());
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while handling GetNDISSupportCatalogueImportByIdQuery for {Id}", query.Id);
            return Response.Fail("An error occurred while processing the request.", NDISSupportCatalogueImportQueryHandlerErrorCodes.InternalError);
        }
    }
}
