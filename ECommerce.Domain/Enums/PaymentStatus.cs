using System;
using System.Collections.Generic;
using System.Text;

namespace ECommerce.Domain.Enums
{
    public enum PaymentStatus { NotRequired = 0, Pending = 1, Paid = 2, Expired = 3, Cancelled = 4, Refunded = 5 }
}
