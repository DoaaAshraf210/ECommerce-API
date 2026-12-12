using ECommerce.Application.Interfaces;
using Microsoft.Extensions.Options;
using System;
using System.Collections.Generic;
using System.Text;

namespace ECommerce.Infrastructure.Identity
{
    public class AppLinks : IAppLinks
    {
        private readonly string _baseUrl;

        public AppLinks(IOptions<AppSettings> options)
            => _baseUrl = options.Value.FrontendBaseUrl.TrimEnd('/');

        public string ConfirmEmail(Guid userId, string token)
            => $"{_baseUrl}/confirm-email?userId={userId}&token={token}";

        public string ResetPassword(string email, string token)
            => $"{_baseUrl}/reset-password?email={Uri.EscapeDataString(email)}&token={token}";
        public string PaymentSuccess(int orderId)
            => $"{_baseUrl}/payment/success?orderId={orderId}";

        public string PaymentCancelled(int orderId)
            => $"{_baseUrl}/payment/cancelled?orderId={orderId}";
        public string Order(int orderId) => $"{_baseUrl}/orders/{orderId}";
    }
}
