using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using PetMate.Api.Middleware;
using PetMate.Application.Caching;

namespace PetMate.ContractTests.Idempotency;

/// <summary>Idempotency-Key: una escritura repetida con la misma clave no se ejecuta dos veces (D-15 del cliente Android).</summary>
[Trait("Endpoint", "transversal")]
public sealed class IdempotencyKeyMiddlewareTests
{
    private sealed class MemoryStore : ICacheStore
    {
        public Dictionary<string, string> Data { get; } = [];
        public Task<string?> Read(CacheKey key, CancellationToken ct) => Task.FromResult(Data.GetValueOrDefault(key.Value));
        public Task<bool> Write(CacheKey key, string value, TimeSpan ttl, CancellationToken ct)
        {
            Data[key.Value] = value;
            return Task.FromResult(true);
        }
        public Task<bool> Remove(CacheKey key, CancellationToken ct) => Task.FromResult(Data.Remove(key.Value));
    }

    private static DefaultHttpContext Request(string method, string? key, string? user = "u1", string path = "/api/v1/pets/create")
    {
        var context = new DefaultHttpContext();
        context.Request.Method = method;
        context.Request.Path = path;
        context.Response.Body = new MemoryStream();
        if (key is not null)
        {
            context.Request.Headers[IdempotencyKeyMiddleware.HeaderName] = key;
        }
        if (user is not null)
        {
            context.User = new ClaimsPrincipal(new ClaimsIdentity([new Claim("sub", user)], "test"));
        }
        return context;
    }

    private static async Task<int> Run(MemoryStore store, DefaultHttpContext context, int status, Action onExecute)
    {
        var middleware = new IdempotencyKeyMiddleware(c =>
        {
            onExecute();
            c.Response.StatusCode = status;
            return Task.CompletedTask;
        });
        await middleware.InvokeAsync(context, store);
        return context.Response.StatusCode;
    }

    [Fact]
    public async Task A_repeated_write_with_the_same_key_is_not_executed_again()
    {
        var store = new MemoryStore();
        var executions = 0;

        await Run(store, Request("POST", "k1"), 201, () => executions++);
        var second = Request("POST", "k1");
        var status = await Run(store, second, 201, () => executions++);

        Assert.Equal(1, executions);
        Assert.Equal(200, status);
        second.Response.Body.Position = 0;
        Assert.Contains("ya procesada", await new StreamReader(second.Response.Body).ReadToEndAsync(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_failed_first_attempt_can_be_retried()
    {
        var store = new MemoryStore();
        var executions = 0;

        await Run(store, Request("POST", "k1"), 500, () => executions++);
        await Run(store, Request("POST", "k1"), 201, () => executions++);

        Assert.Equal(2, executions);
    }

    [Fact]
    public async Task The_key_is_scoped_to_user_and_route()
    {
        var store = new MemoryStore();
        var executions = 0;

        await Run(store, Request("POST", "k1"), 201, () => executions++);
        await Run(store, Request("POST", "k1", user: "u2"), 201, () => executions++);
        await Run(store, Request("POST", "k1", path: "/api/v1/pets/other"), 201, () => executions++);

        Assert.Equal(3, executions);
    }

    [Theory]
    [InlineData("GET", "k1", "u1")]
    [InlineData("POST", null, "u1")]
    [InlineData("POST", "k1", null)]
    public async Task Reads_requests_without_key_or_anonymous_requests_are_untouched(string method, string? key, string? user)
    {
        var store = new MemoryStore();
        var executions = 0;

        await Run(store, Request(method, key, user), 200, () => executions++);
        await Run(store, Request(method, key, user), 200, () => executions++);

        Assert.Equal(2, executions);
        Assert.Empty(store.Data);
    }

    [Fact]
    public async Task Only_a_marker_is_stored_never_the_response()
    {
        var store = new MemoryStore();

        await Run(store, Request("POST", "k1"), 201, () => { });

        Assert.Equal("1", Assert.Single(store.Data).Value);
    }
}
