using Kashkool.Application.Common;
using Kashkool.Application.Parent;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Kashkool.Api.Controllers;

[ApiController]
[Route("api/parent")]
public sealed class ParentsController : ControllerBase
{
    private readonly IMediator _mediator;

    public ParentsController(IMediator mediator) => _mediator = mediator;

    /// <summary>Anonymous: the token in the URL is the only credential, and it only ever reads one student.</summary>
    [HttpGet("{token}")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(ParentViewDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<ParentViewDto>> View(string token, CancellationToken ct)
        => Ok(await _mediator.Send(new GetParentViewQuery(token), ct));
}

[ApiController]
[Route("api/students/{studentId:guid}/link")]
[Authorize]
public sealed class ParentLinkController : ControllerBase
{
    private readonly IMediator _mediator;

    public ParentLinkController(IMediator mediator) => _mediator = mediator;

    [HttpGet]
    public async Task<ActionResult> Get(Guid studentId, CancellationToken ct)
        => Ok(new { token = await _mediator.Send(new GetParentLinkQuery(studentId), ct) });

    [HttpDelete]
    public async Task<ActionResult> Revoke(Guid studentId, CancellationToken ct)
        => await _mediator.Send(new RevokeParentLinkCommand(studentId), ct) ? NoContent() : NotFound();
}
