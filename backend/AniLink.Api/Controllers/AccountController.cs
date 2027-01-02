using AniLink.Api.Data.Account;
using AniLink.Api.DebridLink;
using AniLink.Api.Helpers;
using DebridLinkSharp;
using Microsoft.AspNetCore.Mvc;

namespace AniLink.Api.Controllers;

[ApiController]
[Route("api/account")]
public sealed class AccountController(DebridLinkService debridLink, ILogger<AccountController> logger) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Get(CancellationToken cancellationToken)
    {
        try
        {
            return Ok(AccountResponse.From(
                await debridLink.GetAccountAsync(cancellationToken),
                await debridLink.GetLimitsAsync(cancellationToken)));
        }
        catch (DebridLinkException exception)
        {
            return Failed(exception);
        }
    }

    // DELETE, because a web page elsewhere cannot send it here without a preflight that is never answered
    [HttpDelete("links")]
    public async Task<IActionResult> RemoveLinks(CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await debridLink.RemoveAllLinksAsync(cancellationToken));
        }
        catch (DebridLinkException exception)
        {
            return Failed(exception);
        }
    }

    private ObjectResult Failed(DebridLinkException exception)
    {
        logger.LogWarning("Debrid-Link failed: {Message}", LogSafe.OneLine(exception.Message));

        var timedOut = exception is DebridLinkServiceException { Error: DebridLinkServiceError.Timeout };

        return StatusCode(timedOut ? StatusCodes.Status504GatewayTimeout : StatusCodes.Status502BadGateway, exception.Message);
    }
}