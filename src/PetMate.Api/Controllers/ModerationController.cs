using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using PetMate.Api.Authorization;
using PetMate.Api.Contracts.Images;
using PetMate.Api.Contracts.Moderation;
using PetMate.Application.Images;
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

    /// <summary>
    /// Revisa una imagen antes de publicarla. Cuerpo <c>multipart/form-data</c> con el campo <c>file</c>: JPEG, PNG, WebP,
    /// GIF, BMP o TIFF de hasta 4 MB (tope de Azure); el tipo se deduce de los bytes. No se guarda.
    /// </summary>
    [HttpPost("check-image")]
    [DisableFormValueModelBinding]
    [ProducesResponseType(typeof(ApiResponse<CheckImageResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status413PayloadTooLarge)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status503ServiceUnavailable)]
    public async Task<ObjectResult> CheckImage(CancellationToken cancellationToken)
    {
        Response.Headers.CacheControl = "no-store";
        var (rejection, photo) = await PhotoUploadReader.Read(Request, ImageContainer.ModerationCheck, cancellationToken);
        if (PhotoResponses.Rejected(rejection, ImageContainer.ModerationCheck) is { } error)
        {
            return error;
        }

        using var accepted = photo!;
        var result = await sender.Send(new CheckImageCommand(accepted.Content.GetBuffer().AsMemory(0, (int)accepted.Content.Length)), cancellationToken);
        return result == ModerationStatus.Unavailable
            ? ApiResponseFactory.Create<object?>(StatusCodes.Status503ServiceUnavailable, ApiResponseMessages.ForStatusCode(StatusCodes.Status503ServiceUnavailable), null)
            : ApiResponseFactory.Ok("Imagen revisada correctamente.", new CheckImageResponse(result == ModerationStatus.Approved));
    }
}
