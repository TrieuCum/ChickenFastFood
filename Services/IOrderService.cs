using FastFoodApi.Models;

namespace FastFoodApi.Services
{
    public interface IOrderService
    {
        Task<Order> CreateOrderAsync(int userId, OrderRequest request);
        Task<List<Order>> GetUserOrdersAsync(int userId);
        Task<(Order? Order, List<OrderItem> Items)> GetOrderDetailsAsync(int orderId, int userId);
        Task<bool> UpdateOrderStatusAsync(int orderId, int userId, string status);
        Task<List<Order>> GetAllOrdersAsync(string? status = null);
        Task<(Order? Order, List<OrderItem> Items)> GetOrderByIdAsync(int orderId);
        Task<bool> UpdateOrderStatusAdminAsync(int orderId, string status);
        Task<bool> DeleteOrderAsync(int orderId);
    }
}
