using CmsBlazor.BusinessCommands.PublicSite.ConsumerProfile.Interfaces.Commands;
using CmsBlazor.BusinessCommands.PublicSite.ConsumerProfile.Interfaces.Queries;
using CmsBlazor.BusinessCommands.PublicSite.ConsumerProfile.Models.Requests;
using CmsBlazor.PublicSite.Security.Middlewares;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace CmsBlazor.PublicSite.WebApi.Controllers;

// Self-service "my account" endpoint -- open to any authenticated consumer, no {id} route
// parameter at all, since both actions always resolve "me" via IIdentityContext rather than a
// caller-supplied id (there's nothing here to authorize per-target the way EstimationController's
// owner/assigned checks are).
[ApiController]
[Route("api/[controller]/v1")]
[CmsPublicSiteAuthorize]
public class ConsumerProfileController : ControllerBase
{
    private readonly IMediator _mediator;

    public ConsumerProfileController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpGet]
    public async Task<IActionResult> GetMyConsumerProfile()
        => (await _mediator.Send(new GetMyConsumerProfileQuery())).ToActionResult();

    [HttpPut]
    public async Task<IActionResult> UpdateMyConsumerProfile([FromBody] UpdateConsumerProfileRequest request)
        => (await _mediator.Send(new UpdateMyConsumerProfileCommand(request))).ToActionResult();
}
