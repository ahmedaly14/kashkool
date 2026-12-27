using Kashkool.Application.Common;
using Kashkool.Application.Money;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Kashkool.Api.Controllers;

[ApiController]
[Route("api/money")]
[Authorize]
public sealed class MoneyController : ControllerBase
{
    private readonly IMediator _mediator;

    public MoneyController(IMediator mediator) => _mediator = mediator;

    [HttpGet("{year:int}/{month:int}")]
    [ProducesResponseType(typeof(MoneyDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<MoneyDto>> Get(int year, int month, CancellationToken ct)
        => Ok(await _mediator.Send(new GetMoneyQuery(year, month), ct));
}
