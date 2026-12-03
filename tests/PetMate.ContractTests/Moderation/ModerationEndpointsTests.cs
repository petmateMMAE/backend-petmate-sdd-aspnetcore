using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using PetMate.Application.Moderation;
using PetMate.ContractTests.Authentication;
using PetMate.ContractTests.Support;

namespace PetMate.ContractTests.Moderation;

/// <summary>Moderador falso: aprueba salvo que el texto contenga «PROHIBIDO»; <see cref="Fail"/> simula que el proveedor no responde.</summary>
public sealed class FakeContentModerator : IContentModerator
{
    public List<string> Calls { get; } = [];

    public bool Fail { get; set; }

    public Task<bool> IsTextAcceptable(string text, CancellationToken cancellationToken)
    {
        Calls.Add(text);
        return Fail ? throw new ModerationUnavailableException() : Task.FromResult(!text.Contains("PROHIBIDO", StringComparison.Ordinal));
    }
}

/// <summary>Contrato de <c>moderation/check-text</c> (spec 004, T-002) con un moderador falso.</summary>
[Collection(ApiEnvironmentGroup.Name)]
public sealed class ModerationEndpointsTests
{
    private const string Route = "/api/v1/moderation/check-text";

    [Trait("Endpoint", "moderation-check-text")]
    [Theory]
    [InlineData("Hola, mi perro se llama Firulais", true)]
    [InlineData("texto PROHIBIDO", false)]
    public async Task Check_returns_only_approved_true_or_false(string text, bool approved)
    {
        using var factory = new AuthFlowFactory();
        var client = await Login(factory);

        using var response = await Post(client, $"{{\"text\":{JsonSerializer.Serialize(text)}}}");
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.True(response.Headers.CacheControl!.NoStore);
        var data = document.RootElement.GetProperty("data");
        Assert.Equal(["approved"], data.EnumerateObject().Select(p => p.Name));
        Assert.Equal(approved, data.GetProperty("approved").GetBoolean());
    }

    [Trait("Endpoint", "moderation-check-text")]
    [Fact]
    public async Task Invalid_bodies_return_400_without_calling_the_moderator()
    {
        using var factory = new AuthFlowFactory();
        var client = await Login(factory);
        string[] bodies = ["{}", "no es json", "{\"text\":\" \"}", $"{{\"text\":\"{new string('a', 2001)}\"}}", "{\"text\":\"hola\",\"extra\":1}"];

        foreach (var body in bodies)
        {
            using var response = await Post(client, body);
            Assert.True(response.StatusCode == HttpStatusCode.BadRequest, $"{response.StatusCode}: {body}");
        }

        Assert.Empty(factory.Moderator.Calls);
    }

    [Trait("Endpoint", "moderation-check-text")]
    [Fact]
    public async Task Check_requires_authentication()
    {
        using var factory = new AuthFlowFactory();
        using var client = factory.CreateClient();

        using var response = await Post(client, "{\"text\":\"hola\"}");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Empty(factory.Moderator.Calls);
    }

    [Trait("Endpoint", "moderation-check-text")]
    [Fact]
    public async Task When_the_moderator_is_unavailable_returns_503()
    {
        using var factory = new AuthFlowFactory();
        var client = await Login(factory);
        factory.Moderator.Fail = true;

        using var response = await Post(client, "{\"text\":\"hola\"}");

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
    }

    private static async Task<HttpResponseMessage> Post(HttpClient client, string body)
    {
        using var content = new StringContent(body, Encoding.UTF8, "application/json");
        return await client.PostAsync(Route, content);
    }

    private static async Task<HttpClient> Login(AuthFlowFactory factory)
    {
        using var anonymous = factory.CreateClient();
        using var register = await anonymous.PostAsync("/api/v1/auth/register", new StringContent(
            "{\"displayName\":\"Ana\",\"email\":\"ana@example.com\",\"password\":\"contrasena-segura-123\"}", Encoding.UTF8, "application/json"));
        Assert.Equal(HttpStatusCode.Created, register.StatusCode);
        using var tokens = JsonDocument.Parse(await register.Content.ReadAsStringAsync());
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", tokens.RootElement.GetProperty("data").GetProperty("accessToken").GetString());
        return client;
    }
}
