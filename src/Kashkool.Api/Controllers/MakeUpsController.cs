using Kashkool.Application.Common;
using Kashkool.Application.MakeUps;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Kashkool.Api.Controllers;

[ApiController]
[Route("api/makeups")]
[Authorize]
public sealed class MakeUpsController : ControllerBase
{
    private readonly IMediator _mediator;

    public MakeUpsController(IMediator mediator) => _mediator = mediator;

    public sealed record AddMakeUpBody(Guid StudentId, DateOnly Date, string? Note);

    [HttpGet("balances")]
    [ProducesResponseType(typeof(IReadOnlyList<BalanceDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<BalanceDto>>> Balances([FromQuery] Guid? groupId, CancellationToken ct)
        => Ok(await _mediator.Send(new GetBalancesQuery(groupId), ct));

    [HttpPost]
    public async Task<ActionResult> Add([FromBody] AddMakeUpBody body, CancellationToken ct)
        => Ok(new { added = await _mediator.Send(new AddMakeUpCommand(body.StudentId, body.Date, body.Note), ct) });
}
