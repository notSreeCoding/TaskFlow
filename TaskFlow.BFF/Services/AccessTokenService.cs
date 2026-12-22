using System.Globalization;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using TaskFlow.BFF.Authentication;
using TaskFlow.BFF.Clients;

namespace TaskFlow.BFF.Services
{
    public class AccessTokenService
    {
        private readonly OidcTokenClient _tokenClient;
        private readonly ITicketStore _ticketStore;
        private readonly SqlSessionLock _sessionLock;

        public AccessTokenService(
            OidcTokenClient tokenClient,
            ITicketStore ticketStore,
            SqlSessionLock sessionLock)
        {
            _tokenClient = tokenClient;
            _ticketStore = ticketStore;
            _sessionLock = sessionLock;
        }

        public async Task<string?> GetValidAccessTokenAsync(
            HttpContext context)
        {
            var result = await context.AuthenticateAsync(
                CookieAuthenticationDefaults.AuthenticationScheme);

            if (!result.Succeeded || result.Ticket is null)
                return null;

            var sessionKey = result.Properties?.GetString(
                DistributedTicketStore.SessionKeyProperty);

            if (string.IsNullOrEmpty(sessionKey))
                return null;

            // Fast path: no lock required for valid tokens.
            var accessToken = GetUsableAccessToken(
                result.Ticket.Properties);

            if (accessToken is not null)
                return accessToken;

            return await _sessionLock.ExecuteAsync<string?>(
                sessionKey,
                async () =>
                {
                    // Retrieve the latest session AFTER acquiring the lock.
                    var ticket = await _ticketStore
                        .RetrieveAsync(sessionKey);

                    if (ticket is null)
                        return null;

                    var properties = ticket.Properties;

                    if (properties.ExpiresUtc <= DateTimeOffset.UtcNow)
                        return null;

                    // Another request might have already refreshed it.
                    var existingToken = GetUsableAccessToken(properties);

                    if (existingToken is not null)
                        return existingToken;

                    var refreshToken =
                        properties.GetTokenValue("refresh_token");

                    if (string.IsNullOrEmpty(refreshToken))
                    {
                        await _ticketStore.RemoveAsync(sessionKey);
                        return null;
                    }

                    var refreshStartedAt = DateTimeOffset.UtcNow;

                    var newTokens = await _tokenClient.RefreshAsync(
                        refreshToken,
                        CancellationToken.None);

                    if (newTokens is null)
                    {
                        await _ticketStore.RemoveAsync(sessionKey);
                        return null;
                    }

                    if (properties.ExpiresUtc <= DateTimeOffset.UtcNow)
                        return null;

                    var tokens = properties.GetTokens()
                        .ToDictionary(t => t.Name, t => t.Value);

                    tokens["access_token"] = newTokens.AccessToken!;

                    tokens["expires_at"] = refreshStartedAt
                        .AddSeconds(newTokens.ExpiresIn)
                        .ToString("O", CultureInfo.InvariantCulture);

                    if (!string.IsNullOrEmpty(newTokens.RefreshToken))
                    {
                        tokens["refresh_token"] =
                            newTokens.RefreshToken;
                    }

                    properties.StoreTokens(
                        tokens.Select(t => new AuthenticationToken
                        {
                            Name = t.Key,
                            Value = t.Value
                        }));

                    await _ticketStore.RenewAsync(sessionKey, ticket);

                    return newTokens.AccessToken;
                },
                context.RequestAborted);
        }

        private static string? GetUsableAccessToken(
            AuthenticationProperties properties)
        {
            var token = properties.GetTokenValue("access_token");
            var expiresAt = properties.GetTokenValue("expires_at");

            if (!string.IsNullOrWhiteSpace(token)
                && DateTimeOffset.TryParse(
                    expiresAt,
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.AssumeUniversal,
                    out var expiry)
                && expiry > DateTimeOffset.UtcNow.AddMinutes(1))
            {
                return token;
            }

            return null;
        }
    }
}
