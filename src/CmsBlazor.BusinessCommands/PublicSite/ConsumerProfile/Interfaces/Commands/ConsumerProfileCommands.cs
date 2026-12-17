using CmsBlazor.BusinessCommands.PublicSite.ConsumerProfile.Models.Requests;
using CmsBlazor.BusinessCommands.PublicSite.ConsumerProfile.Models.Responses;
using MediatR;

namespace CmsBlazor.BusinessCommands.PublicSite.ConsumerProfile.Interfaces.Commands;

public record UpdateMyConsumerProfileCommand(UpdateConsumerProfileRequest Request) : IRequest<ConsumerProfileResponse>;
