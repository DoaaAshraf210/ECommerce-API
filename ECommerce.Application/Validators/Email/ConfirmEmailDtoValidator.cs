using ECommerce.Application.DTOs.Auth;
using FluentValidation;
using System;
using System.Collections.Generic;
using System.Text;

namespace ECommerce.Application.Validators.Email;

public class ConfirmEmailDtoValidator : AbstractValidator<ConfirmEmailDto>
{
    public ConfirmEmailDtoValidator()
    {
        RuleFor(c => c.UserId)
            .NotEqual(Guid.Empty).WithMessage("Invalid user ID.");

        RuleFor(c => c.Token)
            .NotEmpty().WithMessage("Token is required.")
            .MaximumLength(2048).WithMessage("Token is too long.");
    }
}