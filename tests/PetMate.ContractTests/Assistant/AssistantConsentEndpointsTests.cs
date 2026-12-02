using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using PetMate.ContractTests.Authentication;
using PetMate.ContractTests.Support;

namespace PetMate.ContractTests.Assistant;

/// <summary>Contrato HTTP del consentimiento del asistente (pm-170). Es propio: la cuenta sale del token.</summary>
[Collection(ApiEnvironmentGroup.Name)]
public sealed class AssistantConsentEndpointsTests
{
    [Trait("Endpoint", "assistant-consent-get")]
    [Fact]
    public async Task Get_returns_not_accepted_when_nothing_was_saved()
    {
        using var factory = new AuthFlowFactory();
        using var client = await Owner(factory, "ana@example.com");

        var data = await Data(client);

        Assert.False(data.GetProperty("accepted").GetBoolean());
        Assert.Equal(JsonValueKind.Null, data.GetProperty("updatedAtUtc").ValueKind);
    }

    [Trait("Endpoint", "assistant-consent-update")]
    [Fact]
    public async Task Consent_can_be_accepted_and_withdrawn_per_account()
    {
        using var factory = new AuthFlowFactory();
        using var ana = await Owner(factory, "ana@example.com");
        using var luis = await Owner(factory, "luis@example.com");

        using var accept = await Put(ana, "{\"accepted\":true}");
        Assert.Equal(HttpStatusCode.OK, accept.StatusCode);
        Assert.True((await Data(ana)).GetProperty("accepted").GetBoolean());
        Assert.False((await Data(luis)).GetProperty("accepted").GetBoolean());

        using var withdraw = await Put(ana, "{\"accepted\":false}");
        Assert.Equal(HttpStatusCode.OK, withdraw.StatusCode);
        var data = await Data(ana);
        Assert.False(data.GetProperty("accepted").GetBoolean());
        Assert.Equal(JsonValueKind.String, data.GetProperty("updatedAtUtc").ValueKind);
    }

    [Trait("Endpoint", "assistant-consent-update")]
    [Theory]
    [InlineData("{}")]
    [InlineData("{\"accepted\":null}")]
    [InlineData("{\"accepted\":\"si\"}")]
    [InlineData("{\"accepted\":true,\"userId\":\"00000000-0000-0000-0000-000000000001\"}")]
    [InlineData("no es json")]
    public async Task Update_with_invalid_body_returns_400(string body)
    {
        using var factory = new AuthFlowFactory();
        using var client = await Owner(factory, "ana@example.com");

        using var response = await Put(client, body);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.False((await Data(client)).GetProperty("accepted").GetBoolean());
    }

    [Trait("Endpoint", "assistant-consent-get")]
    [Trait("Endpoint", "assistant-consent-update")]
    [Fact]
    public async Task Consent_requires_authentication()
    {
        using var factory = new AuthFlowFactory();
        using var client = factory.CreateClient();

        using var get = await client.GetAsync("/api/v1/assistant-consent/get");
        using var put = await Put(client, "{\"accepted\":true}");

        Assert.Equal(HttpStatusCode.Unauthorized, get.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, put.StatusCode);
    }

    private static async Task<JsonElement> Data(HttpClient client)
    {
        using var response = await client.GetAsync("/api/v1/assistant-consent/get");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return document.RootElement.GetProperty("data").Clone();
    }

    private static async Task<HttpResponseMessage> Put(HttpClient client, string body)
    {
        using var content = new StringContent(body, Encoding.UTF8, "application/json");
        return await client.PutAsync("/api/v1/assistant-consent/update", content);
    }

    private static async Task<HttpClient> Owner(AuthFlowFactory factory, string email)
    {
        using var anonymous = factory.CreateClient();
        using var response = await anonymous.PostAsync("/api/v1/auth/register", new StringContent(
            $"{{\"displayName\":\"Ana\",\"email\":\"{email}\",\"password\":\"contrasena-segura-123\"}}", Encoding.UTF8, "application/json"));
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", document.RootElement.GetProperty("data").GetProperty("accessToken").GetString());
        return client;
    }
}
