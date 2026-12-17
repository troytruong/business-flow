using CmsBlazor.BusinessCommands.BackOffice.NDISSupportCategories.Interfaces.Commands;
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

namespace CmsBlazor.BusinessCommands.BackOffice.NDISSupportCategories.CommandHandlers;

public class UpdateNDISSupportCategoryCommandHandler :
    BaseHandler<NDISSupportCategoryItemResult, NDISSupportCategoryResponse>,
    IRequestHandler<UpdateNDISSupportCategoryCommand, NDISSupportCategoryResponse>
{
    private readonly ICmsUnitOfWork<BackOfficeIdentityEntity> _unitOfWork;
    private readonly ILogger<UpdateNDISSupportCategoryCommandHandler> _logger;

    public UpdateNDISSupportCategoryCommandHandler(
        IServiceProvider serviceProvider,
        ICmsUnitOfWork<BackOfficeIdentityEntity> unitOfWork,
        ILogger<UpdateNDISSupportCategoryCommandHandler> logger)
        : base(serviceProvider)
    {
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    public async Task<NDISSupportCategoryResponse> Handle(UpdateNDISSupportCategoryCommand command, CancellationToken cancellationToken)
    {
        var entity = await _unitOfWork.NDISSupportCategoryRepository.Query
            .Include(e => e.NDISSupportBudgetType)
            .QueryById(command.Id)
            .FirstAsync(cancellationToken); // it exists -- its validation handler checked

        try
        {
            return await _unitOfWork.ExecuteInTransactionAsync(async (uow, ct) =>
            {
                entity.SupportCategoryNumber = command.Request.SupportCategoryNumber;
                entity.SupportCategoryName = command.Request.SupportCategoryName;
                entity.SupportCategoryNamePace = command.Request.SupportCategoryNamePace;

                await uow.SaveChangesAsync(ct);

                return await ToResponseAsync(entity.ToItemResult());
            }, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while handling UpdateNDISSupportCategoryCommand for {Id}", command.Id);
            return Response.Fail("An error occurred while processing the request.", NDISSupportCategoryCommandHandlerErrorCodes.InternalError);
        }
    }
}
