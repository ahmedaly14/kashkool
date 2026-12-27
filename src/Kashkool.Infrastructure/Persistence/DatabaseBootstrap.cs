using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Kashkool.Infrastructure.Persistence;

/// <summary>
/// Creates the application database when it does not exist yet, so a fresh environment
/// (or a new database name) boots without anyone running SQL by hand. Never drops anything.
/// </summary>
public static class DatabaseBootstrap
{
    public static void EnsureDatabaseExists(string connectionString)
    {
        if (!DatabaseConnection.IsPostgres(connectionString)) return;

        try
        {
            using var probe = new NpgsqlConnection(connectionString);
            probe.Open();
            return;
        }
        catch (PostgresException ex) when (ex.SqlState == PostgresErrorCodes.InvalidCatalogName)
        {
            var builder = new NpgsqlConnectionStringBuilder(connectionString);
            var target = builder.Database;
            builder.Database = "postgres";

            using var admin = new NpgsqlConnection(builder.ConnectionString);
            admin.Open();
            using var command = admin.CreateCommand();
            command.CommandText = $"CREATE DATABASE \"{target}\"";
            command.ExecuteNonQuery();
        }
    }
}
