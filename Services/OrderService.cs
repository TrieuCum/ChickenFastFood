using FastFoodApi.Data;
using FastFoodApi.Models;
using Microsoft.EntityFrameworkCore;

namespace FastFoodApi.Services
{
    public class OrderService : IOrderService
    {
        private readonly AppDbContext _dbContext;

        public OrderService(AppDbContext dbContext)
        {
            _dbContext = dbContext;
        }

        public async Task<Order> CreateOrderAsync(int userId, OrderRequest request)
        {
            var order = new Order
            {
                UserId = userId,
                Total = request.Total,
                Status = "Preparing"
            };

            _dbContext.Orders.Add(order);
            await _dbContext.SaveChangesAsync();

            foreach (var item in request.Items)
            {
                _dbContext.OrderItems.Add(new OrderItem
                {
                    OrderId = order.Id,
                    FoodItemId = item.FoodItemId,
                    Quantity = item.Quantity,
                    UnitPrice = item.UnitPrice
                });
            }

            await _dbContext.SaveChangesAsync();
            return order;
        }

        public async Task<List<Order>> GetUserOrdersAsync(int userId)
        {
            return await _dbContext.Orders
                .Where(o => o.UserId == userId)
                .OrderByDescending(o => o.CreatedAt)
                .ToListAsync();
        }

        public async Task<(Order? Order, List<OrderItem> Items)> GetOrderDetailsAsync(int orderId, int userId)
        {
            var order = await _dbContext.Orders.FirstOrDefaultAsync(o => o.Id == orderId && o.UserId == userId);
            if (order == null) return (null, new List<OrderItem>());

            var items = await _dbContext.OrderItems
                .Where(oi => oi.OrderId == orderId)
                .ToListAsync();

            return (order, items);
        }

        public async Task<bool> UpdateOrderStatusAsync(int orderId, int userId, string status)
        {
            var order = await _dbContext.Orders.FirstOrDefaultAsync(o => o.Id == orderId && o.UserId == userId);
            if (order == null) return false;

            if ((order.Status == "Preparing" && status == "Delivering") ||
                (order.Status == "Delivering" && status == "Delivered"))
            {
                order.Status = status;
                await _dbContext.SaveChangesAsync();
                return true;
            }

            return false;
        }

        public async Task<List<Order>> GetAllOrdersAsync(string? status = null)
        {
            try
            {
                var query = _dbContext.Orders.AsQueryable();

                if (!string.IsNullOrEmpty(status))
                    query = query.Where(o => o.Status == status);

                return await query.OrderByDescending(o => o.CreatedAt).ToListAsync();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"OrderService.GetAllOrdersAsync error: {ex.Message}");
                throw;
            }
        }

        public async Task<(Order? Order, List<OrderItem> Items)> GetOrderByIdAsync(int orderId)
        {
            var order = await _dbContext.Orders.FindAsync(orderId);
            if (order == null) return (null, new List<OrderItem>());

            var items = await _dbContext.OrderItems
                .Where(oi => oi.OrderId == orderId)
                .ToListAsync();

            return (order, items);
        }

        public async Task<bool> UpdateOrderStatusAdminAsync(int orderId, string status)
        {
            var order = await _dbContext.Orders.FindAsync(orderId);
            if (order == null) return false;

            order.Status = status;
            await _dbContext.SaveChangesAsync();
            return true;
        }

        public async Task<bool> DeleteOrderAsync(int orderId)
        {
            var order = await _dbContext.Orders.FindAsync(orderId);
            if (order == null) return false;

            var orderItems = await _dbContext.OrderItems.Where(oi => oi.OrderId == orderId).ToListAsync();
            _dbContext.OrderItems.RemoveRange(orderItems);
            _dbContext.Orders.Remove(order);
            await _dbContext.SaveChangesAsync();
            return true;
        }
    }
}
