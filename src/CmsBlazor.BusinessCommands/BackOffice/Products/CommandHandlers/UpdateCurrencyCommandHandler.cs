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

// Code and IsInternal never change. Deactivating a currency stops NEW sales of every product type
// paid in it; transactions already made keep their own copy of the currency code.
public class UpdateCurrencyCommandHandler :
    BaseHandler<CurrencyItemResult, CurrencyResponse>,
    IRequestHandler<UpdateCurrencyCommand, CurrencyResponse>
{
    private readonly ICmsUnitOfWork<BackOfficeIdentityEntity> _unitOfWork;
    private readonly ILogger<UpdateCurrencyCommandHandler> _logger;

    public UpdateCurrencyCommandHandler(
        IServiceProvider serviceProvider,
        ICmsUnitOfWork<BackOfficeIdentityEntity> unitOfWork,
        ILogger<UpdateCurrencyCommandHandler> logger)
        : base(serviceProvider)
    {
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    // Validated before it gets here: annotations on the request, UpdateCurrencyCommandValidationHandler.
    public async Task<CurrencyResponse> Handle(UpdateCurrencyCommand command, CancellationToken cancellationToken)
    {
        var request = command.Request;
        try
        {
            var currency = await _unitOfWork.CurrencyRepository.Query.FirstAsync(c => c.Id == command.Id, cancellationToken);
            currency.Name = request.Name.Trim();
            currency.Symbol = (request.Symbol ?? string.Empty).Trim();
            currency.DecimalPlaces = request.DecimalPlaces;
            currency.IsActive = request.IsActive;
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            return await ToResponseAsync(_unitOfWork.CurrencyRepository.Query
                .AsNoTracking()
                .Where(c => c.Id == currency.Id)
                .ToItemResultQueryable(), cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while handling UpdateCurrencyCommand for {Id}", command.Id);
            return Response.Fail("An error occurred while processing the request.", ProductCommandHandlerErrorCodes.InternalError);
        }
    }
}
