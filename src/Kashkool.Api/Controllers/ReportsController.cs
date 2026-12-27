using Kashkool.Api.Reports;
using Kashkool.Application.Reports;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Kashkool.Api.Controllers;

[ApiController]
[Route("api/reports")]
[Authorize]
public sealed class ReportsController : ControllerBase
{
    private readonly IMediator _mediator;
    private readonly PdfReportService _pdf;

    public ReportsController(IMediator mediator, PdfReportService pdf)
    {
        _mediator = mediator;
        _pdf = pdf;
    }

    [HttpGet("student/{studentId:guid}/{year:int}/{month:int}")]
    public async Task<IActionResult> Student(Guid studentId, int year, int month, CancellationToken ct)
    {
        var report = await _mediator.Send(new GetStudentReportQuery(studentId, year, month), ct);
        var bytes = _pdf.BuildStudentReport(report);
        return File(bytes, "application/pdf", $"kashkool-student-{year}-{month:00}.pdf");
    }

    [HttpGet("group/{groupId:guid}/{year:int}/{month:int}")]
    public async Task<IActionResult> Group(Guid groupId, int year, int month, CancellationToken ct)
    {
        var report = await _mediator.Send(new GetGroupReportQuery(groupId, year, month), ct);
        var bytes = _pdf.BuildGroupReport(report);
        return File(bytes, "application/pdf", $"kashkool-group-{year}-{month:00}.pdf");
    }
}
