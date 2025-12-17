using FastFoodApi.Data;
using FastFoodApi.Models;
using Microsoft.EntityFrameworkCore;

namespace FastFoodApi.Services
{
    public class FoodService : IFoodService
    {
        private readonly AppDbContext _dbContext;

        public FoodService(AppDbContext dbContext)
        {
            _dbContext = dbContext;
        }

        public async Task<List<FoodItem>> GetAllFoodsAsync()
        {
            return await _dbContext.FoodItems.Include(f => f.FoodType).ToListAsync();
        }

        public async Task<FoodItem?> GetFoodByIdAsync(int id)
        {
            return await _dbContext.FoodItems.Include(f => f.FoodType).FirstOrDefaultAsync(f => f.Id == id);
        }

        public async Task<List<FoodItem>> SearchFoodsAsync(string query)
        {
            return await _dbContext.FoodItems
                .Include(f => f.FoodType)
                .Where(f => f.Name.Contains(query) || (f.Description ?? "").Contains(query))
                .ToListAsync();
        }

        public async Task<List<FoodItem>> AdvancedSearchAsync(string? name, decimal? minPrice, decimal? maxPrice, int? foodTypeId, string? description)
        {
            var query = _dbContext.FoodItems.Include(f => f.FoodType).AsQueryable();

            if (!string.IsNullOrEmpty(name))
                query = query.Where(f => f.Name.Contains(name));

            if (minPrice.HasValue)
                query = query.Where(f => f.Price >= minPrice.Value);

            if (maxPrice.HasValue)
                query = query.Where(f => f.Price <= maxPrice.Value);

            if (foodTypeId.HasValue)
                query = query.Where(f => f.FoodTypeId == foodTypeId.Value);

            if (!string.IsNullOrEmpty(description))
                query = query.Where(f => (f.Description ?? "").Contains(description));

            return await query.ToListAsync();
        }

        public async Task<FoodItem> CreateFoodItemAsync(FoodItem item)
        {
            _dbContext.FoodItems.Add(item);
            await _dbContext.SaveChangesAsync();
            return item;
        }

        public async Task<FoodItem?> UpdateFoodItemAsync(int id, FoodItem update)
        {
            var item = await _dbContext.FoodItems.FindAsync(id);
            if (item == null) return null;

            item.Name = update.Name;
            item.Price = update.Price;
            item.Description = update.Description;
            item.FoodTypeId = update.FoodTypeId;
            item.ImageUrl = update.ImageUrl;
            await _dbContext.SaveChangesAsync();
            return item;
        }

        public async Task<bool> DeleteFoodItemAsync(int id)
        {
            var item = await _dbContext.FoodItems.FindAsync(id);
            if (item == null) return false;

            _dbContext.FoodItems.Remove(item);
            await _dbContext.SaveChangesAsync();
            return true;
        }
    }
}
