using System;
using System.Collections.Generic;
using System.Text;

namespace ECommerce.Application.Interfaces.Repositories
{
    public interface IPaymentRepository
    {
        Task<Payment?> GetBySessionIdAsync(string sessionId);      

        Task<List<Payment>> GetPendingByOrderAsync(int orderId);
        Task<Payment?> GetPaidByOrderAsync(int orderId);
        Task AddAsync(Payment payment);
    }
}
