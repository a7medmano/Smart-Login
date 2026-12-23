using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Xunit;

namespace SmartLogin.Api.Tests;

/// <summary>
/// One class per behaviour a reviewer would check by hand. Each test names the break it would catch,
/// so a red run says what stopped working rather than "a test failed".
/// </summary>
public sealed class AuthTests : IClassFixture<ApiFactory>
{
    private readonly HttpClient _client;

    /// <summary>Takes the in-process host from the fixture.</summary>
    public AuthTests(ApiFactory factory) => _client = factory.CreateClient();

    /// <summary>Protects the sign-up contract: the account is created and the password never comes back.</summary>
    [Fact]
    public async Task Register_creates_the_account_and_never_echoes_the_password()
    {
        var answer = await _client.PostAsJsonAsync("/api/auth/register", new
        {
            name = "Test Person",
            email = "register@example.com",
            password = "Passw0rd!"
        });

        Assert.Equal(HttpStatusCode.Created, answer.StatusCode);
        var body = await answer.Content.ReadAsStringAsync();
        Assert.DoesNotContain("Passw0rd!", body);
        Assert.DoesNotContain("passwordHash", body, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>Protects the password rule: a password that breaks it is refused with a field error.</summary>
    [Fact]
    public async Task Register_refuses_a_password_that_breaks_the_rule()
    {
        var answer = await _client.PostAsJsonAsync("/api/auth/register", new
        {
            name = "Test Person",
            email = "weak@example.com",
            password = "abc"
        });

        Assert.Equal(HttpStatusCode.BadRequest, answer.StatusCode);
        Assert.Contains("password", await answer.Content.ReadAsStringAsync(), StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>Protects the unique index: a second sign-up for one address is a conflict, not a second account.</summary>
    [Fact]
    public async Task Register_twice_with_one_address_is_a_conflict()
    {
        var body = new { name = "Same Person", email = "twice@example.com", password = "Passw0rd!" };

        var first = await _client.PostAsJsonAsync("/api/auth/register", body);
        var second = await _client.PostAsJsonAsync("/api/auth/register", body);

        Assert.Equal(HttpStatusCode.Created, first.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, second.StatusCode);
    }

    /// <summary>
    /// Protects against account enumeration: a wrong password and an address with no account must be
    /// indistinguishable, or the endpoint becomes a way to ask "is this person registered here?".
    /// </summary>
    [Fact]
    public async Task A_wrong_password_and_an_unknown_address_answer_identically()
    {
        await _client.PostAsJsonAsync("/api/auth/register", new
        {
            name = "Known Person",
            email = "known@example.com",
            password = "Passw0rd!"
        });

        var wrongPassword = await _client.PostAsJsonAsync("/api/auth/login",
            new { email = "known@example.com", password = "Wrong0rd!" });
        var unknownAddress = await _client.PostAsJsonAsync("/api/auth/login",
            new { email = "nobody@example.com", password = "Passw0rd!" });

        Assert.Equal(HttpStatusCode.Unauthorized, wrongPassword.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, unknownAddress.StatusCode);

        // The bodies must agree on everything a caller can read a meaning from. `traceId` is
        // per-request by design and differs between any two calls, so it is compared for presence only.
        using var first = JsonDocument.Parse(await wrongPassword.Content.ReadAsStringAsync());
        using var second = JsonDocument.Parse(await unknownAddress.Content.ReadAsStringAsync());
        foreach (var field in new[] { "title", "detail", "status" })
        {
            Assert.Equal(first.RootElement.GetProperty(field).ToString(), second.RootElement.GetProperty(field).ToString());
        }
        Assert.NotEqual(
            first.RootElement.GetProperty("traceId").GetString(),
            second.RootElement.GetProperty("traceId").GetString());
    }

    /// <summary>Protects the round trip the page depends on: sign up, sign in, read the account back.</summary>
    [Fact]
    public async Task Signing_in_yields_a_token_that_reads_the_account_back()
    {
        await _client.PostAsJsonAsync("/api/auth/register", new
        {
            name = "Round Trip",
            email = "roundtrip@example.com",
            password = "Passw0rd!"
        });

        var login = await _client.PostAsJsonAsync("/api/auth/login",
            new { email = "roundtrip@example.com", password = "Passw0rd!" });
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);

        using var document = JsonDocument.Parse(await login.Content.ReadAsStringAsync());
        var token = document.RootElement.GetProperty("token").GetString();
        Assert.False(string.IsNullOrWhiteSpace(token));

        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/auth/me");
        request.Headers.Authorization = new("Bearer", token);
        var me = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, me.StatusCode);
        Assert.Contains("roundtrip@example.com", await me.Content.ReadAsStringAsync());
    }

    /// <summary>Protects the protected route: no token, no account.</summary>
    [Fact]
    public async Task Reading_the_account_without_a_token_is_refused()
    {
        var answer = await _client.GetAsync("/api/auth/me");

        Assert.Equal(HttpStatusCode.Unauthorized, answer.StatusCode);
    }

    /// <summary>
    /// Protects the server-side validation: a name carrying SQL or markup is refused by the rules
    /// rather than stored. If validation were dropped this would answer 201 and keep the payload.
    /// </summary>
    [Theory]
    [InlineData("Robert'); DROP TABLE Users;--")]
    [InlineData("<script>alert(1)</script>")]
    [InlineData("Ahmed\u0000Ali")]
    public async Task A_hostile_name_is_refused_by_validation(string name)
    {
        var answer = await _client.PostAsJsonAsync("/api/auth/register", new
        {
            name,
            email = $"hostile-{Guid.NewGuid():N}@example.com",
            password = "Passw0rd!"
        });

        Assert.Equal(HttpStatusCode.BadRequest, answer.StatusCode);
    }

    /// <summary>Protects the health contract the deploy proof reads.</summary>
    [Fact]
    public async Task Health_answers_ok()
    {
        var answer = await _client.GetAsync("/api/health");

        Assert.Equal(HttpStatusCode.OK, answer.StatusCode);
    }
}
