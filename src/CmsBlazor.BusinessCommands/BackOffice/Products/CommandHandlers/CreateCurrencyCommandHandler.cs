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

// A new payment currency. There is exactly one INTERNAL currency (CREDIT, seeded) and it can't be
// replaced, so this only ever creates real ones. Nothing converts between currencies: a currency is
// only ever what some product type is paid in.
public class CreateCurrencyCommandHandler :
    BaseHandler<CurrencyItemResult, CurrencyResponse>,
    IRequestHandler<CreateCurrencyCommand, CurrencyResponse>
{
    private readonly ICmsUnitOfWork<BackOfficeIdentityEntity> _unitOfWork;
    private readonly ILogger<CreateCurrencyCommandHandler> _logger;

    public CreateCurrencyCommandHandler(
        IServiceProvider serviceProvider,
        ICmsUnitOfWork<BackOfficeIdentityEntity> unitOfWork,
        ILogger<CreateCurrencyCommandHandler> logger)
        : base(serviceProvider)
    {
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    // Validated before it gets here: annotations on the request, CreateCurrencyCommandValidationHandler.
    public async Task<CurrencyResponse> Handle(CreateCurrencyCommand command, CancellationToken cancellationToken)
    {
        var request = command.Request;
        try
        {
            var currency = new CurrencyEntity
            {
                Code = request.Code.NormalizeCode(),
                Name = request.Name.Trim(),
                Symbol = (request.Symbol ?? string.Empty).Trim(),
                DecimalPlaces = request.DecimalPlaces,
                IsInternal = false,
                IsActive = true
            };
            await _unitOfWork.CurrencyRepository.AddAsync(currency);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            return await ToResponseAsync(_unitOfWork.CurrencyRepository.Query
                .AsNoTracking()
                .Where(c => c.Id == currency.Id)
                .ToItemResultQueryable(), cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while handling CreateCurrencyCommand for {Code}", request.Code);
            return Response.Fail("An error occurred while processing the request.", ProductCommandHandlerErrorCodes.InternalError);
        }
    }
}
