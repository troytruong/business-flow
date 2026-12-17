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

// An entry in the attribute master list. It means nothing until it's assigned to a product, whose
// variants then each hold their own value for it.
public class CreateAttributeCommandHandler :
    BaseHandler<AttributeItemResult, AttributeResponse>,
    IRequestHandler<CreateAttributeCommand, AttributeResponse>
{
    private readonly ICmsUnitOfWork<BackOfficeIdentityEntity> _unitOfWork;
    private readonly ILogger<CreateAttributeCommandHandler> _logger;

    public CreateAttributeCommandHandler(
        IServiceProvider serviceProvider,
        ICmsUnitOfWork<BackOfficeIdentityEntity> unitOfWork,
        ILogger<CreateAttributeCommandHandler> logger)
        : base(serviceProvider)
    {
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    // Validated before it gets here: annotations on the request, CreateAttributeCommandValidationHandler.
    public async Task<AttributeResponse> Handle(CreateAttributeCommand command, CancellationToken cancellationToken)
    {
        var request = command.Request;
        try
        {
            var attribute = new AttributeEntity
            {
                Code = request.Code.NormalizeCode(),
                Name = request.Name.Trim(),
                IsActive = true
            };
            await _unitOfWork.AttributeRepository.AddAsync(attribute);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            return await ToResponseAsync(_unitOfWork.AttributeRepository.Query
                .AsNoTracking()
                .Where(a => a.Id == attribute.Id)
                .ToItemResultQueryable(), cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while handling CreateAttributeCommand for {Code}", request.Code);
            return Response.Fail("An error occurred while processing the request.", ProductCommandHandlerErrorCodes.InternalError);
        }
    }
}
