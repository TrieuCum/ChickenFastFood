using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using FastFoodApi.Models;
namespace FastFoodApi.Services {
    public class JwtSettings {
        public string Key { get; set; } = null!;
        public string Issuer { get; set; } = null!;
        public string Audience { get; set; } = null!;
        public int ExpireMinutes { get; set; }
    }
    public class JwtService {
        private readonly JwtSettings _settings;
        public JwtService(JwtSettings settings) {
            _settings = settings;
        }
        public string GenerateToken(User user) {
            try
            {
                if (user == null)
                {
                    Console.WriteLine("ERROR: User is null in GenerateToken");
                    throw new ArgumentNullException(nameof(user));
                }
                
                if (_settings == null)
                {
                    Console.WriteLine("ERROR: JwtSettings is null");
                    throw new InvalidOperationException("JWT Settings is not configured");
                }
                
                if (string.IsNullOrEmpty(_settings.Key))
                {
                    Console.WriteLine("ERROR: JWT Key is empty");
                    throw new InvalidOperationException("JWT Key is not configured");
                }
                
                if (_settings.Key.Length < 16)
                {
                    Console.WriteLine($"WARNING: JWT Key is too short ({_settings.Key.Length} chars). Minimum 16 characters required.");
                }
                
                var claims = new[] {
                    new Claim(ClaimTypes.Name, user.Username ?? ""),
                    new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
                    new Claim(ClaimTypes.Role, user.Role ?? "Customer")
                };
                
                var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_settings.Key));
                var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
                var token = new JwtSecurityToken(
                    issuer: _settings.Issuer ?? "FastFoodApi",
                    audience: _settings.Audience ?? "FastFoodApiUsers",
                    claims: claims,
                    expires: DateTime.UtcNow.AddMinutes(_settings.ExpireMinutes > 0 ? _settings.ExpireMinutes : 1440),
                    signingCredentials: creds
                );
                
                var tokenString = new JwtSecurityTokenHandler().WriteToken(token);
                Console.WriteLine($"Token generated successfully, length: {tokenString.Length}");
                return tokenString;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"=== JwtService.GenerateToken ERROR ===");
                Console.WriteLine($"Message: {ex.Message}");
                Console.WriteLine($"Type: {ex.GetType().Name}");
                Console.WriteLine($"Stack trace: {ex.StackTrace}");
                throw;
            }
        }
    }
}
