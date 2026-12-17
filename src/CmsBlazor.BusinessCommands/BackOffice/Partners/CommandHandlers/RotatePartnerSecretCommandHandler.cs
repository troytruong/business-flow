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

public class RotatePartnerSecretCommandHandler :
    BaseHandler<PartnerCredentialItemResult, PartnerCredentialResponse>,
    IRequestHandler<RotatePartnerSecretCommand, PartnerCredentialResponse>
{
    private readonly IBackOfficeUnitOfWork<BackOfficeIdentityEntity> _unitOfWork;
    private readonly IPartnerTokenService _partnerTokenService;
    private readonly ILogger<RotatePartnerSecretCommandHandler> _logger;

    public RotatePartnerSecretCommandHandler(
        IServiceProvider serviceProvider,
        IBackOfficeUnitOfWork<BackOfficeIdentityEntity> unitOfWork,
        IPartnerTokenService partnerTokenService,
        ILogger<RotatePartnerSecretCommandHandler> logger)
        : base(serviceProvider)
    {
        _unitOfWork = unitOfWork;
        _partnerTokenService = partnerTokenService;
        _logger = logger;
    }

    public async Task<PartnerCredentialResponse> Handle(RotatePartnerSecretCommand command, CancellationToken cancellationToken)
    {
        // It exists -- its validation handler checked.
        var partner = await _unitOfWork.PartnerRepository.Query
            .FirstAsync(p => p.PartnerId == command.PartnerId, cancellationToken);

        try
        {
            return await _unitOfWork.ExecuteInTransactionAsync(async (uow, ct) =>
            {
                var (publicKeyPem, encryptedPrivateKeyPem, secretHash, partnerSignature) =
                    _partnerTokenService.GeneratePartnerKeyPair(partner.PartnerId, command.Request.PartnerSecret);

                partner.PublicKeyPem = publicKeyPem;
                partner.EncryptedPrivateKeyPem = encryptedPrivateKeyPem;
                partner.SecretHash = secretHash;
                partner.PartnerSignature = partnerSignature;

                await uow.SaveChangesAsync(ct);

                return await ToResponseAsync(partner.ToCredentialItemResult());
            }, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while handling RotatePartnerSecretCommand for {PartnerId}", command.PartnerId);
            return Response.Fail("An error occurred while processing the request.", PartnerCommandHandlerErrorCodes.InternalError);
        }
    }
}
