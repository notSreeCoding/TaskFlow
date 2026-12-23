using System.Security.Cryptography;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.Caching.Distributed;

namespace TaskFlow.BFF.Authentication
{
    public class DistributedTicketStore : ITicketStore
    {
        private readonly IDistributedCache _cache;
        private readonly IDataProtector _protector;

        private const string Prefix = "taskflow:bff:session";
        public const string SessionKeyProperty = "bff_session_key";

        public DistributedTicketStore(IDistributedCache cache, IDataProtectionProvider protectionProvider)
        {
            _cache = cache;
            _protector = protectionProvider.CreateProtector("TaskFlow.BFF.TicketStore.v1");
        }

        public Task RemoveAsync(string key)
        {
            return _cache.RemoveAsync(Prefix + key);
        }

        public async Task RenewAsync(string key, AuthenticationTicket ticket)
        {
			var expiry = ticket.Properties.ExpiresUtc ?? throw new InvalidOperationException("Authentication ticket must have an expiration.");

			var bytes = TicketSerializer.Default.Serialize(ticket);
			var protectedBytes = _protector.Protect(bytes);

			await _cache.SetAsync(
					Prefix + key,
					protectedBytes,
					new DistributedCacheEntryOptions
					{
						AbsoluteExpiration = expiry
					}
				);
		}

        public async Task<AuthenticationTicket?> RetrieveAsync(string key)
        {
            var bytes = await _cache.GetAsync(Prefix + key);

            if (bytes is null) return null;
			try
			{
				var unprotectedBytes = _protector.Unprotect(bytes);

				return TicketSerializer.Default.Deserialize(
					unprotectedBytes);
			}
			catch (CryptographicException)
			{
				await RemoveAsync(key);
				return null;
			}
		}

        public async Task<string> StoreAsync(AuthenticationTicket ticket)
        {
            var key = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
            ticket.Properties.Items[SessionKeyProperty] = key;

            await RenewAsync(key, ticket);

            return key;
        }
    }
}
