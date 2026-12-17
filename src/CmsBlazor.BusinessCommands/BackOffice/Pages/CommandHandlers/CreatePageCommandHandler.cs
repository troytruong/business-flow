using CmsBlazor.BusinessCommands.BackOffice.Pages.Interfaces.Commands;
using CmsBlazor.BusinessCommands.BackOffice.Pages.Models.Responses;
using CmsBlazor.DataExecutionQueries.UnitOfWorks.Interfaces;
using CmsBlazor.Database.BackOfficeIdentity.Entities;
using MediatR;
using CmsBlazor.BusinessCommands.BackOffice.Pages.Models.Responses.DTOs;
using CmsBlazor.BusinessCommands.BackOffice.Pages.Models.Enums;
using Microsoft.Extensions.Logging;
using CmsBlazor.BusinessCommands.BackOffice.Pages.Models.Responses.DTOs.Transformations;
using CmsBlazor.BusinessCommands.BackOffice.Pages.Models.Requests.Transformations;
using CmsBlazor.Core.Abstracts;

namespace CmsBlazor.BusinessCommands.BackOffice.Pages.CommandHandlers;

public class CreatePageCommandHandler : 
BaseHandler<PageItemResult, PageResponse>,
IRequestHandler<CreatePageCommand, PageResponse>
{
    private readonly ICmsUnitOfWork<BackOfficeIdentityEntity> _unitOfWork;
    private readonly ILogger<CreatePageCommandHandler> _logger;

    public CreatePageCommandHandler(
        IServiceProvider serviceProvider,
        ICmsUnitOfWork<BackOfficeIdentityEntity> unitOfWork, 
        ILogger<CreatePageCommandHandler> logger)
        : base(serviceProvider)
    {
        _unitOfWork = unitOfWork;
        _logger = logger;
    }
    
    public async Task<PageResponse> Handle(CreatePageCommand command, CancellationToken cancellationToken)
    {
        var entity = command.Request.ToPageEntity();

        try
        {
            return await _unitOfWork.ExecuteInTransactionAsync(async (uow, ct) =>
            {
                await uow.PageRepository.AddAsync(entity);
                await uow.SaveChangesAsync(ct);
                return await ToResponseAsync(entity.ToItemResult());
            }, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "An error occurred while creating a new page.");
            return Response.Fail("An error occurred while creating the page.", PageCommandHandlerErrorCodes.CreationFailed);
        }
    }
}
