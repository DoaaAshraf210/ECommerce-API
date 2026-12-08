using ECommerce.Application.DTOs.Reviews;
using FluentValidation;

namespace ECommerce.Application.Validators.Reviews;

public class AdminReviewQueryParamsValidator : AbstractValidator<AdminReviewQueryParams>
{
    public AdminReviewQueryParamsValidator()
    {
        RuleFor(x => x.PageNumber)
            .InclusiveBetween(1, 10000);

        RuleFor(x => x.PageSize)
            .InclusiveBetween(1, 50);

        RuleFor(x => x.Search)
            .MaximumLength(100)
            .WithMessage("Search must not exceed 100 characters.");

        RuleFor(x => x.Rating)
            .InclusiveBetween(1, 5)
            .When(x => x.Rating.HasValue)
            .WithMessage("Rating must be between 1 and 5.");
    }
}