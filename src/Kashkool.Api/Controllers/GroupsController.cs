using Kashkool.Application.Common;
using Kashkool.Application.Groups;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Kashkool.Api.Controllers;

[ApiController]
[Route("api/groups")]
[Authorize]
public sealed class GroupsController : ControllerBase
{
    private readonly IMediator _mediator;

    public GroupsController(IMediator mediator) => _mediator = mediator;

    public sealed record GroupBody(string Name, IReadOnlyList<string> Days, string StartTime);

    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<GroupDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<GroupDto>>> Get(CancellationToken ct)
        => Ok(await _mediator.Send(new GetGroupsQuery(), ct));

    [HttpPost]
    [ProducesResponseType(typeof(GroupDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<GroupDto>> Create([FromBody] GroupBody body, CancellationToken ct)
        => Ok(await _mediator.Send(new CreateGroupCommand(body.Name, body.Days, body.StartTime), ct));

    [HttpPut("{id:guid}")]
    [ProducesResponseType(typeof(GroupDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<GroupDto>> Update(Guid id, [FromBody] GroupBody body, CancellationToken ct)
        => Ok(await _mediator.Send(new UpdateGroupCommand(id, body.Name, body.Days, body.StartTime), ct));

    [HttpDelete("{id:guid}")]
    public async Task<ActionResult> Delete(Guid id, CancellationToken ct)
        => await _mediator.Send(new DeleteGroupCommand(id), ct) ? NoContent() : NotFound();
}
