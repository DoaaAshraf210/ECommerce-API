using System;
using System.Collections.Generic;
using System.Text;

namespace ECommerce.Application.Interfaces
{

    public interface IAppLinks
    {
        string ConfirmEmail(Guid userId, string token);
        string ResetPassword(string email, string token);
        string Order(int orderId);
    }
}
