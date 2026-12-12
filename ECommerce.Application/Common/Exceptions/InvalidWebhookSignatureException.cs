using System;
using System.Collections.Generic;
using System.Text;

namespace ECommerce.Application.Common.Exceptions
{
    public class InvalidWebhookSignatureException : Exception
    {
        public InvalidWebhookSignatureException() : base("Invalid webhook signature.") { }
    }
}
