using ECommerce.Application.Common.Models;
using ECommerce.Application.DTOs.Products;
using ECommerce.Application.Interfaces.Repositories;
using ECommerce.Domain.Entities;
using ECommerce.Domain.Enums;
using ECommerce.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq.Expressions;
using System.Text;


namespace ECommerce.Infrastructure.Repositories;

public class PaymentRepository(ApplicationDbContext context) : IPaymentRepository
{
    public async Task<Payment?> GetBySessionIdAsync(string sessionId)
    {
        return await context.Payments
            .Include(p => p.Order)
                .ThenInclude(o => o.Items)
            .FirstOrDefaultAsync(p => p.ProviderSessionId == sessionId);
    }

    public async Task<List<Payment>> GetPendingByOrderAsync(int orderId)
    {
        return await context.Payments
            .Where(p => p.OrderId == orderId && p.Status == PaymentStatus.Pending)
            .ToListAsync();
    }

    public async Task<Payment?> GetPaidByOrderAsync(int orderId)
    {
        return await context.Payments
            .FirstOrDefaultAsync(p => p.OrderId == orderId && p.Status == PaymentStatus.Paid);
    }

    public async Task AddAsync(Payment payment)
    {
        await context.Payments.AddAsync(payment);
    }
}
