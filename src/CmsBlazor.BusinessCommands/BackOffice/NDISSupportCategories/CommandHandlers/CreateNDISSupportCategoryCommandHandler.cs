using CmsBlazor.BusinessCommands.BackOffice.NDISSupportCategories.Interfaces.Commands;
using CmsBlazor.BusinessCommands.BackOffice.NDISSupportCategories.Models.Enums;
using CmsBlazor.BusinessCommands.BackOffice.NDISSupportCategories.Models.Responses;
using CmsBlazor.BusinessCommands.BackOffice.NDISSupportCategories.Models.Responses.DTOs;
using CmsBlazor.BusinessCommands.BackOffice.NDISSupportCategories.Models.Responses.DTOs.Transformations;
using CmsBlazor.Core.Abstracts;
using CmsBlazor.Database.BackOfficeIdentity.Entities;
using CmsBlazor.Database.Cms.Entities;
using CmsBlazor.DataExecutionQueries.UnitOfWorks.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace CmsBlazor.BusinessCommands.BackOffice.NDISSupportCategories.CommandHandlers;

public class CreateNDISSupportCategoryCommandHandler :
    BaseHandler<NDISSupportCategoryItemResult, NDISSupportCategoryResponse>,
    IRequestHandler<CreateNDISSupportCategoryCommand, NDISSupportCategoryResponse>
{
    private readonly ICmsUnitOfWork<BackOfficeIdentityEntity> _unitOfWork;
    private readonly ILogger<CreateNDISSupportCategoryCommandHandler> _logger;

    public CreateNDISSupportCategoryCommandHandler(
        IServiceProvider serviceProvider,
        ICmsUnitOfWork<BackOfficeIdentityEntity> unitOfWork,
        ILogger<CreateNDISSupportCategoryCommandHandler> logger)
        : base(serviceProvider)
    {
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    public async Task<NDISSupportCategoryResponse> Handle(CreateNDISSupportCategoryCommand command, CancellationToken cancellationToken)
    {
        try
        {
            return await _unitOfWork.ExecuteInTransactionAsync(async (uow, ct) =>
            {
                var entity = new NDISSupportCategoryEntity
                {
                    SupportCategoryNumber = command.Request.SupportCategoryNumber,
                    SupportCategoryName = command.Request.SupportCategoryName,
                    SupportCategoryNamePace = command.Request.SupportCategoryNamePace
                };

                await uow.NDISSupportCategoryRepository.AddAsync(entity);
                await uow.SaveChangesAsync(ct);

                return await ToResponseAsync(entity.ToItemResult());
            }, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while handling CreateNDISSupportCategoryCommand");
            return Response.Fail("An error occurred while processing the request.", NDISSupportCategoryCommandHandlerErrorCodes.InternalError);
        }
    }
}
