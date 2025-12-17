using System.ComponentModel.DataAnnotations;
namespace FastFoodApi.Models {
    public class OrderItem {
        public int Id { get; set; }
        public int OrderId { get; set; }
        public int FoodItemId { get; set; }
        public int Quantity { get; set; }
        public decimal UnitPrice { get; set; }
    }
}
