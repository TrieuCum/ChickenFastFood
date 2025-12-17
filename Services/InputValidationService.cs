using System.Text.RegularExpressions;

namespace FastFoodApi.Services
{
    public interface IInputValidationService
    {
        string SanitizeString(string? input);
        bool IsValidEmail(string? email);
        bool IsValidUsername(string? username);
        bool IsValidPrice(decimal price);
    }

    public class InputValidationService : IInputValidationService
    {
        public string SanitizeString(string? input)
        {
            if (string.IsNullOrWhiteSpace(input))
                return string.Empty;

            // Remove potentially dangerous characters
            var sanitized = Regex.Replace(input, @"<[^>]*>", string.Empty); // Remove HTML tags
            sanitized = Regex.Replace(sanitized, @"[<>""'&]", string.Empty); // Remove special chars
            return sanitized.Trim();
        }

        public bool IsValidEmail(string? email)
        {
            if (string.IsNullOrWhiteSpace(email))
                return false;

            try
            {
                var emailRegex = new Regex(@"^[^@\s]+@[^@\s]+\.[^@\s]+$", RegexOptions.IgnoreCase);
                return emailRegex.IsMatch(email);
            }
            catch
            {
                return false;
            }
        }

        public bool IsValidUsername(string? username)
        {
            if (string.IsNullOrWhiteSpace(username))
                return false;

            // Username: 3-20 chars, alphanumeric and underscore only
            var usernameRegex = new Regex(@"^[a-zA-Z0-9_]{3,20}$");
            return usernameRegex.IsMatch(username);
        }

        public bool IsValidPrice(decimal price)
        {
            return price >= 0 && price <= 999999.99m;
        }
    }
}
