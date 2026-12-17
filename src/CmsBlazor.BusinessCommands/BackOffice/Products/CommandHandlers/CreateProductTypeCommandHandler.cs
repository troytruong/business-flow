using CmsBlazor.BusinessCommands.BackOffice.Products.QueryExtensions;
using CmsBlazor.BusinessCommands.BackOffice.Products.Interfaces.Commands;
using CmsBlazor.BusinessCommands.BackOffice.Products.Models.Enums;
using CmsBlazor.BusinessCommands.BackOffice.Products.Models.Responses;
using CmsBlazor.BusinessCommands.BackOffice.Products.Models.Responses.DTOs;
using CmsBlazor.BusinessCommands.Extensions;
using CmsBlazor.Core.Abstracts;
using CmsBlazor.Database.BackOfficeIdentity.Entities;
using CmsBlazor.Database.Cms.Entities;
using CmsBlazor.DataExecutionQueries.UnitOfWorks.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace CmsBlazor.BusinessCommands.BackOffice.Products.CommandHandlers;

// Every product of a type is priced and sold in its ONE unit and paid in its ONE currency -- both
// chosen from the master data here.
public class CreateProductTypeCommandHandler :
    BaseHandler<ProductTypeItemResult, ProductTypeResponse>,
    IRequestHandler<CreateProductTypeCommand, ProductTypeResponse>
{
    private readonly ICmsUnitOfWork<BackOfficeIdentityEntity> _unitOfWork;
    private readonly ILogger<CreateProductTypeCommandHandler> _logger;

    public CreateProductTypeCommandHandler(
        IServiceProvider serviceProvider,
        ICmsUnitOfWork<BackOfficeIdentityEntity> unitOfWork,
        ILogger<CreateProductTypeCommandHandler> logger)
        : base(serviceProvider)
    {
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    // Validated before it gets here: annotations on the request, CreateProductTypeCommandValidationHandler.
    public async Task<ProductTypeResponse> Handle(CreateProductTypeCommand command, CancellationToken cancellationToken)
    {
        var request = command.Request;
        try
        {
            var productType = new ProductTypeEntity
            {
                Code = request.Code.NormalizeCode(),
                Name = request.Name.Trim(),
                Description = (request.Description ?? string.Empty).Trim(),
                UnitTypeId = request.UnitTypeId,
                IsActive = true
            };
            await _unitOfWork.ProductTypeRepository.AddAsync(productType);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            return await ToResponseAsync(_unitOfWork.ProductTypeRepository.Query.Where(t => t.Id == productType.Id).ToItemResultQueryable(_unitOfWork.ProductRepository.Query), cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while handling CreateProductTypeCommand for {Code}", request.Code);
            return Response.Fail("An error occurred while processing the request.", ProductCommandHandlerErrorCodes.InternalError);
        }
    }
}
