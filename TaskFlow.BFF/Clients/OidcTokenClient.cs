using System.Net;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.Extensions.Options;
using TaskFlow.BFF.Models;

namespace TaskFlow.BFF.Clients
{
    public class OidcTokenClient
    {
        private readonly HttpClient _httpClient;
        private readonly IOptionsMonitor<OpenIdConnectOptions> _options;

        public OidcTokenClient(
            HttpClient httpClient,
            IOptionsMonitor<OpenIdConnectOptions> options)
        {
            _httpClient = httpClient;
            _options = options;
        }

        public async Task<TokenRefreshResponse?> RefreshAsync(
            string refreshToken,
            CancellationToken cancellationToken)
        {
            var options = _options.Get(
                OpenIdConnectDefaults.AuthenticationScheme);

            var configuration = await options.ConfigurationManager!
                .GetConfigurationAsync(cancellationToken);

            if (!Uri.TryCreate(configuration.TokenEndpoint,
                    UriKind.Absolute, out var endpoint)
                || endpoint.Scheme != Uri.UriSchemeHttps)
            {
                throw new InvalidOperationException(
                    "Invalid token endpoint.");
            }

            using var content = new FormUrlEncodedContent(
                new Dictionary<string, string>
                {
                    ["grant_type"] = "refresh_token",
                    ["client_id"] = options.ClientId!,
                    ["client_secret"] = options.ClientSecret
                        ?? throw new InvalidOperationException(
                            "Missing client secret."),
                    ["refresh_token"] = refreshToken
                });

            using var response = await _httpClient.PostAsync(
                endpoint,
                content,
                cancellationToken);

            if (response.StatusCode == HttpStatusCode.BadRequest)
            {
                var error = await response.Content
                    .ReadFromJsonAsync<TokenRefreshResponse>(
                        cancellationToken);

                if (error?.Error == "invalid_grant")
                    return null;
            }

            response.EnsureSuccessStatusCode();

            var tokens = await response.Content
                .ReadFromJsonAsync<TokenRefreshResponse>(
                    cancellationToken);

            if (tokens is null
                || string.IsNullOrWhiteSpace(tokens.AccessToken)
                || tokens.ExpiresIn <= 0
                || !string.Equals(tokens.TokenType, "Bearer",
                    StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException(
                    "Invalid token response.");
            }

            return tokens;
        }

        public async Task RevokeAsync(
            string token,
            string tokenType,
            CancellationToken cancellationToken)
        {
            var options = _options.Get(
                OpenIdConnectDefaults.AuthenticationScheme);

            var configuration = await options.ConfigurationManager!
                .GetConfigurationAsync(cancellationToken);

            if (!Uri.TryCreate(configuration.RevocationEndpoint,
                    UriKind.Absolute, out var endpoint)
                || endpoint.Scheme != Uri.UriSchemeHttps)
            {
                throw new InvalidOperationException(
                    "Invalid revocation endpoint.");
            }

            using var content = new FormUrlEncodedContent(
                new Dictionary<string, string>
                {
                    ["token"] = token,
                    ["token_type_hint"] = tokenType,
                    ["client_id"] = options.ClientId!,
                    ["client_secret"] = options.ClientSecret
                        ?? throw new InvalidOperationException(
                            "Missing client secret.")
                });

            using var response = await _httpClient.PostAsync(
                endpoint,
                content,
                cancellationToken);

            response.EnsureSuccessStatusCode();
        }
    }
}
