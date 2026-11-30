using System;
using System.Collections.Generic;
using System.Text;

namespace ECommerce.Application.Common.Exceptions
{
    public class EmailNotConfirmedException : Exception
    {
        public EmailNotConfirmedException()
            : base("Please confirm your email address before placing an order.") { }
    }
}
