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

/// <summary>Asistente sobre una mascota propia (pm-173). La cuenta sale solo del token de acceso.</summary>
[ApiController]
[Authorize(Policy = AuthorizationPolicies.RequireUser)]
[Route("api/v1/assistant")]
[EnableRateLimiting(UsersController.RateLimitPolicy)]
public sealed class AssistantController(ISender sender) : ControllerBase
{
    [HttpPost("ask")]
    [ProducesResponseType(typeof(ApiResponse<AskAssistantResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<ValidationErrorsData>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status429TooManyRequests)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status503ServiceUnavailable)]
    public async Task<ObjectResult> Ask([FromBody] AskAssistantRequest request, CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(User.FindFirst("sub")?.Value, out var userId))
        {
            return Status(StatusCodes.Status401Unauthorized);
        }

        // pm-176#CA-03: la respuesta lleva datos de la mascota; ningún intermediario debe guardarla.
        Response.Headers.CacheControl = "no-store";
        var history = request.History?.Select(t => t is null ? null : new AssistantTurn(t.Role, t.Content)).ToArray();
        var result = await sender.Send(new AskAssistantCommand(userId, request.PetId ?? Guid.Empty, request.Question, history), cancellationToken);
        switch (result.Status)
        {
            case AssistantStatus.Ok:
                return ApiResponseFactory.Ok("Respuesta generada correctamente.", new AskAssistantResponse(result.Answer!, AssistantPrompt.Disclaimer));
            case AssistantStatus.ConsentRequired:
                return ApiResponseFactory.Create<object?>(StatusCodes.Status403Forbidden, "Acepta el consentimiento del asistente para usarlo.", null);
            case AssistantStatus.PetNotFound:
                return ApiResponseFactory.Create<object?>(StatusCodes.Status404NotFound, "Mascota no encontrada.", null);
            case AssistantStatus.QuotaExceeded:
                var seconds = (int)Math.Ceiling(Math.Max(1, (result.RetryAfter ?? TimeSpan.FromSeconds(1)).TotalSeconds));
                Response.Headers.RetryAfter = seconds.ToString(System.Globalization.CultureInfo.InvariantCulture);
                return ApiResponseFactory.Create<object?>(StatusCodes.Status429TooManyRequests, "Se alcanzó el límite diario de preguntas.", null);
            default:
                return Status(StatusCodes.Status503ServiceUnavailable);
        }
    }

    private static ObjectResult Status(int code) => ApiResponseFactory.Create<object?>(code, ApiResponseMessages.ForStatusCode(code), null);
}
