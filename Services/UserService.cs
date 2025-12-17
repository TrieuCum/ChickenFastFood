using FastFoodApi.Data;
using FastFoodApi.Models;
using Microsoft.EntityFrameworkCore;

namespace FastFoodApi.Services
{
    public class UserService : IUserService
    {
        private readonly AppDbContext _dbContext;

        public UserService(AppDbContext dbContext)
        {
            _dbContext = dbContext;
        }

        public async Task<User?> GetUserByUsernameAsync(string username)
        {
            return await _dbContext.Users.FirstOrDefaultAsync(u => u.Username == username);
        }

        public async Task<User?> GetUserByIdAsync(int id)
        {
            return await _dbContext.Users.FindAsync(id);
        }

        public async Task<List<User>> GetAllUsersAsync()
        {
            try
            {
                return await _dbContext.Users.ToListAsync();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"UserService.GetAllUsersAsync error: {ex.Message}");
                throw;
            }
        }

        public async Task<User?> UpdateUserAsync(int id, UpdateUserRequest request)
        {
            var user = await _dbContext.Users.FindAsync(id);
            if (user == null) return null;

            if (!string.IsNullOrEmpty(request.FullName))
                user.FullName = request.FullName;
            if (!string.IsNullOrEmpty(request.Email))
                user.Email = request.Email;
            if (request.AvatarUrl != null)
                user.AvatarUrl = request.AvatarUrl;

            await _dbContext.SaveChangesAsync();
            return user;
        }

        public async Task<bool> DeleteUserAsync(int id, string currentUsername)
        {
            var user = await _dbContext.Users.FindAsync(id);
            if (user == null) return false;

            if (user.Username == currentUsername && user.Role == "Admin")
                return false; // Prevent deleting current admin

            _dbContext.Users.Remove(user);
            await _dbContext.SaveChangesAsync();
            return true;
        }
    }
}
