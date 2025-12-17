using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
namespace FastFoodApi.Models {
    public class FoodItem {
        public int Id { get; set; }
        [Required] public string Name { get; set; } = null!;
        public string? Description { get; set; }
        [Column(TypeName = "decimal(18,2)")] public decimal Price { get; set; }
        public int? FoodTypeId { get; set; }
        public FoodType? FoodType { get; set; }
        public string? ImageUrl { get; set; }
    }
}
