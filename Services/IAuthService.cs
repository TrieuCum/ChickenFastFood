using FastFoodApi.Models;

namespace FastFoodApi.Services
{
    public interface IAuthService
    {
        Task<(bool Success, string? Token, User? User, string? ErrorMessage)> RegisterAsync(RegisterRequest request);
        Task<(bool Success, string? Token, User? User, string? ErrorMessage)> LoginAsync(LoginRequest request);
    }
}
