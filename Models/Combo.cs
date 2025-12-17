using System.ComponentModel.DataAnnotations;
namespace FastFoodApi.Models {
    public class Combo {
        public int Id { get; set; }
        [Required] public string Name { get; set; } = null!;
        public string? Description { get; set; }
        public decimal Price { get; set; }
        public string? ImageUrl { get; set; }
    }
}
