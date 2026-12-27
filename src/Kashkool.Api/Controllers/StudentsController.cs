using Kashkool.Application.Common;
using Kashkool.Application.Students;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Kashkool.Api.Controllers;

[ApiController]
[Route("api/students")]
[Authorize]
public sealed class StudentsController : ControllerBase
{
    private readonly IMediator _mediator;

    public StudentsController(IMediator mediator) => _mediator = mediator;

    public sealed record AddStudentBody(string Name, string? ParentPhone, decimal MonthlyFee, Guid? GroupId);

    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<StudentDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<StudentDto>>> Get(CancellationToken ct)
        => Ok(await _mediator.Send(new GetStudentsQuery(), ct));

    [HttpPost]
    [ProducesResponseType(typeof(StudentDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<StudentDto>> Add([FromBody] AddStudentBody body, CancellationToken ct)
        => Ok(await _mediator.Send(new AddStudentCommand(body.Name, body.ParentPhone, body.MonthlyFee, body.GroupId), ct));

    [HttpPut("{id:guid}")]
    [ProducesResponseType(typeof(StudentDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<StudentDto>> Update(Guid id, [FromBody] AddStudentBody body, CancellationToken ct)
        => Ok(await _mediator.Send(new UpdateStudentCommand(id, body.Name, body.ParentPhone, body.MonthlyFee, body.GroupId), ct));

    public sealed record PhoneBody(string? ParentPhone);

    [HttpPut("{id:guid}/phone")]
    [ProducesResponseType(typeof(StudentDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<StudentDto>> UpdatePhone(Guid id, [FromBody] PhoneBody body, CancellationToken ct)
        => Ok(await _mediator.Send(new UpdateStudentPhoneCommand(id, body.ParentPhone), ct));

    [HttpDelete("{id:guid}")]
    public async Task<ActionResult> Remove(Guid id, CancellationToken ct)
        => await _mediator.Send(new RemoveStudentCommand(id), ct) ? NoContent() : NotFound();
}
