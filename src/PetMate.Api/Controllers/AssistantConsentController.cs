using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using PetMate.Api.Authorization;
using PetMate.Api.Contracts.Assistant;
using PetMate.Api.Contracts.Responses;
using PetMate.Application.Assistant;
using PetMate.Application.Mediator;

namespace PetMate.Api.Controllers;

/// <summary>Consentimiento propio para el asistente de IA (pm-170). La cuenta sale solo del token de acceso.</summary>
[ApiController]
[Authorize(Policy = AuthorizationPolicies.RequireUser)]
[Route("api/v1/assistant-consent")]
[EnableRateLimiting(UsersController.RateLimitPolicy)]
public sealed class AssistantConsentController(ISender sender) : ControllerBase
{
    [HttpGet("get")]
    [ProducesResponseType(typeof(ApiResponse<AssistantConsentResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    public async Task<ObjectResult> Get(CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(User.FindFirst("sub")?.Value, out var userId))
        {
            return Unauthenticated();
        }

        var consent = await sender.Send(new GetAssistantConsentQuery(userId), cancellationToken);
        return ApiResponseFactory.Ok("Consentimiento obtenido correctamente.", ToResponse(consent));
    }

    [HttpPut("update")]
    [ProducesResponseType(typeof(ApiResponse<AssistantConsentResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<ValidationErrorsData>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    public async Task<ObjectResult> Update([FromBody] UpdateAssistantConsentRequest request, CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(User.FindFirst("sub")?.Value, out var userId))
        {
            return Unauthenticated();
        }

        var consent = await sender.Send(new UpdateAssistantConsentCommand(userId, request.Accepted), cancellationToken);
        return ApiResponseFactory.Ok("Consentimiento actualizado correctamente.", ToResponse(consent));
    }

    private static ObjectResult Unauthenticated() => ApiResponseFactory.Create<object?>(
        StatusCodes.Status401Unauthorized, ApiResponseMessages.ForStatusCode(StatusCodes.Status401Unauthorized), null);

    private static AssistantConsentResponse ToResponse(AssistantConsent c) => new(c.Accepted, c.UpdatedAtUtc);
}
