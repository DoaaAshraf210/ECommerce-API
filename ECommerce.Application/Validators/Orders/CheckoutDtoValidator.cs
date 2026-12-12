using ECommerce.Application.DTOs.Orders;
using FluentValidation;
using System;
using System.Collections.Generic;
using System.Text;

namespace ECommerce.Application.Validators.Orders
{
    public class CheckoutDtoValidator : AbstractValidator<CheckoutDto>
    {


        public CheckoutDtoValidator()
        {
           
            RuleFor(x => x)
                    .Must(x => x.AddressId.HasValue ^ (x.ShippingAddress is not null))
                   .WithMessage("Provide either addressId or shippingAddress, not both.");

            RuleFor(x => x.ShippingAddress!)
                .SetValidator(new ShippingAddressDtoValidator())
                .When(x => x.ShippingAddress is not null);
            RuleFor(x => x.PaymentMethod).IsInEnum();




        }
    }
}
       