using CmsBlazor.BusinessCommands.PublicSite.ConsumerProfile.Interfaces.Queries;
using CmsBlazor.BusinessCommands.PublicSite.ConsumerProfile.Models.Responses;
using CmsBlazor.BusinessCommands.PublicSite.ConsumerProfile.Models.Responses.DTOs;
using CmsBlazor.BusinessCommands.PublicSite.ConsumerProfile.Models.Responses.DTOs.Transformations;
using CmsBlazor.Core.Abstracts;
using CmsBlazor.Database.ConsumerIdentity.Entities;
using CmsBlazor.Security.Interfaces;
using MediatR;

namespace CmsBlazor.BusinessCommands.PublicSite.ConsumerProfile.QueryHandlers;

public class GetMyConsumerProfileQueryHandler :
    BaseHandler<ConsumerProfileItemResult, ConsumerProfileResponse>,
    IRequestHandler<GetMyConsumerProfileQuery, ConsumerProfileResponse>
{
    private readonly IIdentityContext<ConsumerIdentityEntity> _identityContext;

    public GetMyConsumerProfileQueryHandler(
        IServiceProvider serviceProvider,
        IIdentityContext<ConsumerIdentityEntity> identityContext) : base(serviceProvider)
    {
        _identityContext = identityContext;
    }

    public async Task<ConsumerProfileResponse> Handle(GetMyConsumerProfileQuery query, CancellationToken cancellationToken)
    {
        return await ToResponseAsync(_identityContext.CurrentUser.ToItemResult());
    }
}
