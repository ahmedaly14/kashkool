using System.Globalization;
using Kashkool.Application.Common;
using Kashkool.Application.Sessions;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Kashkool.Api.Controllers;

[ApiController]
[Route("api/sessions")]
[Authorize]
public sealed class SessionsController : ControllerBase
{
    private readonly IMediator _mediator;

    public SessionsController(IMediator mediator) => _mediator = mediator;

    public sealed record SaveSessionBody(Guid GroupId, IReadOnlyList<Guid> PresentStudentIds);

    /// <summary>Without a groupId the API resolves the group that meets on that date.</summary>
    [HttpGet("{date}")]
    [ProducesResponseType(typeof(SessionDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<SessionDto>> Get(string date, [FromQuery] Guid? groupId, CancellationToken ct)
    {
        if (!TryParse(date, out var day)) return BadRequest(new { error = "التاريخ لازم يكون بالشكل yyyy-MM-dd." });
        return Ok(await _mediator.Send(new GetSessionQuery(groupId, day), ct));
    }

    [HttpPut("{date}")]
    [ProducesResponseType(typeof(SessionDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<SessionDto>> Save(string date, [FromBody] SaveSessionBody body, CancellationToken ct)
    {
        if (!TryParse(date, out var day)) return BadRequest(new { error = "التاريخ لازم يكون بالشكل yyyy-MM-dd." });
        var present = body.PresentStudentIds ?? Array.Empty<Guid>();
        return Ok(await _mediator.Send(new SaveSessionCommand(body.GroupId, day, present), ct));
    }

    private static bool TryParse(string value, out DateOnly date)
        => DateOnly.TryParseExact(value, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out date);
}
