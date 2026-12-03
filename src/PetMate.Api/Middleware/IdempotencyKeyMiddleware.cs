using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Http;
using PetMate.Api.Contracts.Responses;
using PetMate.Application.Caching;

namespace PetMate.Api.Middleware;

/// <summary>
/// Soporte de <c>Idempotency-Key</c> en escrituras (POST/PUT/PATCH/DELETE) de usuarios autenticados. El cliente Android
/// reenvía la misma clave al reintentar una operación cuya respuesta se perdió (D-15).
///
/// DISEÑO: solo se guarda una MARCA de "ya procesada" (usuario + método + ruta + clave, en hash), nunca el cuerpo de la
/// respuesta: la política de caché prohíbe guardar datos clínicos o personales. La marca se escribe únicamente cuando la
/// primera ejecución respondió 2xx; si falló, el reintento se ejecuta normal. Un repetido responde 200 con un mensaje fijo
/// y sin datos, sin volver a ejecutar la escritura. LÍMITE: dos peticiones simultáneas con la misma clave pueden ejecutarse
/// ambas (no hay bloqueo); el caso que cubre es el reintento tras una respuesta perdida.
/// </summary>
public sealed class IdempotencyKeyMiddleware(RequestDelegate next)
{
    public const string HeaderName = "Idempotency-Key";
    public const string ReplayMessage = "Operación ya procesada.";
    public static readonly TimeSpan Retention = CacheTtl.Maximum;

    private const string Area = "idem";

    public async Task InvokeAsync(HttpContext context, ICacheStore store)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(store);

        if (!IsWrite(context.Request.Method)
            || context.User.FindFirst("sub")?.Value is not { Length: > 0 } subject
            || context.Request.Headers[HeaderName].ToString() is not { Length: > 0 and <= 128 } clientKey)
        {
            await next(context);
            return;
        }

        var key = CacheKey.Create(Area, Hash($"{subject}|{context.Request.Method}|{context.Request.Path}|{clientKey}"));

        if (await store.Read(key, context.RequestAborted) is not null)
        {
            await ApiResponseFactory.WriteAsync<object?>(context, StatusCodes.Status200OK, ReplayMessage, null);
            return;
        }

        await next(context);

        if (context.Response.StatusCode is >= 200 and < 300)
        {
            await store.Write(key, "1", Retention, CancellationToken.None);
        }
    }

    private static bool IsWrite(string method)
        => HttpMethods.IsPost(method) || HttpMethods.IsPut(method) || HttpMethods.IsPatch(method) || HttpMethods.IsDelete(method);

    private static string Hash(string value) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value)));
}
