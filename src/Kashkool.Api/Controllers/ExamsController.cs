using Kashkool.Application.Common;
using Kashkool.Application.Exams;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Kashkool.Api.Controllers;

[ApiController]
[Route("api/exams")]
[Authorize]
public sealed class ExamsController : ControllerBase
{
    private readonly IMediator _mediator;

    public ExamsController(IMediator mediator) => _mediator = mediator;

    public sealed record CreateExamBody(Guid GroupId, string Title, DateOnly Date, decimal MaxScore);
    public sealed record SetGradeBody(Guid StudentId, decimal? Score);

    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<ExamDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<ExamDto>>> Get([FromQuery] Guid? groupId, CancellationToken ct)
        => Ok(await _mediator.Send(new GetExamsQuery(groupId), ct));

    [HttpPost]
    [ProducesResponseType(typeof(ExamDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<ExamDto>> Create([FromBody] CreateExamBody body, CancellationToken ct)
        => Ok(await _mediator.Send(new CreateExamCommand(body.GroupId, body.Title, body.Date, body.MaxScore), ct));

    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(ExamDetailDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<ExamDetailDto>> GetOne(Guid id, CancellationToken ct)
        => Ok(await _mediator.Send(new GetExamQuery(id), ct));

    [HttpPut("{id:guid}/grades")]
    [ProducesResponseType(typeof(ExamDetailDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<ExamDetailDto>> SetGrade(Guid id, [FromBody] SetGradeBody body, CancellationToken ct)
        => Ok(await _mediator.Send(new SetGradeCommand(id, body.StudentId, body.Score), ct));

    [HttpGet("students/{studentId:guid}/progress")]
    [ProducesResponseType(typeof(StudentProgressDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<StudentProgressDto>> Progress(Guid studentId, CancellationToken ct)
        => Ok(await _mediator.Send(new GetStudentProgressQuery(studentId), ct));
}
