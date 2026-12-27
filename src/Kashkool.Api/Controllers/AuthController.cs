using Kashkool.Application.Auth;
using Kashkool.Application.Common;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Kashkool.Api.Controllers;

[ApiController]
[Route("api/auth")]
[AllowAnonymous]
public sealed class AuthController : ControllerBase
{
    private readonly IMediator _mediator;

    public AuthController(IMediator mediator) => _mediator = mediator;

    public sealed record RegisterBody(string Email, string Password, string WorkspaceName);
    public sealed record LoginBody(string Email, string Password);
    public sealed record RefreshBody(string RefreshToken);

    /// <summary>Creates a workspace and its owner account, returns access + refresh tokens.</summary>
    [HttpPost("register")]
    [ProducesResponseType(typeof(AuthResult), StatusCodes.Status200OK)]
    public async Task<ActionResult<AuthResult>> Register([FromBody] RegisterBody body, CancellationToken ct)
        => Ok(await _mediator.Send(new RegisterCommand(body.Email, body.Password, body.WorkspaceName), ct));

    [HttpPost("login")]
    [ProducesResponseType(typeof(AuthResult), StatusCodes.Status200OK)]
    public async Task<ActionResult<AuthResult>> Login([FromBody] LoginBody body, CancellationToken ct)
        => Ok(await _mediator.Send(new LoginCommand(body.Email, body.Password), ct));

    [HttpPost("refresh")]
    [ProducesResponseType(typeof(AuthResult), StatusCodes.Status200OK)]
    public async Task<ActionResult<AuthResult>> Refresh([FromBody] RefreshBody body, CancellationToken ct)
        => Ok(await _mediator.Send(new RefreshCommand(body.RefreshToken), ct));

    /// <summary>Opens a fresh sample workspace so the app is usable without any signup screen.</summary>
    [HttpPost("demo")]
    [ProducesResponseType(typeof(AuthResult), StatusCodes.Status200OK)]
    public async Task<ActionResult<AuthResult>> Demo(CancellationToken ct)
        => Ok(await _mediator.Send(new DemoLoginCommand(), ct));
}
