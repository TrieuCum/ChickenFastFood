namespace FastFoodApi.Models {
    public record RegisterRequest(string Username, string Password, string FullName, string Email);
    public record LoginRequest(string Username, string Password);
    public record OrderItemRequest(int FoodItemId, int Quantity, decimal UnitPrice);
    public record OrderRequest(decimal Total, List<OrderItemRequest> Items);
    public record UpdateUserRequest(string? FullName, string? Email, string? AvatarUrl);
    public record ComboItemDto(int ComboId, int FoodItemId, int Quantity, string? FoodName, decimal? FoodPrice);
}
