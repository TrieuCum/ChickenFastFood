using FastFoodApi.Data;
using FastFoodApi.Models;
using Microsoft.EntityFrameworkCore;

namespace FastFoodApi.Services
{
    public class ComboService : IComboService
    {
        private readonly AppDbContext _dbContext;

        public ComboService(AppDbContext dbContext)
        {
            _dbContext = dbContext;
        }

        public async Task<List<Combo>> GetAllCombosAsync()
        {
            return await _dbContext.Combos.ToListAsync();
        }

        public async Task<Combo?> GetComboByIdAsync(int id)
        {
            return await _dbContext.Combos.FindAsync(id);
        }

        public async Task<Combo> CreateComboAsync(Combo combo)
        {
            _dbContext.Combos.Add(combo);
            await _dbContext.SaveChangesAsync();
            return combo;
        }

        public async Task<Combo?> UpdateComboAsync(int id, Combo update)
        {
            var combo = await _dbContext.Combos.FindAsync(id);
            if (combo == null) return null;

            combo.Name = update.Name;
            combo.Description = update.Description;
            combo.Price = update.Price;
            combo.ImageUrl = update.ImageUrl;
            await _dbContext.SaveChangesAsync();
            return combo;
        }

        public async Task<bool> DeleteComboAsync(int id)
        {
            var combo = await _dbContext.Combos.FindAsync(id);
            if (combo == null) return false;

            _dbContext.Combos.Remove(combo);
            await _dbContext.SaveChangesAsync();
            return true;
        }
    }
}
