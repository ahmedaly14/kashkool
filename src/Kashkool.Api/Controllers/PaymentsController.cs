using Kashkool.Application.Common;
using Kashkool.Application.Payments;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Kashkool.Api.Controllers;

[ApiController]
[Route("api/payments")]
[Authorize]
public sealed class PaymentsController : ControllerBase
{
    private readonly IMediator _mediator;

    public PaymentsController(IMediator mediator) => _mediator = mediator;

    public sealed record SetPaymentBody(bool Paid);

    [HttpGet("{year:int}/{month:int}")]
    [ProducesResponseType(typeof(MonthDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<MonthDto>> Get(int year, int month, CancellationToken ct)
        => Ok(await _mediator.Send(new GetMonthQuery(year, month), ct));

    [HttpPut("{year:int}/{month:int}/{studentId:guid}")]
    [ProducesResponseType(typeof(MonthDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<MonthDto>> Set(int year, int month, Guid studentId, [FromBody] SetPaymentBody body, CancellationToken ct)
        => Ok(await _mediator.Send(new SetPaymentCommand(studentId, year, month, body.Paid), ct));
}
