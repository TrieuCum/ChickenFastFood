using FastFoodApi.Models;

namespace FastFoodApi.Services
{
    public interface IComboService
    {
        Task<List<Combo>> GetAllCombosAsync();
        Task<Combo?> GetComboByIdAsync(int id);
        Task<Combo> CreateComboAsync(Combo combo);
        Task<Combo?> UpdateComboAsync(int id, Combo update);
        Task<bool> DeleteComboAsync(int id);
    }
}
