using FastFoodApi.Models;
using FluentValidation;

namespace FastFoodApi.Validators
{
    public class FoodItemValidator : AbstractValidator<FoodItem>
    {
        public FoodItemValidator()
        {
            RuleFor(x => x.Name)
                .NotEmpty().WithMessage("Food name is required")
                .MaximumLength(200).WithMessage("Food name must not exceed 200 characters");

            RuleFor(x => x.Price)
                .GreaterThan(0).WithMessage("Price must be greater than 0")
                .LessThanOrEqualTo(9999.99m).WithMessage("Price is too large");

            RuleFor(x => x.Description)
                .MaximumLength(1000).WithMessage("Description must not exceed 1000 characters");

            RuleFor(x => x.ImageUrl)
                .Must(url => string.IsNullOrEmpty(url) || Uri.TryCreate(url, UriKind.Absolute, out _))
                .WithMessage("Image URL must be a valid URL");
        }
    }
}
