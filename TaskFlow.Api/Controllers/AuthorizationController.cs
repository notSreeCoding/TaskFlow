using System.Security.Claims;
using Microsoft.AspNetCore;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.Tokens;
using OpenIddict.Abstractions;
using OpenIddict.Server.AspNetCore;
using TaskFlow.DAL.Entities;
using static OpenIddict.Abstractions.OpenIddictConstants;

namespace TaskFlow.Api.Controllers
{
    public class AuthorizationController : Controller
    {
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly IConfiguration _config;

		private const string SecurityStampClaim = "taskflow_security_stamp";

		public AuthorizationController(SignInManager<ApplicationUser> signInManager, IConfiguration config)
        {
            _signInManager = signInManager;
            _config = config;
        }


        [HttpGet("~/connect/authorize")]
        public async Task<IActionResult> Authorize() 
        {   
            var request = HttpContext.GetOpenIddictServerRequest() ?? throw new InvalidOperationException("OpenIddict request not found.");

			if (request.ClientId != _config["OAuthClients:Bff:ClientId"])
				return ProtocolError(
					Errors.UnauthorizedClient,
					"Client is not supported.");

            if (request.MaxAge is not null || (request.Prompt is not null && !request.HasPromptValue(PromptValues.None)))
            {
				return ProtocolError(
					Errors.InvalidRequest,
					"Requested authentication parameters are not supported.");
			}

            var result = await HttpContext.AuthenticateAsync(IdentityConstants.ApplicationScheme);
            var user = result.Succeeded ? await _signInManager.ValidateSecurityStampAsync(result.Principal) :  null;

			if (user is null ||
				!await _signInManager.CanSignInAsync(user) ||
				await _signInManager.UserManager.IsLockedOutAsync(user))
			{
				if (result.Succeeded)
					await HttpContext.SignOutAsync(
						IdentityConstants.ApplicationScheme);

				if (request.HasPromptValue(PromptValues.None))
					return ProtocolError(
						Errors.LoginRequired,
						"Authentication is required.");

				return Challenge(
					new AuthenticationProperties
					{
						RedirectUri =
							$"{Request.PathBase}{Request.Path}{Request.QueryString}"
					},
					IdentityConstants.ApplicationScheme);

			}
            var principal = CreatePrincipal(user, request.GetScopes());

            return SignIn(
                principal,
                OpenIddictServerAspNetCoreDefaults.AuthenticationScheme);
        }

        [HttpPost("~/connect/token")]
        [IgnoreAntiforgeryToken]
        [Produces("application/json")]
        public async Task<IActionResult> Exchange()
        {
            var request = HttpContext.GetOpenIddictServerRequest()
                ?? throw new InvalidOperationException(
                    "OpenIddict request not found.");

            if (!request.IsAuthorizationCodeGrantType() &&
                !request.IsRefreshTokenGrantType())
            {
                return ProtocolError(
                    Errors.UnsupportedGrantType,
                    "Unsupported grant type.");
            }

            var result = await HttpContext.AuthenticateAsync(
                OpenIddictServerAspNetCoreDefaults.AuthenticationScheme);

            if (!result.Succeeded || result.Principal is null)
                return ProtocolError(Errors.InvalidGrant, "Invalid token.");

            var principal = result.Principal;
            var userId = principal.GetClaim(Claims.Subject);

            if (string.IsNullOrEmpty(userId))
                return ProtocolError(Errors.InvalidGrant, "Invalid user.");

            var user = await _signInManager.UserManager.FindByIdAsync(userId);

            if (user is null ||
                !await _signInManager.CanSignInAsync(user) ||
                await _signInManager.UserManager.IsLockedOutAsync(user))
            {
                return ProtocolError(
                    Errors.InvalidGrant,
                    "User is no longer eligible to sign in.");
            }

            var stamp = principal.GetClaim(SecurityStampClaim);

            if (string.IsNullOrEmpty(stamp) ||
                !string.Equals(stamp, user.SecurityStamp, StringComparison.Ordinal))
            {
                return ProtocolError(
                    Errors.InvalidGrant,
                    "Session is no longer valid.");
            }

            principal.SetClaim(Claims.Name,
                $"{user.FirstName} {user.LastName}".Trim());

            principal.SetClaim(Claims.Email, user.Email);

            ApplyClaimDestinations(principal);

            return SignIn(
                principal,
                OpenIddictServerAspNetCoreDefaults.AuthenticationScheme);
        }


		private static ClaimsPrincipal CreatePrincipal(
			ApplicationUser user,
			IEnumerable<string> scopes)
		{
			var identity = new ClaimsIdentity(
				TokenValidationParameters.DefaultAuthenticationType,
				Claims.Name,
				Claims.Role);

			identity.SetClaim(Claims.Subject, user.Id);
			identity.SetClaim(
				Claims.Name,
				$"{user.FirstName} {user.LastName}".Trim());
			identity.SetClaim(Claims.Email, user.Email);
			identity.SetClaim(SecurityStampClaim, user.SecurityStamp);

			var principal = new ClaimsPrincipal(identity);

			principal.SetScopes(scopes);

			if (principal.HasScope("taskflow_api"))
				principal.SetResources("taskflow_api");

			ApplyClaimDestinations(principal);

			return principal;
		}

		private static void ApplyClaimDestinations(ClaimsPrincipal principal)
		{
			principal.SetDestinations(claim => claim.Type switch
			{
				Claims.Subject =>
					[Destinations.AccessToken, Destinations.IdentityToken],

				Claims.Name when principal.HasScope(Scopes.Profile) =>
					[Destinations.IdentityToken],

				Claims.Email when principal.HasScope(Scopes.Email) =>
					[Destinations.IdentityToken],

				_ => []
			});
		}

        private ForbidResult ProtocolError(string error, string message)
        {
            return Forbid(
                new AuthenticationProperties(new Dictionary<string, string?>
                {
                    [OpenIddictServerAspNetCoreConstants.Properties.Error] = error,
                    [OpenIddictServerAspNetCoreConstants.Properties.ErrorDescription] = message
                }),
                OpenIddictServerAspNetCoreDefaults.AuthenticationScheme);
        }
    }
}
