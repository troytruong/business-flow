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

// Name, active flag, default flag and attribute values. Code never changes. Making a variant the
// default moves the flag from the previous default; the default can't simply be unset, since a
// product always has exactly one (decision 13). The edited values must still differ from every
// sibling's (decision 12).
public class UpdateVariantCommandHandler :
    BaseHandler<ProductItemResult, ProductResponse>,
    IRequestHandler<UpdateVariantCommand, ProductResponse>
{
    private readonly ICmsUnitOfWork<BackOfficeIdentityEntity> _unitOfWork;
    private readonly ILogger<UpdateVariantCommandHandler> _logger;

    public UpdateVariantCommandHandler(
        IServiceProvider serviceProvider,
        ICmsUnitOfWork<BackOfficeIdentityEntity> unitOfWork,
        ILogger<UpdateVariantCommandHandler> logger)
        : base(serviceProvider)
    {
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    // Validated before it gets here: annotations on the request, UpdateVariantCommandValidationHandler.
    public async Task<ProductResponse> Handle(UpdateVariantCommand command, CancellationToken cancellationToken)
    {
        var request = command.Request;
        request.Values ??= [];
        try
        {
            var wasDefault = await _unitOfWork.ProductVariantRepository.Query
                .Where(v => v.Id == command.VariantId)
                .Select(v => v.IsDefault)
                .FirstAsync(cancellationToken);

            await _unitOfWork.ExecuteInTransactionAsync(async (uow, ct) =>
            {
                if (request.IsDefault && !wasDefault)
                {
                    await uow.ProductVariantRepository.ClearDefaultAsync(command.ProductId, ct);
                }

                var tracked = await uow.ProductVariantRepository.Query.FirstAsync(v => v.Id == command.VariantId, ct);
                tracked.Name = request.Name.Trim();
                tracked.IsActive = request.IsActive;
                tracked.IsDefault = request.IsDefault;

                var values = await uow.VariantAttributeValueRepository.Query
                    .Where(v => v.VariantId == command.VariantId)
                    .ToListAsync(ct);
                foreach (var value in request.Values)
                {
                    var existing = values.FirstOrDefault(v => v.AttributeId == value.AttributeId);
                    if (string.IsNullOrWhiteSpace(value.Value))
                    {
                        if (existing != null)
                        {
                            await uow.VariantAttributeValueRepository.DeleteAsync(existing);
                        }
                    }
                    else if (existing != null)
                    {
                        existing.Value = value.Value.Trim();
                    }
                    else
                    {
                        await uow.VariantAttributeValueRepository.AddAsync(new VariantAttributeValueEntity
                        {
                            VariantId = command.VariantId,
                            ProductId = command.ProductId,
                            AttributeId = value.AttributeId,
                            Value = value.Value.Trim()
                        });
                    }
                }

                await uow.SaveChangesAsync(ct);
            }, cancellationToken);

            return await ToResponseAsync(_unitOfWork.ProductRepository.Query.Where(p => p.Id == command.ProductId).ToItemResultQueryable(), cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while handling UpdateVariantCommand for {VariantId}", command.VariantId);
            return Response.Fail("An error occurred while processing the request.", ProductCommandHandlerErrorCodes.InternalError);
        }
    }
}
