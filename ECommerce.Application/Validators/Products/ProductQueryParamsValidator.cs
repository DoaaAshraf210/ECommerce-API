using ECommerce.Application.DTOs.Products;
using FluentValidation;
using System;
using System.Collections.Generic;
using System.Text;

namespace ECommerce.Application.Validators.Products
{
    public class ProductQueryParamsValidator : AbstractValidator<ProductQueryParams>
    {

        public ProductQueryParamsValidator()
        {
            RuleFor(x => x.Search)
             .MaximumLength(100)
             .WithMessage("Search term cannot exceed 100 characters.");

            RuleFor(x => x.PageNumber)
                .InclusiveBetween(1, 10000)
                .WithMessage("Page number must be between 1 and 10000.");

            RuleFor(x => x.PageSize)
                .InclusiveBetween(1, 50)
                .WithMessage("Page size must be between 1 and 50.");
            RuleFor(x => x.MinPrice).InclusiveBetween(0m, 10_000_000m);
            RuleFor(x => x.MaxPrice).InclusiveBetween(0m, 10_000_000m);
            RuleFor(x => x)
                .Must(x => !x.MinPrice.HasValue || !x.MaxPrice.HasValue || x.MinPrice <= x.MaxPrice)
                .WithMessage("MinPrice must be less than or equal to MaxPrice.");
            RuleFor(x => x.Sort).IsInEnum();
        }


    }
}