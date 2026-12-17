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

// Master data: a unit product types can be sold in. A product type picks exactly one.
public class CreateUnitTypeCommandHandler :
    BaseHandler<UnitTypeItemResult, UnitTypeResponse>,
    IRequestHandler<CreateUnitTypeCommand, UnitTypeResponse>
{
    private readonly ICmsUnitOfWork<BackOfficeIdentityEntity> _unitOfWork;
    private readonly ILogger<CreateUnitTypeCommandHandler> _logger;

    public CreateUnitTypeCommandHandler(
        IServiceProvider serviceProvider,
        ICmsUnitOfWork<BackOfficeIdentityEntity> unitOfWork,
        ILogger<CreateUnitTypeCommandHandler> logger)
        : base(serviceProvider)
    {
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    // Validated before it gets here: annotations on the request, CreateUnitTypeCommandValidationHandler.
    public async Task<UnitTypeResponse> Handle(CreateUnitTypeCommand command, CancellationToken cancellationToken)
    {
        var request = command.Request;
        try
        {
            var unitType = new UnitTypeEntity
            {
                Code = request.Code.NormalizeCode(),
                Name = request.Name.Trim(),
                IsActive = true
            };
            await _unitOfWork.UnitTypeRepository.AddAsync(unitType);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            return await ToResponseAsync(_unitOfWork.UnitTypeRepository.Query
                .AsNoTracking()
                .Where(u => u.Id == unitType.Id)
                .ToItemResultQueryable(), cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while handling CreateUnitTypeCommand for {Code}", request.Code);
            return Response.Fail("An error occurred while processing the request.", ProductCommandHandlerErrorCodes.InternalError);
        }
    }
}
