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

// Refused while any variant still has a value for the attribute (decision 14): those values would
// lose their meaning, and removing them could leave two variants identical. Clear them first
// (an empty value on the variant update), then remove.
public class RemoveProductAttributeCommandHandler :
    BaseHandler<ProductItemResult, ProductResponse>,
    IRequestHandler<RemoveProductAttributeCommand, ProductResponse>
{
    private readonly ICmsUnitOfWork<BackOfficeIdentityEntity> _unitOfWork;
    private readonly ILogger<RemoveProductAttributeCommandHandler> _logger;

    public RemoveProductAttributeCommandHandler(
        IServiceProvider serviceProvider,
        ICmsUnitOfWork<BackOfficeIdentityEntity> unitOfWork,
        ILogger<RemoveProductAttributeCommandHandler> logger)
        : base(serviceProvider)
    {
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    // Validated before it gets here: RemoveProductAttributeCommandValidationHandler.
    public async Task<ProductResponse> Handle(RemoveProductAttributeCommand command, CancellationToken cancellationToken)
    {
        try
        {
            var assignment = await _unitOfWork.ProductAttributeRepository.Query
                .FirstAsync(a => a.ProductId == command.ProductId && a.AttributeId == command.AttributeId, cancellationToken);
            await _unitOfWork.ProductAttributeRepository.DeleteAsync(assignment);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            return await ToResponseAsync(_unitOfWork.ProductRepository.Query.Where(p => p.Id == command.ProductId).ToItemResultQueryable(), cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while handling RemoveProductAttributeCommand for product {ProductId}", command.ProductId);
            return Response.Fail("An error occurred while processing the request.", ProductCommandHandlerErrorCodes.InternalError);
        }
    }
}
