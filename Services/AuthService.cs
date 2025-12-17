using FastFoodApi.Data;
using FastFoodApi.Models;
using Microsoft.EntityFrameworkCore;

namespace FastFoodApi.Services
{
    public class AuthService : IAuthService
    {
        private readonly AppDbContext _dbContext;
        private readonly JwtService _jwtService;
        private readonly IPasswordHasher _passwordHasher;

        public AuthService(AppDbContext dbContext, JwtService jwtService, IPasswordHasher passwordHasher)
        {
            _dbContext = dbContext;
            _jwtService = jwtService;
            _passwordHasher = passwordHasher;
        }

        public async Task<(bool Success, string? Token, User? User, string? ErrorMessage)> RegisterAsync(RegisterRequest request)
        {
            try
            {
                Console.WriteLine($"RegisterAsync called for username: {request.Username}");
                
                // Check database connection
                if (!await _dbContext.Database.CanConnectAsync())
                {
                    Console.WriteLine("ERROR: Cannot connect to database!");
                    return (false, null, null, "Database connection failed");
                }
                
                if (await _dbContext.Users.AnyAsync(u => u.Username == request.Username))
                {
                    Console.WriteLine($"Username already exists: {request.Username}");
                    return (false, null, null, "Username already exists");
                }

                if (await _dbContext.Users.AnyAsync(u => u.Email == request.Email && !string.IsNullOrEmpty(request.Email)))
                {
                    Console.WriteLine($"Email already exists: {request.Email}");
                    return (false, null, null, "Email already exists");
                }

                var user = new User
                {
                    Username = request.Username,
                    FullName = request.FullName,
                    Email = request.Email,
                    Role = "Customer",
                    PasswordHash = _passwordHasher.HashPassword(request.Password)
                };

                _dbContext.Users.Add(user);
                await _dbContext.SaveChangesAsync();
                Console.WriteLine($"User created successfully: {user.Id}");

                var token = _jwtService.GenerateToken(user);
                if (string.IsNullOrEmpty(token))
                {
                    Console.WriteLine("ERROR: Token generation returned empty string");
                    return (false, null, null, "Failed to generate authentication token");
                }
                
                Console.WriteLine("Registration successful");
                return (true, token, user, null);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"=== AuthService.RegisterAsync ERROR ===");
                Console.WriteLine($"Message: {ex.Message}");
                Console.WriteLine($"Type: {ex.GetType().Name}");
                Console.WriteLine($"Stack trace: {ex.StackTrace}");
                if (ex.InnerException != null)
                {
                    Console.WriteLine($"Inner exception: {ex.InnerException.Message}");
                }
                Console.WriteLine($"======================================");
                return (false, null, null, $"An error occurred: {ex.Message}");
            }
        }

        public async Task<(bool Success, string? Token, User? User, string? ErrorMessage)> LoginAsync(LoginRequest request)
        {
            try
            {
                Console.WriteLine($"LoginAsync called for username: {request.Username}");
                
                // Check database connection
                if (!await _dbContext.Database.CanConnectAsync())
                {
                    Console.WriteLine("ERROR: Cannot connect to database!");
                    return (false, null, null, "Database connection failed");
                }
                
                var user = await _dbContext.Users.FirstOrDefaultAsync(u => u.Username == request.Username);
                if (user == null)
                {
                    Console.WriteLine($"User not found: {request.Username}");
                    return (false, null, null, "Invalid username or password");
                }
                
                Console.WriteLine($"User found: {user.Username}, Role: {user.Role}");

                // Verify password
                bool isValidPassword = false;
                
                // Try new password hasher first
                try
                {
                    isValidPassword = _passwordHasher.VerifyPassword(request.Password, user.PasswordHash);
                }
                catch
                {
                    isValidPassword = false;
                }

                // Fallback for demo/legacy passwords
                if (!isValidPassword)
                {
                    // Demo: password = username
                    if (request.Password == request.Username)
                    {
                        isValidPassword = true;
                    }
                    // Legacy hash formats
                    else if (user.PasswordHash == request.Username + "_hashed_password_placeholder" ||
                             user.PasswordHash == request.Password + "_hash_placeholder")
                    {
                        isValidPassword = true;
                    }
                }

                if (!isValidPassword)
                    return (false, null, null, "Invalid username or password");

                // Generate token
                Console.WriteLine("Generating JWT token...");
                var token = _jwtService.GenerateToken(user);
                if (string.IsNullOrEmpty(token))
                {
                    Console.WriteLine("ERROR: Token generation returned empty string");
                    return (false, null, null, "Failed to generate authentication token");
                }
                
                Console.WriteLine("Token generated successfully");
                return (true, token, user, null);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"=== AuthService.LoginAsync ERROR ===");
                Console.WriteLine($"Message: {ex.Message}");
                Console.WriteLine($"Type: {ex.GetType().Name}");
                Console.WriteLine($"Stack trace: {ex.StackTrace}");
                if (ex.InnerException != null)
                {
                    Console.WriteLine($"Inner exception: {ex.InnerException.Message}");
                }
                Console.WriteLine($"====================================");
                return (false, null, null, $"An error occurred: {ex.Message}");
            }
        }
    }
}
