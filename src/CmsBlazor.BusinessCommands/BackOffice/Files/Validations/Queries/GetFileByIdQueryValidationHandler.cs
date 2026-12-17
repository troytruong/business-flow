using CmsBlazor.BusinessCommands.BackOffice.Files.Interfaces.Queries;
using CmsBlazor.BusinessCommands.BackOffice.Files.Models.Enums;
using CmsBlazor.BusinessCommands.BackOffice.Files.Models.Responses;
using CmsBlazor.Core.Abstracts;
using CmsBlazor.Core.Attributes;
using CmsBlazor.DataExecutionQueries.UnitOfWorks.Interfaces;
using CmsBlazor.Database.BackOfficeIdentity.Entities;
using Microsoft.EntityFrameworkCore;

namespace CmsBlazor.BusinessCommands.BackOffice.Files.Validations.Queries;

// The file exists.
public class GetFileByIdQueryValidationHandler : BaseCommandHandlerDataValidation<GetFileByIdQuery, FileResponse>
{
    private readonly ICmsUnitOfWork<BackOfficeIdentityEntity> _unitOfWork;

    public GetFileByIdQueryValidationHandler(
        ICmsUnitOfWork<BackOfficeIdentityEntity> unitOfWork,
        GetFileByIdQuery query)
        : base(query)
    {
        _unitOfWork = unitOfWork;
    }

    [CommandDataValidationMethod(1, nameof(ValidateFileExistsAsync))]
    private async Task<FileResponse> ValidateFileExistsAsync(CancellationToken cancellationToken)
        => await _unitOfWork.FileRepository.Query.AnyAsync(e => e.Id == _command.Id, cancellationToken)
            ? Response.Ok()
            : Response.Fail("File not found.", FileCommandHandlerErrorCodes.NotFound);
}
