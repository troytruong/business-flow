using CmsBlazor.BusinessCommands.BackOffice.Partners.Interfaces.Commands;
using CmsBlazor.BusinessCommands.BackOffice.Partners.Models.Enums;
using CmsBlazor.BusinessCommands.BackOffice.Partners.Models.Responses;
using CmsBlazor.BusinessCommands.BackOffice.Partners.Models.Responses.DTOs;
using CmsBlazor.BusinessCommands.BackOffice.Partners.Models.Responses.DTOs.Transformations;
using CmsBlazor.Core.Abstracts;
using CmsBlazor.Database.BackOfficeIdentity.Entities;
using CmsBlazor.DataExecutionQueries.UnitOfWorks.Interfaces;
using CmsBlazor.Security.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace CmsBlazor.BusinessCommands.BackOffice.Partners.CommandHandlers;

public class CreatePartnerCommandHandler :
    BaseHandler<PartnerCredentialItemResult, PartnerCredentialResponse>,
    IRequestHandler<CreatePartnerCommand, PartnerCredentialResponse>
{
    private readonly IBackOfficeUnitOfWork<BackOfficeIdentityEntity> _unitOfWork;
    private readonly IPartnerTokenService _partnerTokenService;
    private readonly ILogger<CreatePartnerCommandHandler> _logger;

    public CreatePartnerCommandHandler(
        IServiceProvider serviceProvider,
        IBackOfficeUnitOfWork<BackOfficeIdentityEntity> unitOfWork,
        IPartnerTokenService partnerTokenService,
        ILogger<CreatePartnerCommandHandler> logger)
        : base(serviceProvider)
    {
        _unitOfWork = unitOfWork;
        _partnerTokenService = partnerTokenService;
        _logger = logger;
    }

    public async Task<PartnerCredentialResponse> Handle(CreatePartnerCommand command, CancellationToken cancellationToken)
    {
        try
        {
            return await _unitOfWork.ExecuteInTransactionAsync(async (uow, ct) =>
            {
                var (publicKeyPem, encryptedPrivateKeyPem, secretHash, partnerSignature) =
                    _partnerTokenService.GeneratePartnerKeyPair(command.Request.PartnerId, command.Request.PartnerSecret);

                var partner = new PartnerEntity
                {
                    PartnerId = command.Request.PartnerId,
                    PartnerSignature = partnerSignature,
                    SecretHash = secretHash,
                    PublicKeyPem = publicKeyPem,
                    EncryptedPrivateKeyPem = encryptedPrivateKeyPem,
                    Name = command.Request.Name,
                    Scopes = command.Request.Scopes,
                    IsActive = true
                };

                await uow.PartnerRepository.AddAsync(partner);
                await uow.SaveChangesAsync(ct);

                return await ToResponseAsync(partner.ToCredentialItemResult());
            }, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while handling CreatePartnerCommand");
            return Response.Fail("An error occurred while processing the request.", PartnerCommandHandlerErrorCodes.InternalError);
        }
    }
}
