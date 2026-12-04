using System.Net;
using Microsoft.Extensions.Logging.Abstractions;
using PetMate.Application.Moderation;
using PetMate.Infrastructure.Moderation;

namespace PetMate.SecurityTests.Moderation;

/// <summary>Adaptador de Azure AI Content Safety: umbral, cabecera de clave y fallo cerrado, con un proveedor falso.</summary>
public sealed class AzureContentSafetyModeratorTests
{
    private sealed class Provider(HttpStatusCode status, string body) : HttpMessageHandler
    {
        public HttpRequestMessage? Request { get; private set; }

        public string? Body { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Request = request;
            Body = request.Content is null ? null : await request.Content.ReadAsStringAsync(cancellationToken);
            return new HttpResponseMessage(status) { Content = new StringContent(body) };
        }
    }

    private static AzureContentSafetyModerator Moderator(Provider provider)
        => new(new HttpClient(provider), new ModerationOptions(new Uri("https://cs.example.com/"), "clave-de-prueba"), NullLogger<AzureContentSafetyModerator>.Instance);

    [Theory]
    [InlineData(0, 2, true)]
    [InlineData(0, 4, false)]
    [InlineData(6, 0, false)]
    [InlineData(2, 0, false)]
    [InlineData(2, 2, false)]
    [InlineData(0, 0, true)]
    public async Task Rejects_from_low_severity_in_hate_and_from_medium_in_violence(int hate, int violence, bool accepted)
    {
        var provider = new Provider(HttpStatusCode.OK, $$"""{"categoriesAnalysis":[{"category":"Hate","severity":{{hate}}},{"category":"Violence","severity":{{violence}}}]}""");

        var result = await Moderator(provider).IsTextAcceptable("hola", CancellationToken.None);

        Assert.Equal(accepted, result);
        Assert.Equal("https://cs.example.com/contentsafety/text:analyze?api-version=2024-09-01", provider.Request!.RequestUri!.ToString());
        Assert.Equal("clave-de-prueba", provider.Request.Headers.GetValues("Ocp-Apim-Subscription-Key").Single());
        Assert.Contains("\"text\":\"hola\"", provider.Body, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Image_is_sent_as_base64_to_image_analyze_and_rejected_from_medium_severity()
    {
        var provider = new Provider(HttpStatusCode.OK, """{"categoriesAnalysis":[{"category":"Sexual","severity":4}]}""");

        var result = await Moderator(provider).IsImageAcceptable(new byte[] { 1, 2, 3 }, CancellationToken.None);

        Assert.False(result);
        Assert.Equal("https://cs.example.com/contentsafety/image:analyze?api-version=2024-09-01", provider.Request!.RequestUri!.ToString());
        Assert.Contains("\"content\":\"AQID\"", provider.Body, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Image_provider_failure_is_reported_as_unavailable()
    {
        await Assert.ThrowsAsync<ModerationUnavailableException>(
            () => Moderator(new Provider(HttpStatusCode.BadRequest, "{}")).IsImageAcceptable(new byte[] { 1 }, CancellationToken.None));
    }

    [Theory]
    [InlineData(HttpStatusCode.InternalServerError, "")]
    [InlineData(HttpStatusCode.TooManyRequests, "{}")]
    [InlineData(HttpStatusCode.OK, "no es json")]
    [InlineData(HttpStatusCode.OK, "{}")]
    public async Task Any_provider_failure_is_reported_as_unavailable(HttpStatusCode status, string body)
    {
        await Assert.ThrowsAsync<ModerationUnavailableException>(() => Moderator(new Provider(status, body)).IsTextAcceptable("hola", CancellationToken.None));
    }

    [Fact]
    public void Options_need_https_and_a_clean_key_and_never_print_it()
    {
        Assert.Null(ModerationOptions.TryRead(_ => null));
        Assert.Null(ModerationOptions.TryRead(name => name == ModerationOptions.UrlVariable ? "http://cs.example.com" : "clave"));
        Assert.Null(ModerationOptions.TryRead(name => name == ModerationOptions.UrlVariable ? "https://cs.example.com" : "cla\nve"));
        var options = ModerationOptions.TryRead(name => name == ModerationOptions.UrlVariable ? "https://cs.example.com" : "clave-secreta");
        Assert.NotNull(options);
        Assert.DoesNotContain("clave-secreta", options.ToString(), StringComparison.Ordinal);
    }
}
