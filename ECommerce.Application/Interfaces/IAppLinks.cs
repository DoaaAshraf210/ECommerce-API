using ECommerce.Application.Common.Models;
using System;
using System.Collections.Generic;
using System.Text;

namespace ECommerce.Application.Interfaces
{

    public interface IUserDirectory
    {
        Task<UserContact?> GetContactAsync(Guid userId, CancellationToken ct = default);
    }

}
