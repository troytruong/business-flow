using CmsBlazor.BusinessCommands.BackOffice.Files.Interfaces.Queries;
using CmsBlazor.BusinessCommands.BackOffice.Files.Models.Enums;
using CmsBlazor.BusinessCommands.BackOffice.Files.Models.Responses;
using CmsBlazor.BusinessCommands.BackOffice.Files.Models.Responses.DTOs;
using CmsBlazor.BusinessCommands.BackOffice.Files.Models.Responses.DTOs.Transformations;
using CmsBlazor.Core.Abstracts;
using CmsBlazor.Database.BackOfficeIdentity.Entities;
using CmsBlazor.DataExecutionQueries.ExecutionQueries.QueryExtensions;
using CmsBlazor.DataExecutionQueries.UnitOfWorks.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace CmsBlazor.BusinessCommands.BackOffice.Files.QueryHandlers;

public class GetFileByIdQueryHandler :
    BaseHandler<FileItemResult, FileResponse>,
    IRequestHandler<GetFileByIdQuery, FileResponse>
{
    private readonly ICmsUnitOfWork<BackOfficeIdentityEntity> _unitOfWork;
    private readonly ILogger<GetFileByIdQueryHandler> _logger;

    public GetFileByIdQueryHandler(
        IServiceProvider serviceProvider,
        ICmsUnitOfWork<BackOfficeIdentityEntity> unitOfWork,
        ILogger<GetFileByIdQueryHandler> logger) : base(serviceProvider)
    {
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    public async Task<FileResponse> Handle(GetFileByIdQuery query, CancellationToken cancellationToken)
    {
        try
        {
            var entity = await _unitOfWork.FileRepository.Query
                .AsNoTracking()
                .QueryById(query.Id)
                .FirstAsync(cancellationToken); // it exists -- its validation handler checked

            return await ToResponseAsync(entity.ToItemResult());
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while handling GetFileByIdQuery for {FileId}", query.Id);
            return Response.Fail("An error occurred while processing the request.", FileCommandHandlerErrorCodes.InternalError);
        }
    }
}
