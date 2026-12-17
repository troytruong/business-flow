using CmsBlazor.BusinessCommands.BackOffice.Pages.Interfaces.Commands;
using CmsBlazor.BusinessCommands.BackOffice.Pages.Models.Responses;
using CmsBlazor.DataExecutionQueries.UnitOfWorks.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;
using CmsBlazor.BusinessCommands.BackOffice.Pages.Models.Responses.DTOs;
using CmsBlazor.BusinessCommands.BackOffice.Pages.Models.Responses.DTOs.Transformations;
using CmsBlazor.BusinessCommands.BackOffice.Pages.Models.Enums;
using Microsoft.Extensions.Logging;
using CmsBlazor.BusinessCommands.BackOffice.Pages.Models.Requests.Transformations;
using CmsBlazor.Core.Abstracts;
using CmsBlazor.Database.BackOfficeIdentity.Entities;
using CmsBlazor.DataExecutionQueries.ExecutionQueries.QueryExtensions;

namespace CmsBlazor.BusinessCommands.BackOffice.Pages.CommandHandlers;

public class UpdatePageCommandHandler : 
BaseHandler<PageItemResult, PageResponse>, 
IRequestHandler<UpdatePageCommand, PageResponse>
{
    private readonly ICmsUnitOfWork<BackOfficeIdentityEntity> _unitOfWork;
    private readonly ILogger<UpdatePageCommandHandler> _logger;

    public UpdatePageCommandHandler(
        IServiceProvider serviceProvider,
        ICmsUnitOfWork<BackOfficeIdentityEntity> unitOfWork, 
        ILogger<UpdatePageCommandHandler> logger)
        : base(serviceProvider)
    {
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    public async Task<PageResponse> Handle(UpdatePageCommand command, CancellationToken cancellationToken)
    {
        try
        {
            // It exists -- UpdatePageCommandValidationHandler checked.
            var entity = await _unitOfWork.PageRepository
                                        .Query
                                        .QueryById(command.Id)
                                        .FirstAsync(cancellationToken);

            return await _unitOfWork.ExecuteInTransactionAsync(async (uow, ct) =>
            {
                command.Request.UpdatePageEntity(entity);
                await uow.SaveChangesAsync(ct);
                Response.Data = entity.ToItemResult();
                return Response.Ok("Page updated successfully.");
            }, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "An error occurred while updating the page with ID {PageId}.", command.Id);
            return Response.Fail("An error occurred while updating the page.", PageCommandHandlerErrorCodes.UpdateFailed);
        }
    }
}
