using System.ComponentModel.DataAnnotations;
namespace FastFoodApi.Models {
    public class FoodType {
        public int Id { get; set; }
        [Required] public string Name { get; set; } = null!;
    }
}
