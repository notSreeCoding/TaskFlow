using Microsoft.AspNetCore.Identity;
using TaskFlow.BLL.DTOs.Auth;

namespace TaskFlow.BLL.Interfaces
{
    public interface IAuthService
    {
        Task<IdentityResult> RegisterAsync(RegisterRequest request);
        Task<bool> SignInAsync(LoginRequest request);
    }
}
