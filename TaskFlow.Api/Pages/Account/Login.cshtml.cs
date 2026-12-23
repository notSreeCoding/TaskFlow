using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using TaskFlow.BLL.DTOs.Auth;
using TaskFlow.BLL.Interfaces;

namespace TaskFlow.Api.Pages.Account
{
	public class LoginModel : PageModel
	{
		private readonly IAuthService _authService;
		private readonly IValidator<LoginRequest> _validator;

		public LoginModel(
			IAuthService authService,
			IValidator<LoginRequest> validator)
		{
			_authService = authService;
			_validator = validator;
		}

		[BindProperty]
		public LoginRequest Input { get; set; } = new();

		[BindProperty(SupportsGet = true)]
		public string? ReturnUrl { get; set; }

		public async Task<IActionResult> OnPostAsync()
		{
			if (!ModelState.IsValid)
				return Page();

			var validation = await _validator.ValidateAsync(Input);

			if (!validation.IsValid)
			{
				foreach (var error in validation.Errors)
				{
					ModelState.AddModelError(
						$"Input.{error.PropertyName}",
						error.ErrorMessage);
				}

				return Page();
			}

			if (!await _authService.SignInAsync(Input))
			{
				ModelState.AddModelError(
					string.Empty, "Invalid login attempt.");

				return Page();
			}

			return LocalRedirect(
				Url.IsLocalUrl(ReturnUrl) ? ReturnUrl! : "/");
		}
	}
}