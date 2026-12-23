using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace SmartLogin.Api.Tests;

/// <summary>
/// Hosts the real API in process against a throwaway SQLite file, so every run starts from an empty
/// database and no test can pass because of a row another test left behind.
/// </summary>
public sealed class ApiFactory : WebApplicationFactory<Program>
{
    private readonly string _databasePath =
        Path.Combine(Path.GetTempPath(), $"smartlogin-tests-{Guid.NewGuid():N}.db");

    /// <summary>
    /// The API reads its signing key and its connection string while the builder is being configured,
    /// before any factory hook could run, so they are set as process environment variables here.
    /// </summary>
    public ApiFactory()
    {
        Environment.SetEnvironmentVariable("JWT_KEY", "test-signing-key-that-is-long-enough-0123456789");
        Environment.SetEnvironmentVariable("JWT_ISSUER", "smartlogin-api");
        Environment.SetEnvironmentVariable("JWT_AUDIENCE", "smartlogin-web");
        Environment.SetEnvironmentVariable("DATABASE_URL", null);
        Environment.SetEnvironmentVariable("ConnectionStrings__Default", $"Data Source={_databasePath}");
    }

    /// <inheritdoc />
    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing && File.Exists(_databasePath)) File.Delete(_databasePath);
    }
}
