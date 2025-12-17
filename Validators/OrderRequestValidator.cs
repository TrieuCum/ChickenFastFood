using FastFoodApi.Models;
using FluentValidation;

namespace FastFoodApi.Validators
{
    public class OrderRequestValidator : AbstractValidator<OrderRequest>
    {
        public OrderRequestValidator()
        {
            RuleFor(x => x.Total)
                .GreaterThan(0).WithMessage("Total must be greater than 0")
                .LessThanOrEqualTo(999999.99m).WithMessage("Total is too large");

            RuleFor(x => x.Items)
                .NotEmpty().WithMessage("Order must have at least one item");

            RuleForEach(x => x.Items)
                .SetValidator(new OrderItemRequestValidator());
        }
    }

    public class OrderItemRequestValidator : AbstractValidator<OrderItemRequest>
    {
        public OrderItemRequestValidator()
        {
            RuleFor(x => x.FoodItemId)
                .GreaterThan(0).WithMessage("Food item ID must be valid");

            RuleFor(x => x.Quantity)
                .GreaterThan(0).WithMessage("Quantity must be greater than 0")
                .LessThanOrEqualTo(100).WithMessage("Quantity cannot exceed 100");

            RuleFor(x => x.UnitPrice)
                .GreaterThan(0).WithMessage("Unit price must be greater than 0")
                .LessThanOrEqualTo(9999.99m).WithMessage("Unit price is too large");
        }
    }
}
