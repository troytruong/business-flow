using CmsBlazor.BusinessCommands.PublicSite.ConsumerProfile.Models.Responses;
using MediatR;

namespace CmsBlazor.BusinessCommands.PublicSite.ConsumerProfile.Interfaces.Queries;

// No parameters -- always resolves the caller's own profile via IIdentityContext, never an {id}.
public record GetMyConsumerProfileQuery : IRequest<ConsumerProfileResponse>;
