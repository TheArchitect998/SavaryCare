using Npgsql;

namespace Savary.Health;

public static class HealthEndpoints
{
    public static void AddDatabaseHealth(this IServiceCollection services)
    {
        services.AddSingleton(provider =>
        {
            var configuration = provider.GetRequiredService<IConfiguration>();
            string Required(string key) =>
                configuration[key] is { Length: > 0 } value
                    ? value
                    : throw new InvalidOperationException($"Die Konfiguration {key} fehlt.");

            var connectionString = new NpgsqlConnectionStringBuilder
            {
                Host = Required("Database:Host"),
                Database = Required("Database:Name"),
                Username = Required("Database:User"),
                Password = Required("Database:Password"),
                Timeout = 3,
                CommandTimeout = 3
            }.ConnectionString;

            return NpgsqlDataSource.Create(connectionString);
        });
    }

    public static void MapHealthEndpoints(this WebApplication app)
    {
        app.MapGet("/health/live", () => Results.Ok());
        app.MapGet("/health/ready", async (NpgsqlDataSource database, ILoggerFactory loggerFactory, CancellationToken cancellationToken) =>
        {
            try
            {
                await using var connection = await database.OpenConnectionAsync(cancellationToken);
                await using var command = new NpgsqlCommand("SELECT 1", connection);
                await command.ExecuteScalarAsync(cancellationToken);
                return Results.Ok();
            }
            catch (Exception exception) when (exception is NpgsqlException or TimeoutException)
            {
                loggerFactory.CreateLogger("DatabaseHealth").LogWarning("Datenbank-Bereitschaftsprüfung fehlgeschlagen.");
                return Results.StatusCode(StatusCodes.Status503ServiceUnavailable);
            }
        });
    }
}
