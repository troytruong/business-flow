using CmsBlazor.BusinessCommands.BackOffice.Users.Interfaces.Queries;
using CmsBlazor.BusinessCommands.BackOffice.Users.Models.Enums;
using CmsBlazor.BusinessCommands.BackOffice.Users.Models.Responses;
using CmsBlazor.BusinessCommands.BackOffice.Users.Models.Responses.DTOs;
using CmsBlazor.BusinessCommands.BackOffice.Users.Models.Responses.DTOs.Transformations;
using CmsBlazor.Core.Abstracts;
using CmsBlazor.Database.BackOfficeIdentity.Entities;
using CmsBlazor.DataExecutionQueries.ExecutionQueries.QueryExtensions;
using CmsBlazor.DataExecutionQueries.UnitOfWorks.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace CmsBlazor.BusinessCommands.BackOffice.Users.QueryHandlers;

public class GetUserByIdQueryHandler :
    BaseHandler<UserItemResult, UserResponse>,
    IRequestHandler<GetUserByIdQuery, UserResponse>
{
    private readonly IBackOfficeUnitOfWork<BackOfficeIdentityEntity> _unitOfWork;
    private readonly ILogger<GetUserByIdQueryHandler> _logger;

    public GetUserByIdQueryHandler(
        IServiceProvider serviceProvider,
        IBackOfficeUnitOfWork<BackOfficeIdentityEntity> unitOfWork,
        ILogger<GetUserByIdQueryHandler> logger)
        : base(serviceProvider)
    {
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    public async Task<UserResponse> Handle(GetUserByIdQuery query, CancellationToken cancellationToken)
    {
        try
        {
            var user = await _unitOfWork.BackOfficeUserRepository.Query
                .AsNoTracking()
                .Include(u => u.Roles)
                .QueryById(query.Id)
                .Where(u => !u.IsDeleted)
                .FirstAsync(cancellationToken); // it exists -- its validation handler checked

            return await ToResponseAsync(user.ToItemResult());
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while handling GetUserByIdQuery for {UserId}", query.Id);
            return Response.Fail("An error occurred while processing the request.", UserCommandHandlerErrorCodes.InternalError);
        }
    }
}
