using System.Net;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Logging.Abstractions;
using PetMate.Infrastructure.Mail;

namespace PetMate.SecurityTests.Mail;

/// <summary>Correo por Azure Communication Services: lectura de la cadena de conexión, firma HMAC y fallo cerrado.</summary>
public sealed class AcsEmailSenderTests
{
    private static readonly string Key = Convert.ToBase64String(Encoding.UTF8.GetBytes("clave-de-prueba-clave-de-prueba"));

    private sealed class Provider(HttpStatusCode status) : HttpMessageHandler
    {
        public HttpRequestMessage? Request { get; private set; }

        public string? Body { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Request = request;
            Body = request.Content is null ? null : await request.Content.ReadAsStringAsync(cancellationToken);
            return new HttpResponseMessage(status);
        }
    }

    private static AcsEmailSender Sender(Provider provider)
        => new(new HttpClient(provider), new AcsEmailOptions(new Uri("https://acs.example.com/"), Key, "DoNotReply@x.azurecomm.net"), TimeProvider.System, NullLogger<AcsEmailSender>.Instance);

    [Fact]
    public void Reads_endpoint_and_key_from_the_connection_string()
    {
        var read = new Dictionary<string, string> { ["ACS_CONNECTION_STRING"] = $"endpoint=https://acs.example.com/;accesskey={Key}", ["ACS_EMAIL_FROM"] = "DoNotReply@x.azurecomm.net" };

        var options = AcsEmailOptions.TryRead(name => read.GetValueOrDefault(name));

        Assert.NotNull(options);
        Assert.Equal("acs.example.com", options.Endpoint.Host);
    }

    [Theory]
    [InlineData("", "a@b.c")]
    [InlineData("endpoint=http://inseguro/;accesskey=abc", "a@b.c")]
    [InlineData("endpoint=https://acs.example.com/;accesskey=abc", "")]
    public void Without_a_complete_and_secure_configuration_nothing_is_read(string connection, string from)
    {
        var read = new Dictionary<string, string> { ["ACS_CONNECTION_STRING"] = connection, ["ACS_EMAIL_FROM"] = from };

        Assert.Null(AcsEmailOptions.TryRead(name => read.GetValueOrDefault(name)));
    }

    [Fact]
    public async Task Sends_the_code_signed_with_hmac_and_the_destination()
    {
        var provider = new Provider(HttpStatusCode.Accepted);

        var sent = await Sender(provider).SendPasswordReset("ana@example.com", "TOKEN-ABC", CancellationToken.None);

        Assert.True(sent);
        var request = provider.Request!;
        Assert.Equal("https://acs.example.com/emails:send?api-version=2023-03-31", request.RequestUri!.ToString());
        Assert.Contains("TOKEN-ABC", provider.Body, StringComparison.Ordinal);
        Assert.Contains("ana@example.com", provider.Body, StringComparison.Ordinal);
        var date = request.Headers.GetValues("x-ms-date").Single();
        var hash = Convert.ToBase64String(SHA256.HashData(Encoding.UTF8.GetBytes(provider.Body!)));
        Assert.Equal(hash, request.Headers.GetValues("x-ms-content-sha256").Single());
        var expected = Convert.ToBase64String(HMACSHA256.HashData(Convert.FromBase64String(Key), Encoding.UTF8.GetBytes($"POST\n/emails:send?api-version=2023-03-31\n{date};acs.example.com;{hash}")));
        Assert.EndsWith("Signature=" + expected, request.Headers.GetValues("Authorization").Single(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_rejection_from_the_provider_returns_false()
    {
        Assert.False(await Sender(new Provider(HttpStatusCode.Unauthorized)).SendPasswordReset("ana@example.com", "T", CancellationToken.None));
    }
}
