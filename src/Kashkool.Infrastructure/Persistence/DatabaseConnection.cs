using Microsoft.Extensions.Configuration;

namespace Kashkool.Infrastructure.Persistence;

/// <summary>
/// One place that decides which database the app talks to, so the same image runs on SQLite
/// locally and on Postgres in the cloud without a rebuild.
/// </summary>
public static class DatabaseConnection
{
    public static string Resolve(IConfiguration configuration)
    {
        // A managed host's DATABASE_URL wins over the appsettings default, which points at SQLite.
        var databaseUrl = Environment.GetEnvironmentVariable("DATABASE_URL");
        if (!string.IsNullOrWhiteSpace(databaseUrl)) return Normalize(databaseUrl);

        var configured = configuration.GetConnectionString("Default");
        if (!string.IsNullOrWhiteSpace(configured)) return Normalize(configured);

        return "Data Source=App_Data/kashkool.db";
    }

    public static bool IsPostgres(string connectionString)
        => connectionString.Contains("Host=", StringComparison.OrdinalIgnoreCase)
           || connectionString.StartsWith("postgres://", StringComparison.OrdinalIgnoreCase)
           || connectionString.StartsWith("postgresql://", StringComparison.OrdinalIgnoreCase);

    /// <summary>Accepts a full postgres:// URL (what managed hosts hand out) and turns it into an Npgsql string.</summary>
    public static string Normalize(string connectionString)
    {
        if (!connectionString.StartsWith("postgres://", StringComparison.OrdinalIgnoreCase)
            && !connectionString.StartsWith("postgresql://", StringComparison.OrdinalIgnoreCase))
            return connectionString;

        var uri = new Uri(connectionString);
        var userInfo = uri.UserInfo.Split(':', 2);
        var builder = new Npgsql.NpgsqlConnectionStringBuilder
        {
            Host = uri.Host,
            Port = uri.IsDefaultPort ? 5432 : uri.Port,
            Database = uri.AbsolutePath.Trim('/'),
            Username = Uri.UnescapeDataString(userInfo[0]),
            Password = userInfo.Length > 1 ? Uri.UnescapeDataString(userInfo[1]) : string.Empty,
            SslMode = Npgsql.SslMode.Require,
            TrustServerCertificate = true
        };
        return builder.ConnectionString;
    }
}
