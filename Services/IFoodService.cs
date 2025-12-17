using FastFoodApi.Models;

namespace FastFoodApi.Services
{
    public interface IFoodService
    {
        Task<List<FoodItem>> GetAllFoodsAsync();
        Task<FoodItem?> GetFoodByIdAsync(int id);
        Task<List<FoodItem>> SearchFoodsAsync(string query);
        Task<List<FoodItem>> AdvancedSearchAsync(string? name, decimal? minPrice, decimal? maxPrice, int? foodTypeId, string? description);
        Task<FoodItem> CreateFoodItemAsync(FoodItem item);
        Task<FoodItem?> UpdateFoodItemAsync(int id, FoodItem update);
        Task<bool> DeleteFoodItemAsync(int id);
    }
}
