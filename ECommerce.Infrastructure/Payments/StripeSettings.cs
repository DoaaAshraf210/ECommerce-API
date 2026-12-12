using System;
using System.Collections.Generic;
using System.Text;

namespace ECommerce.Infrastructure.Payments
{
    public class StripeSettings
    {
        public string SecretKey { get; set; } = "";
        public string WebhookSecret { get; set; } = "";
        public string Currency { get; set; } = "egp";
    }
}
