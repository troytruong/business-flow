using CmsBlazor.BusinessCommands.BackOffice.Products.QueryExtensions;
using CmsBlazor.BusinessCommands.BackOffice.Products.Interfaces.Commands;
using CmsBlazor.BusinessCommands.BackOffice.Products.Models.Enums;
using CmsBlazor.BusinessCommands.BackOffice.Products.Models.Responses;
using CmsBlazor.BusinessCommands.BackOffice.Products.Models.Responses.DTOs;
using CmsBlazor.Core.Abstracts;
using CmsBlazor.Database.BackOfficeIdentity.Entities;
using CmsBlazor.Database.Cms.Entities;
using CmsBlazor.DataExecutionQueries.UnitOfWorks.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace CmsBlazor.BusinessCommands.BackOffice.Products.CommandHandlers;

// Adds an attribute to a product after it was created. Existing variants get NO value for it until
// an admin sets one (decision 11) -- they stay as distinct as they were, so nothing else changes.
public class AssignProductAttributeCommandHandler :
    BaseHandler<ProductItemResult, ProductResponse>,
    IRequestHandler<AssignProductAttributeCommand, ProductResponse>
{
    private readonly ICmsUnitOfWork<BackOfficeIdentityEntity> _unitOfWork;
    private readonly ILogger<AssignProductAttributeCommandHandler> _logger;

    public AssignProductAttributeCommandHandler(
        IServiceProvider serviceProvider,
        ICmsUnitOfWork<BackOfficeIdentityEntity> unitOfWork,
        ILogger<AssignProductAttributeCommandHandler> logger)
        : base(serviceProvider)
    {
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    // Validated before it gets here: AssignProductAttributeCommandValidationHandler.
    public async Task<ProductResponse> Handle(AssignProductAttributeCommand command, CancellationToken cancellationToken)
    {
        try
        {
            await _unitOfWork.ProductAttributeRepository.AddAsync(new ProductAttributeEntity
            {
                ProductId = command.ProductId,
                AttributeId = command.Request.AttributeId
            });
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            return await ToResponseAsync(_unitOfWork.ProductRepository.Query.Where(p => p.Id == command.ProductId).ToItemResultQueryable(), cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while handling AssignProductAttributeCommand for product {ProductId}", command.ProductId);
            return Response.Fail("An error occurred while processing the request.", ProductCommandHandlerErrorCodes.InternalError);
        }
    }
}
