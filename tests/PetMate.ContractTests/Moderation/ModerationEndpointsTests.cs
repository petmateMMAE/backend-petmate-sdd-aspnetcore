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

    public List<int> ImageCalls { get; } = [];

    public bool Fail { get; set; }

    public Task<bool> IsImageAcceptable(ReadOnlyMemory<byte> image, CancellationToken cancellationToken)
    {
        ImageCalls.Add(image.Length);
        return Fail ? throw new ModerationUnavailableException() : Task.FromResult(image.Span.IndexOf("PROHIBIDO"u8) < 0);
    }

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
    [Theory]
    [InlineData("eres un pendejo", false)]
    [InlineData("PU7O el que lo lea", false)]
    [InlineData("qué chingaderaaa", false)]
    [InlineData("hijo de puta", false)]
    [InlineData("mi perra se llama Luna y es muy cariñosa", true)]
    [InlineData("hay una disputa por la computadora", true)]
    public async Task Check_rejects_profanity_without_calling_the_provider_and_keeps_pet_words(string text, bool approved)
    {
        using var factory = new AuthFlowFactory();
        var client = await Login(factory);

        using var response = await Post(client, $"{{\"text\":{JsonSerializer.Serialize(text)}}}");
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(approved, document.RootElement.GetProperty("data").GetProperty("approved").GetBoolean());
        Assert.Equal(approved ? 1 : 0, factory.Moderator.Calls.Count);
    }

    [Trait("Endpoint", "moderation-check-text")]
    [Fact]
    public async Task Profanity_is_rejected_even_when_the_provider_is_down()
    {
        using var factory = new AuthFlowFactory();
        var client = await Login(factory);
        factory.Moderator.Fail = true;

        using var response = await Post(client, "{\"text\":\"qué pendejo\"}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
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

    [Trait("Endpoint", "moderation-check-image")]
    [Theory]
    [InlineData("png", true)]
    [InlineData("gif", true)]
    [InlineData("bmp", true)]
    [InlineData("tiff", true)]
    [InlineData("png-prohibido", false)]
    public async Task Check_image_accepts_any_image_format_and_returns_only_approved(string kind, bool approved)
    {
        using var factory = new AuthFlowFactory();
        var client = await Login(factory);

        using var response = await PostImage(client, ImageBytes(kind));
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.True(response.Headers.CacheControl!.NoStore);
        var data = document.RootElement.GetProperty("data");
        Assert.Equal(["approved"], data.EnumerateObject().Select(p => p.Name));
        Assert.Equal(approved, data.GetProperty("approved").GetBoolean());
    }

    [Trait("Endpoint", "moderation-check-image")]
    [Fact]
    public async Task Check_image_rejects_non_images_and_oversized_files_without_calling_the_moderator()
    {
        using var factory = new AuthFlowFactory();
        var client = await Login(factory);

        using var text = await PostImage(client, "%PDF-1.4 no soy una imagen"u8.ToArray());
        using var big = await PostImage(client, [.. ImageBytes("png"), .. new byte[(4 * 1024 * 1024) + 1]]);
        using var empty = await client.PostAsync(new Uri(ImageRoute, UriKind.Relative), new MultipartFormDataContent("limite-de-prueba"));

        Assert.Equal(HttpStatusCode.BadRequest, text.StatusCode);
        Assert.Equal(HttpStatusCode.RequestEntityTooLarge, big.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, empty.StatusCode);
        Assert.Empty(factory.Moderator.ImageCalls);
    }

    [Trait("Endpoint", "moderation-check-image")]
    [Fact]
    public async Task Check_image_requires_authentication()
    {
        using var factory = new AuthFlowFactory();
        using var client = factory.CreateClient();

        using var response = await PostImage(client, ImageBytes("png"));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Empty(factory.Moderator.ImageCalls);
    }

    [Trait("Endpoint", "moderation-check-image")]
    [Fact]
    public async Task Check_image_returns_503_when_the_moderator_is_unavailable()
    {
        using var factory = new AuthFlowFactory();
        var client = await Login(factory);
        factory.Moderator.Fail = true;

        using var response = await PostImage(client, ImageBytes("png"));

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
    }

    private const string ImageRoute = "/api/v1/moderation/check-image";

    private static byte[] ImageBytes(string kind) => kind switch
    {
        "gif" => "GIF89a....."u8.ToArray(),
        "bmp" => "BM........."u8.ToArray(),
        "tiff" => [0x49, 0x49, 0x2A, 0x00, 1, 2, 3, 4],
        "png-prohibido" => [.. ImageBytes("png"), .. "PROHIBIDO"u8.ToArray()],
        _ => [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 1, 2, 3, 4],
    };

    private static async Task<HttpResponseMessage> PostImage(HttpClient client, byte[] bytes)
    {
        using var content = new MultipartFormDataContent("limite-de-prueba");
        content.Add(new ByteArrayContent(bytes), "file", "foto.bin");
        return await client.PostAsync(new Uri(ImageRoute, UriKind.Relative), content);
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
