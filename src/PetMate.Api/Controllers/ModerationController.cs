using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using PetMate.Api.Authorization;
using PetMate.Api.Contracts.Moderation;
using PetMate.Api.Contracts.Responses;
using PetMate.Application.Mediator;
using PetMate.Application.Moderation;

namespace PetMate.Api.Controllers;

/// <summary>Moderación de contenido antes de publicar (spec 004). Responde solo aprobado o no.</summary>
[ApiController]
[Authorize(Policy = AuthorizationPolicies.RequireUser)]
[Route("api/v1/moderation")]
[EnableRateLimiting(UsersController.RateLimitPolicy)]
public sealed class ModerationController(ISender sender) : ControllerBase
{
    [HttpPost("check-text")]
    [ProducesResponseType(typeof(ApiResponse<CheckTextResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<ValidationErrorsData>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status503ServiceUnavailable)]
    public async Task<ObjectResult> CheckText([FromBody] CheckTextRequest request, CancellationToken cancellationToken)
    {
        Response.Headers.CacheControl = "no-store";
        var result = await sender.Send(new CheckTextCommand(request.Text), cancellationToken);
        return result == ModerationStatus.Unavailable
            ? ApiResponseFactory.Create<object?>(StatusCodes.Status503ServiceUnavailable, ApiResponseMessages.ForStatusCode(StatusCodes.Status503ServiceUnavailable), null)
            : ApiResponseFactory.Ok("Texto revisado correctamente.", new CheckTextResponse(result == ModerationStatus.Approved));
    }
}
