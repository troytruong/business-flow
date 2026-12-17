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

// Code never changes. Deactivating a unit stops it being chosen for more product types, and stops
// NEW sales of every type sold in it; transactions already made keep their own copy of the unit.
public class UpdateUnitTypeCommandHandler :
    BaseHandler<UnitTypeItemResult, UnitTypeResponse>,
    IRequestHandler<UpdateUnitTypeCommand, UnitTypeResponse>
{
    private readonly ICmsUnitOfWork<BackOfficeIdentityEntity> _unitOfWork;
    private readonly ILogger<UpdateUnitTypeCommandHandler> _logger;

    public UpdateUnitTypeCommandHandler(
        IServiceProvider serviceProvider,
        ICmsUnitOfWork<BackOfficeIdentityEntity> unitOfWork,
        ILogger<UpdateUnitTypeCommandHandler> logger)
        : base(serviceProvider)
    {
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    // Validated before it gets here: annotations on the request, UpdateUnitTypeCommandValidationHandler.
    public async Task<UnitTypeResponse> Handle(UpdateUnitTypeCommand command, CancellationToken cancellationToken)
    {
        try
        {
            var unitType = await _unitOfWork.UnitTypeRepository.Query.FirstAsync(u => u.Id == command.Id, cancellationToken);
            unitType.Name = command.Request.Name.Trim();
            unitType.IsActive = command.Request.IsActive;
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            return await ToResponseAsync(_unitOfWork.UnitTypeRepository.Query
                .AsNoTracking()
                .Where(u => u.Id == unitType.Id)
                .ToItemResultQueryable(), cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while handling UpdateUnitTypeCommand for {Id}", command.Id);
            return Response.Fail("An error occurred while processing the request.", ProductCommandHandlerErrorCodes.InternalError);
        }
    }
}
