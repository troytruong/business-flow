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

// Code never changes. The currency and the unit are LOCKED once the type has products: their prices
// are amounts of that currency per one of that unit, and swapping either underneath them would
// silently change what they mean.
public class UpdateProductTypeCommandHandler :
    BaseHandler<ProductTypeItemResult, ProductTypeResponse>,
    IRequestHandler<UpdateProductTypeCommand, ProductTypeResponse>
{
    private readonly ICmsUnitOfWork<BackOfficeIdentityEntity> _unitOfWork;
    private readonly ILogger<UpdateProductTypeCommandHandler> _logger;

    public UpdateProductTypeCommandHandler(
        IServiceProvider serviceProvider,
        ICmsUnitOfWork<BackOfficeIdentityEntity> unitOfWork,
        ILogger<UpdateProductTypeCommandHandler> logger)
        : base(serviceProvider)
    {
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    // Validated before it gets here: annotations on the request, UpdateProductTypeCommandValidationHandler.
    public async Task<ProductTypeResponse> Handle(UpdateProductTypeCommand command, CancellationToken cancellationToken)
    {
        var request = command.Request;
        try
        {
            var productType = await _unitOfWork.ProductTypeRepository.Query.FirstAsync(t => t.Id == command.Id, cancellationToken);
            productType.Name = request.Name.Trim();
            productType.Description = (request.Description ?? string.Empty).Trim();
            productType.UnitTypeId = request.UnitTypeId;
            productType.IsActive = request.IsActive;
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            return await ToResponseAsync(_unitOfWork.ProductTypeRepository.Query.Where(t => t.Id == productType.Id).ToItemResultQueryable(_unitOfWork.ProductRepository.Query), cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while handling UpdateProductTypeCommand for {Id}", command.Id);
            return Response.Fail("An error occurred while processing the request.", ProductCommandHandlerErrorCodes.InternalError);
        }
    }
}
