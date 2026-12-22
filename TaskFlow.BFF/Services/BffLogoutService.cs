using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using TaskFlow.BFF.Authentication;
using TaskFlow.BFF.Clients;

namespace TaskFlow.BFF.Services
{
    public class BffLogoutService
    {
        private readonly OidcTokenClient _tokenClient;
        private readonly ITicketStore _ticketStore;
        private readonly SqlSessionLock _sessionLock;
        private readonly ILogger<BffLogoutService> _logger;

        public BffLogoutService(
            OidcTokenClient tokenClient,
            ITicketStore ticketStore,
            SqlSessionLock sessionLock,
            ILogger<BffLogoutService> logger)
        {
            _tokenClient = tokenClient;
            _ticketStore = ticketStore;
            _sessionLock = sessionLock;
            _logger = logger;
        }

        public async Task<bool> LogoutAsync(HttpContext context)
        {
            var scheme =
                CookieAuthenticationDefaults.AuthenticationScheme;

            var result = await context.AuthenticateAsync(scheme);

            var sessionKey = result.Properties?.GetString(
                DistributedTicketStore.SessionKeyProperty);

            if (string.IsNullOrEmpty(sessionKey))
            {
                await context.SignOutAsync(scheme);
                return false;
            }

            return await _sessionLock.ExecuteAsync(
                sessionKey,
                async () =>
                {
                    try
                    {
                        var ticket = await _ticketStore
                            .RetrieveAsync(sessionKey);

                        if (ticket is null)
                            return false;

                        var refreshToken = ticket.Properties
                            .GetTokenValue("refresh_token");

                        var accessToken = ticket.Properties
                            .GetTokenValue("access_token");

                        var refreshRevoked = await TryRevokeAsync(
                            refreshToken, "refresh_token");

                        var accessRevoked = await TryRevokeAsync(
                            accessToken, "access_token");

                        return refreshRevoked && accessRevoked;
                    }
                    finally
                    {
                        await _ticketStore.RemoveAsync(sessionKey);

                        await context.SignOutAsync(scheme);
                    }
                },
                context.RequestAborted);
        }

        private async Task<bool> TryRevokeAsync(
            string? token, string tokenType)
        {
            if (string.IsNullOrEmpty(token))
                return false;

            try
            {
                await _tokenClient.RevokeAsync(
                    token, tokenType, CancellationToken.None);

                return true;
            }
            catch (Exception ex) when (
                ex is HttpRequestException
                or OperationCanceledException
                or InvalidOperationException)
            {
                _logger.LogWarning(
                    "Revocation of {TokenType} could not be confirmed.",
                    tokenType);

                return false;
            }
        }
    }
}
