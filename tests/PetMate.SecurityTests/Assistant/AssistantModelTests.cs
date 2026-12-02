using System.Net;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using PetMate.Application.Assistant;
using PetMate.Infrastructure.Assistant;

namespace PetMate.SecurityTests.Assistant;

/// <summary>Adaptador del modelo (pm-171, pm-176) con un proveedor falso: no hay llamadas reales.</summary>
public sealed class AssistantModelTests
{
    private const string Key = "clave-secreta-de-prueba";
    private const string Question = "pregunta-privada";
    private const string Answer = "respuesta-privada";
    private const string Ok = "{\"choices\":[{\"message\":{\"content\":\"respuesta-privada\"}}],\"usage\":{\"prompt_tokens\":12,\"completion_tokens\":3}}";

    private static readonly Dictionary<string, string?> Complete = new()
    {
        [AssistantModelOptions.EnabledVariable] = "true",
        [AssistantModelOptions.UrlVariable] = "https://modelo.example/v1/chat/completions",
        [AssistantModelOptions.KeyVariable] = Key,
        [AssistantModelOptions.ModelVariable] = "modelo-prueba",
        [AssistantModelOptions.BudgetVariable] = "50",
    };

    [Fact]
    public void The_assistant_is_off_unless_the_whole_configuration_is_valid()
    {
        var options = AssistantModelOptions.TryRead(name => Complete.GetValueOrDefault(name));
        Assert.Equal(50, options!.DailyBudget);
        Assert.DoesNotContain(Key, options.ToString(), StringComparison.Ordinal);
        Assert.Null(AssistantModelOptions.TryRead(_ => null));

        foreach (var (name, value) in new (string, string?)[]
        {
            (AssistantModelOptions.EnabledVariable, "false"),
            (AssistantModelOptions.EnabledVariable, null),
            (AssistantModelOptions.UrlVariable, "http://modelo.example/v1"),
            (AssistantModelOptions.UrlVariable, "no-es-url"),
            (AssistantModelOptions.KeyVariable, " "),
            (AssistantModelOptions.KeyVariable, "con\nsalto"),
            (AssistantModelOptions.ModelVariable, null),
            (AssistantModelOptions.BudgetVariable, "0"),
            (AssistantModelOptions.BudgetVariable, "-1"),
            (AssistantModelOptions.BudgetVariable, null),
        })
        {
            Assert.Null(AssistantModelOptions.TryRead(n => n == name ? value : Complete.GetValueOrDefault(n)));
        }
    }

    [Fact]
    public async Task It_sends_the_key_and_messages_and_logs_only_metadata()
    {
        var (model, provider, logs) = Build(HttpStatusCode.OK, Ok);

        var reply = await model.Complete([new(ChatRole.System, "reglas"), new(ChatRole.User, Question)], default);

        Assert.Equal(Answer, reply);
        Assert.Equal($"Bearer {Key}", provider.Authorization);
        using var body = JsonDocument.Parse(provider.Body!);
        Assert.Equal("modelo-prueba", body.RootElement.GetProperty("model").GetString());
        Assert.Equal(["system", "user"], body.RootElement.GetProperty("messages").EnumerateArray().Select(m => m.GetProperty("role").GetString()));
        var log = Assert.Single(logs.Lines);
        Assert.Contains("12", log, StringComparison.Ordinal);
        AssertNoContent(logs);
    }

    [Theory]
    [InlineData(HttpStatusCode.TooManyRequests, "{\"error\":\"detalle-del-proveedor pregunta-privada\"}")]
    [InlineData(HttpStatusCode.InternalServerError, "")]
    [InlineData(HttpStatusCode.OK, "no es json")]
    [InlineData(HttpStatusCode.OK, "{}")]
    [InlineData(HttpStatusCode.OK, "{\"choices\":[]}")]
    [InlineData(HttpStatusCode.OK, "{\"choices\":[{\"message\":{\"content\":null}}]}")]
    [InlineData(HttpStatusCode.OK, "[]")]
    public async Task Provider_errors_become_unavailable_without_details(HttpStatusCode status, string body)
    {
        var (model, _, logs) = Build(status, body);

        var error = await Assert.ThrowsAsync<AssistantUnavailableException>(() => model.Complete([new(ChatRole.User, Question)], default));

        Assert.Null(error.InnerException);
        AssertNoContent(logs);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Network_errors_and_timeouts_become_unavailable(bool network)
    {
        var (model, provider, logs) = Build(HttpStatusCode.OK, Ok);
        provider.Failure = network ? new HttpRequestException("red " + Question) : new TaskCanceledException("timeout");

        await Assert.ThrowsAsync<AssistantUnavailableException>(() => model.Complete([new(ChatRole.User, Question)], default));

        AssertNoContent(logs);
    }

    private static void AssertNoContent(CapturingLogger logs)
        => Assert.All(logs.Lines, line =>
        {
            foreach (var secret in new[] { Key, Question, Answer, "detalle-del-proveedor", "reglas" })
            {
                Assert.DoesNotContain(secret, line, StringComparison.Ordinal);
            }
        });

    private static (OpenAiCompatibleAssistantModel, FakeProvider, CapturingLogger) Build(HttpStatusCode status, string body)
    {
        var provider = new FakeProvider(status, body);
        var logs = new CapturingLogger();
        var options = AssistantModelOptions.TryRead(name => Complete.GetValueOrDefault(name))!;
        return (new OpenAiCompatibleAssistantModel(new HttpClient(provider), options, logs), provider, logs);
    }

    private sealed class FakeProvider(HttpStatusCode status, string response) : HttpMessageHandler
    {
        public string? Authorization { get; private set; }

        public string? Body { get; private set; }

        public Exception? Failure { get; set; }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            if (Failure is not null)
            {
                throw Failure;
            }

            Authorization = request.Headers.Authorization?.ToString();
            Body = await request.Content!.ReadAsStringAsync(cancellationToken);
            return new HttpResponseMessage(status) { Content = new StringContent(response, Encoding.UTF8, "application/json") };
        }
    }

    private sealed class CapturingLogger : ILogger<OpenAiCompatibleAssistantModel>
    {
        public List<string> Lines { get; } = [];

        public IDisposable? BeginScope<TState>(TState state)
            where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
            => Lines.Add(formatter(state, exception) + exception);
    }
}
