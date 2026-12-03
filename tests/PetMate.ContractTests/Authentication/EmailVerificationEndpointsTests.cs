using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using PetMate.ContractTests.Support;

namespace PetMate.ContractTests.Authentication;

/// <summary>Contrato HTTP de la verificación de correo (pm-178): código de 6 dígitos, un solo uso, límites y autenticación.</summary>
[Collection(ApiEnvironmentGroup.Name)]
public sealed class EmailVerificationEndpointsTests
{
    private const string Password = "contrasena-segura-123";

    [Trait("Endpoint", "users-me-resend-verification")]
    [Trait("Endpoint", "users-me-verify-email")]
    [Fact]
    public async Task Resend_then_verify_marks_the_code_as_used()
    {
        using var factory = new AuthFlowFactory();
        using var client = await Register(factory);

        using var resend = await Send(client, "users/me/resend-verification", null);
        var code = Assert.Single(factory.Email.VerificationSent).Code;
        using var ok = await Send(client, "users/me/verify-email", $"{{\"code\":\"{code}\"}}");
        using var again = await Send(client, "users/me/verify-email", $"{{\"code\":\"{code}\"}}");

        Assert.Equal(HttpStatusCode.OK, resend.StatusCode);
        Assert.Equal(HttpStatusCode.OK, ok.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, again.StatusCode);
    }

    [Trait("Endpoint", "users-me-verify-email")]
    [Theory]
    [InlineData("{}")]
    [InlineData("{\"code\":\"12345\"}")]
    [InlineData("{\"code\":\"abcdef\"}")]
    [InlineData("{\"code\":\"000000\"}")]
    [InlineData("{\"code\":\"123456\",\"userId\":\"x\"}")]
    public async Task A_malformed_or_wrong_code_returns_400(string body)
    {
        using var factory = new AuthFlowFactory();
        using var client = await Register(factory);
        await Send(client, "users/me/resend-verification", null);

        using var response = await Send(client, "users/me/verify-email", body);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Trait("Endpoint", "users-me-resend-verification")]
    [Trait("Endpoint", "users-me-verify-email")]
    [Fact]
    public async Task Verification_endpoints_require_authentication()
    {
        using var factory = new AuthFlowFactory();
        using var client = factory.CreateClient();

        using var resend = await Send(client, "users/me/resend-verification", null);
        using var verify = await Send(client, "users/me/verify-email", "{\"code\":\"123456\"}");

        Assert.Equal(HttpStatusCode.Unauthorized, resend.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, verify.StatusCode);
    }

    [Trait("Endpoint", "users-me-resend-verification")]
    [Fact]
    public async Task Resending_a_fourth_time_returns_429_with_retry_after()
    {
        using var factory = new AuthFlowFactory();
        using var client = await Register(factory);
        for (var i = 0; i < 3; i++)
        {
            using var ok = await Send(client, "users/me/resend-verification", null);
            Assert.Equal(HttpStatusCode.OK, ok.StatusCode);
        }

        using var limited = await Send(client, "users/me/resend-verification", null);

        Assert.Equal((HttpStatusCode)429, limited.StatusCode);
        Assert.True(limited.Headers.Contains("Retry-After"));
    }

    private static async Task<HttpClient> Register(AuthFlowFactory factory)
    {
        using var anonymous = factory.CreateClient();
        using var response = await Send(anonymous, "auth/register", $"{{\"displayName\":\"Ana\",\"email\":\"ana@example.com\",\"password\":\"{Password}\"}}");
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", document.RootElement.GetProperty("data").GetProperty("accessToken").GetString());
        return client;
    }

    private static async Task<HttpResponseMessage> Send(HttpClient client, string route, string? body)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/{route}");
        request.Content = new StringContent(body ?? string.Empty, Encoding.UTF8, "application/json");
        return await client.SendAsync(request);
    }
}
