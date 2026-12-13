using ECommerce.Application.DTOs.Products;
using FluentValidation;

namespace ECommerce.Application.Validators.Products;

public class AdjustStockDtoValidator : AbstractValidator<AdjustStockDto>
{
    public AdjustStockDtoValidator()
    {
        RuleFor(x => x.Delta)
            .NotEqual(0)
            .InclusiveBetween(-100_000, 100_000);

        RuleFor(x => x.Reason)
            .NotEmpty()
            .MaximumLength(200);
    }
}