using Microsoft.AspNetCore.Identity;
using TaskFlow.BLL.DTOs.Auth;
using TaskFlow.BLL.Interfaces;
using TaskFlow.DAL.Entities;


namespace TaskFlow.BLL.Services
{
    public class AuthService : IAuthService
    {

        private readonly UserManager<ApplicationUser> _userManager;
        private readonly SignInManager<ApplicationUser> _signInManager;

        public AuthService(UserManager<ApplicationUser> userManager, SignInManager<ApplicationUser> signInManager)
        {
            _userManager = userManager;
            _signInManager = signInManager;
        }

        public Task<IdentityResult> RegisterAsync(RegisterRequest request)
        {
            var email = request.Email.Trim();

            var user = new ApplicationUser
            {
                FirstName = request.FirstName?.Trim(),
                LastName = request.LastName?.Trim(),
                Email = email,
                UserName = email
            };

            return _userManager.CreateAsync(user, request.Password);
        }

        public async Task<bool> SignInAsync(LoginRequest request)
        {
			var user = await _userManager.FindByEmailAsync(request.Email.Trim());
			if (user is null) return false;

			var check = await _signInManager.PasswordSignInAsync(user, request.Password, isPersistent:false , lockoutOnFailure: true);

			return check.Succeeded;
		}
    }
}
