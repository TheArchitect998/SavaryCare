using System.Globalization;
using System.Security.Cryptography;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.WebUtilities;
using Npgsql;

namespace Savary.Verwaltung.Authentication;

internal sealed class PostgresTicketStore(
    NpgsqlDataSource database,
    IDataProtector protector,
    ILogger<PostgresTicketStore> logger,
    TimeProvider timeProvider) : ITicketStore
{
    private const string CreateTableSql = """
        CREATE TABLE IF NOT EXISTS auth_session_tickets (
            session_key text PRIMARY KEY,
            protected_ticket bytea NOT NULL,
            expires_at timestamptz NOT NULL
        );
        CREATE INDEX IF NOT EXISTS ix_auth_session_tickets_expires_at
            ON auth_session_tickets (expires_at);
        """;

    private readonly SemaphoreSlim schemaLock = new(1, 1);
    private bool schemaReady;

    public async Task<string> StoreAsync(AuthenticationTicket ticket)
    {
        var sessionKey = WebEncoders.Base64UrlEncode(RandomNumberGenerator.GetBytes(32));
        var expiresAt = CapExpiration(ticket);
        var protectedTicket = protector.Protect(TicketSerializer.Default.Serialize(ticket));

        await EnsureSchemaAsync();
        await using var connection = await database.OpenConnectionAsync();
        await using (var expiredSessions = new NpgsqlCommand(
            "DELETE FROM auth_session_tickets WHERE expires_at <= CURRENT_TIMESTAMP;",
            connection))
        {
            await expiredSessions.ExecuteNonQueryAsync();
        }

        await using var command = new NpgsqlCommand(
            "INSERT INTO auth_session_tickets (session_key, protected_ticket, expires_at) VALUES (@session_key, @protected_ticket, @expires_at);",
            connection);
        command.Parameters.AddWithValue("session_key", sessionKey);
        command.Parameters.AddWithValue("protected_ticket", protectedTicket);
        command.Parameters.AddWithValue("expires_at", expiresAt);
        await command.ExecuteNonQueryAsync();
        return sessionKey;
    }

    public async Task RenewAsync(string key, AuthenticationTicket ticket)
    {
        var expiresAt = CapExpiration(ticket);
        var protectedTicket = protector.Protect(TicketSerializer.Default.Serialize(ticket));

        await EnsureSchemaAsync();
        await using var connection = await database.OpenConnectionAsync();
        await using var command = new NpgsqlCommand(
            """
            UPDATE auth_session_tickets
            SET protected_ticket = @protected_ticket, expires_at = @expires_at
            WHERE session_key = @session_key;
            """,
            connection);
        command.Parameters.AddWithValue("session_key", key);
        command.Parameters.AddWithValue("protected_ticket", protectedTicket);
        command.Parameters.AddWithValue("expires_at", expiresAt);
        await command.ExecuteNonQueryAsync();
    }

    public async Task<AuthenticationTicket?> RetrieveAsync(string key)
    {
        await EnsureSchemaAsync();
        await using var connection = await database.OpenConnectionAsync();
        await using (var expiredSession = new NpgsqlCommand(
            "DELETE FROM auth_session_tickets WHERE session_key = @session_key AND expires_at <= CURRENT_TIMESTAMP;",
            connection))
        {
            expiredSession.Parameters.AddWithValue("session_key", key);
            await expiredSession.ExecuteNonQueryAsync();
        }

        await using var command = new NpgsqlCommand(
            "SELECT protected_ticket FROM auth_session_tickets WHERE session_key = @session_key AND expires_at > CURRENT_TIMESTAMP;",
            connection);
        command.Parameters.AddWithValue("session_key", key);
        var protectedTicket = await command.ExecuteScalarAsync();
        if (protectedTicket is not byte[] ticketData)
        {
            return null;
        }

        try
        {
            var ticket = TicketSerializer.Default.Deserialize(protector.Unprotect(ticketData));
            if (ticket is not null)
            {
                return ticket;
            }
        }
        catch (CryptographicException)
        {
            logger.LogWarning("Ein Verwaltungssitzungsticket konnte nicht entschluesselt werden und wird verworfen.");
        }

        await RemoveAsync(key);
        return null;
    }

    public async Task RemoveAsync(string key)
    {
        await EnsureSchemaAsync();
        await using var connection = await database.OpenConnectionAsync();
        await using var command = new NpgsqlCommand(
            "DELETE FROM auth_session_tickets WHERE session_key = @session_key;",
            connection);
        command.Parameters.AddWithValue("session_key", key);
        await command.ExecuteNonQueryAsync();
    }

    private DateTimeOffset CapExpiration(AuthenticationTicket ticket)
        => SessionTicketExpiry.Limit(ticket, timeProvider.GetUtcNow());

    private async Task EnsureSchemaAsync()
    {
        if (schemaReady)
        {
            return;
        }

        await schemaLock.WaitAsync();
        try
        {
            if (!schemaReady)
            {
                await using var connection = await database.OpenConnectionAsync();
                await using var command = new NpgsqlCommand(CreateTableSql, connection);
                await command.ExecuteNonQueryAsync();
                schemaReady = true;
            }
        }
        finally
        {
            schemaLock.Release();
        }
    }
}

internal static class SessionTicketExpiry
{
    public static DateTimeOffset Limit(AuthenticationTicket ticket, DateTimeOffset now)
    {
        var expiresAt = ticket.Properties.ExpiresUtc
            ?? throw new InvalidOperationException("Das Verwaltungssitzungsticket hat keine Leerlauf-Ablaufzeit.");
        ticket.Properties.Items.TryGetValue(AuthenticationConstants.AbsoluteExpiresAt, out var absoluteExpiresAtValue);
        if (!long.TryParse(
                absoluteExpiresAtValue,
                NumberStyles.Integer,
                CultureInfo.InvariantCulture,
                out var absoluteExpiresAtMilliseconds))
        {
            throw new InvalidOperationException("Das Verwaltungssitzungsticket hat keine absolute Ablaufzeit.");
        }

        var absoluteExpiresAt = DateTimeOffset.FromUnixTimeMilliseconds(absoluteExpiresAtMilliseconds);
        if (absoluteExpiresAt <= now)
        {
            throw new InvalidOperationException("Die maximale Verwaltungssitzungsdauer ist abgelaufen.");
        }

        var effectiveExpiration = expiresAt < absoluteExpiresAt ? expiresAt : absoluteExpiresAt;
        ticket.Properties.ExpiresUtc = effectiveExpiration;
        return effectiveExpiration;
    }
}
