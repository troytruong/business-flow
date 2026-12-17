using CmsBlazor.BusinessCommands.BackOffice.NDISSupportCategories.Interfaces.Commands;
using CmsBlazor.BusinessCommands.BackOffice.NDISSupportCategories.Models.Enums;
using CmsBlazor.BusinessCommands.BackOffice.NDISSupportCategories.Models.Responses;
using CmsBlazor.BusinessCommands.BackOffice.NDISSupportCategories.Models.Responses.DTOs;
using CmsBlazor.Core.Abstracts;
using CmsBlazor.Database.BackOfficeIdentity.Entities;
using CmsBlazor.DataExecutionQueries.ExecutionQueries.QueryExtensions;
using CmsBlazor.DataExecutionQueries.UnitOfWorks.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace CmsBlazor.BusinessCommands.BackOffice.NDISSupportCategories.CommandHandlers;

public class DeleteNDISSupportCategoryCommandHandler :
    BaseHandler<NDISSupportCategoryItemResult, NDISSupportCategoryResponse>,
    IRequestHandler<DeleteNDISSupportCategoryCommand, NDISSupportCategoryResponse>
{
    private readonly ICmsUnitOfWork<BackOfficeIdentityEntity> _unitOfWork;
    private readonly ILogger<DeleteNDISSupportCategoryCommandHandler> _logger;

    public DeleteNDISSupportCategoryCommandHandler(
        IServiceProvider serviceProvider,
        ICmsUnitOfWork<BackOfficeIdentityEntity> unitOfWork,
        ILogger<DeleteNDISSupportCategoryCommandHandler> logger)
        : base(serviceProvider)
    {
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    public async Task<NDISSupportCategoryResponse> Handle(DeleteNDISSupportCategoryCommand command, CancellationToken cancellationToken)
    {
        var entity = await _unitOfWork.NDISSupportCategoryRepository.Query
            .QueryById(command.Id)
            .FirstAsync(cancellationToken); // it exists -- its validation handler checked

        try
        {
            return await _unitOfWork.ExecuteInTransactionAsync(async (uow, ct) =>
            {
                await uow.NDISSupportCategoryRepository.RemoveAsync(entity);
                await uow.SaveChangesAsync(ct);
                return Response.Ok("Support category deleted successfully.");
            }, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "An error occurred while deleting the support category with ID {Id}.", command.Id);
            return Response.Fail("An error occurred while deleting the support category.", NDISSupportCategoryCommandHandlerErrorCodes.DeletionFailed);
        }
    }
}
