using ECommerce.Application.DTOs.Reviews;
using FluentValidation;

namespace ECommerce.Application.Validators.Reviews;

public class ReviewQueryParamsValidator : AbstractValidator<ReviewQueryParams>
{
    public ReviewQueryParamsValidator()
    {
        RuleFor(x => x.PageNumber)
            .InclusiveBetween(1, 10000);

        RuleFor(x => x.PageSize)
            .InclusiveBetween(1, 50);

        RuleFor(x => x.Sort)
            .IsInEnum();
    }
}