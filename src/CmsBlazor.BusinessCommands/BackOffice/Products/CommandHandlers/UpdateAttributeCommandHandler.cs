using CmsBlazor.BusinessCommands.BackOffice.Products.QueryExtensions;
using CmsBlazor.BusinessCommands.BackOffice.Products.Interfaces.Commands;
using CmsBlazor.BusinessCommands.BackOffice.Products.Models.Enums;
using CmsBlazor.BusinessCommands.BackOffice.Products.Models.Responses;
using CmsBlazor.BusinessCommands.BackOffice.Products.Models.Responses.DTOs;
using CmsBlazor.Core.Abstracts;
using CmsBlazor.Database.BackOfficeIdentity.Entities;
using CmsBlazor.DataExecutionQueries.UnitOfWorks.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace CmsBlazor.BusinessCommands.BackOffice.Products.CommandHandlers;

// Code never changes. Deactivating an attribute stops it being assigned to more products; products
// that already carry it keep it, and their variants keep their values.
public class UpdateAttributeCommandHandler :
    BaseHandler<AttributeItemResult, AttributeResponse>,
    IRequestHandler<UpdateAttributeCommand, AttributeResponse>
{
    private readonly ICmsUnitOfWork<BackOfficeIdentityEntity> _unitOfWork;
    private readonly ILogger<UpdateAttributeCommandHandler> _logger;

    public UpdateAttributeCommandHandler(
        IServiceProvider serviceProvider,
        ICmsUnitOfWork<BackOfficeIdentityEntity> unitOfWork,
        ILogger<UpdateAttributeCommandHandler> logger)
        : base(serviceProvider)
    {
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    // Validated before it gets here: annotations on the request, UpdateAttributeCommandValidationHandler.
    public async Task<AttributeResponse> Handle(UpdateAttributeCommand command, CancellationToken cancellationToken)
    {
        try
        {
            var attribute = await _unitOfWork.AttributeRepository.Query.FirstAsync(a => a.Id == command.Id, cancellationToken);
            attribute.Name = command.Request.Name.Trim();
            attribute.IsActive = command.Request.IsActive;
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            return await ToResponseAsync(_unitOfWork.AttributeRepository.Query
                .AsNoTracking()
                .Where(a => a.Id == attribute.Id)
                .ToItemResultQueryable(), cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while handling UpdateAttributeCommand for {Id}", command.Id);
            return Response.Fail("An error occurred while processing the request.", ProductCommandHandlerErrorCodes.InternalError);
        }
    }
}
