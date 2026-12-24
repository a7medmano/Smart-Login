using System.Net;
using System.Text.Json;
using Xunit;

namespace SmartLogin.Api.Tests;

/// <summary>
/// The request id, tested against the real app rather than a hand-built host: the whole point of the
/// id is that the header and the problem document agree, and only the real pipeline can prove that.
/// </summary>
public sealed class RequestIdTests : IClassFixture<ApiFactory>
{
    private readonly HttpClient _client;

    public RequestIdTests(ApiFactory factory) => _client = factory.CreateClient();

    /// <summary>Protects the header: every answer carries an id, even a plain one.</summary>
    [Fact]
    public async Task Every_answer_carries_a_request_id()
    {
        var answer = await _client.GetAsync("/api/health");

        Assert.True(answer.Headers.TryGetValues("X-Request-Id", out var values));
        Assert.False(string.IsNullOrWhiteSpace(values!.Single()));
    }

    /// <summary>Protects the caller's id: a well formed one comes back untouched, so a client can set it.</summary>
    [Fact]
    public async Task A_well_formed_id_from_the_caller_is_kept()
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/health");
        request.Headers.Add("X-Request-Id", "page-0123456789");

        var answer = await _client.SendAsync(request);

        Assert.Equal("page-0123456789", answer.Headers.GetValues("X-Request-Id").Single());
    }

    /// <summary>Protects the log: a caller cannot choose a string that forges or breaks a log line.</summary>
    [Fact]
    public async Task An_id_that_is_not_well_formed_is_replaced()
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/health");
        request.Headers.TryAddWithoutValidation("X-Request-Id", "abc");

        var answer = await _client.SendAsync(request);

        var id = answer.Headers.GetValues("X-Request-Id").Single();
        Assert.NotEqual("abc", id);
        Assert.Matches("^[A-Za-z0-9._:-]{8,128}$", id);
    }

    /// <summary>
    /// Protects the pairing a person relies on: the traceId printed in the problem document is the
    /// same string as the header, so a screenshot and a log line meet on one value.
    /// </summary>
    [Fact]
    public async Task The_problem_document_carries_the_same_id_as_the_header()
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/does-not-exist");
        request.Headers.Add("X-Request-Id", "page-missing-route-1");

        var answer = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.NotFound, answer.StatusCode);
        var id = answer.Headers.GetValues("X-Request-Id").Single();
        Assert.Equal("page-missing-route-1", id);

        var body = JsonDocument.Parse(await answer.Content.ReadAsStringAsync()).RootElement;
        Assert.Equal(id, body.GetProperty("traceId").GetString());
    }
}
