using OpenIddict.Abstractions;
using static OpenIddict.Abstractions.OpenIddictConstants;

namespace TaskFlow.Api.Configuration
{
	public static class OpenIddictSeeder
	{
		public static async Task SeedAsync(
			IServiceProvider services,
			IConfiguration configuration)
		{
			await using var scope = services.CreateAsyncScope();

			var manager = scope.ServiceProvider
				.GetRequiredService<IOpenIddictApplicationManager>();

			var client = configuration.GetSection("OAuthClients:Bff");

			var clientId = client["ClientId"]
				?? throw new InvalidOperationException("Missing ClientId.");

			var existing = await manager.FindByClientIdAsync(clientId);
			if (existing is not null)
			{
				var descriptor = new OpenIddictApplicationDescriptor();
				await manager.PopulateAsync(descriptor, existing);

				if (descriptor.Permissions.Add(Permissions.Endpoints.Revocation))
				{
					await manager.UpdateAsync(existing, descriptor);
				}

				return;
			}

			await manager.CreateAsync(new OpenIddictApplicationDescriptor
			{
				ClientId = clientId,
				ClientSecret = client["ClientSecret"]
					?? throw new InvalidOperationException("Missing ClientSecret."),

				DisplayName = "TaskFlow BFF",
				ClientType = ClientTypes.Confidential,
				ConsentType = ConsentTypes.Implicit,

				RedirectUris =
				{
					new Uri(client["RedirectUri"]
						?? throw new InvalidOperationException("Missing RedirectUri."))
				},

				Permissions =
				{
					Permissions.Endpoints.Authorization,
					Permissions.Endpoints.Token,
					Permissions.Endpoints.Revocation,

					Permissions.GrantTypes.AuthorizationCode,
					Permissions.GrantTypes.RefreshToken,

					Permissions.ResponseTypes.Code,

					Permissions.Scopes.Email,
					Permissions.Scopes.Profile,
					Permissions.Prefixes.Scope + "taskflow_api"
				}
			});
		}
	}
}