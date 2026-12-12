using ECommerce.Application.Common.Models;
using ECommerce.Application.Interfaces.Repositories;
using ECommerce.Domain.Entities;
using ECommerce.Domain.Enums;
using ECommerce.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Text;

namespace ECommerce.Infrastructure.Repositories
{
    public class OrderRepository : GenericRepository<Order>, IOrderRepository
    {
        public OrderRepository(ApplicationDbContext context) : base(context) { }

        public async Task<Order?> GetByIdWithItemsAsync(int id)
            => await _set.Include(o => o.Items).FirstOrDefaultAsync(o => o.Id == id);

        public async Task<PagedResult<Order>> GetPagedAsync(
            int pageNumber, int pageSize, Guid? userId, OrderStatus? status)
        {
            var query = _set.AsNoTracking().Include(o => o.Items).AsQueryable();

            if (userId.HasValue)
                query = query.Where(o => o.UserId == userId.Value);

            if (status.HasValue)
                query = query.Where(o => o.Status == status.Value);

            var totalCount = await query.CountAsync();

            var items = await query
                .OrderByDescending(o => o.CreatedAt)
                .ThenByDescending(o => o.Id)
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            return new PagedResult<Order>(items, totalCount, pageNumber, pageSize);

        }
        public Task<Order?> GetForPaymentAsync(int id)
    => _set.Include(o => o.Items).FirstOrDefaultAsync(o => o.Id == id);

        public Task<List<int>> GetStaleUnpaidCardOrderIdsAsync(DateTime beforeUtc, int take)
            => _set.AsNoTracking()
                .Where(o => o.PaymentMethod == PaymentMethod.Card
                            && o.Status == OrderStatus.Pending
                            && o.PaymentStatus != PaymentStatus.Paid
                            && o.CreatedAt < beforeUtc)
                .OrderBy(o => o.Id).Select(o => o.Id).Take(take)
                .ToListAsync();


        public Task<List<OrderStatusHistory>> GetHistoryAsync(int orderId)
    => _context.Set<OrderStatusHistory>().AsNoTracking()
        .Where(h => h.OrderId == orderId)
        .OrderBy(h => h.ChangedAtUtc).ThenBy(h => h.Id)
        .ToListAsync();

        public Task<List<OrderExportRow>> GetForExportAsync(
    OrderStatus? status, DateTime fromUtc, DateTime toUtc, int take)
        {
            var query = _set.AsNoTracking().Where(o => o.CreatedAt >= fromUtc && o.CreatedAt < toUtc);

            if (status.HasValue)
                query = query.Where(o => o.Status == status.Value);

            return query
                .OrderByDescending(o => o.CreatedAt).ThenByDescending(o => o.Id)
                .Take(take)
                .Select(o => new OrderExportRow(
                    o.OrderNumber, o.CreatedAt, o.Status, o.PaymentMethod, o.PaymentStatus,
                    o.Items.Sum(i => i.Quantity), o.TotalAmount,
                    o.ShippingAddress.FullName, o.ShippingAddress.Phone, o.ShippingAddress.City,
                    o.ShippingAddress.Street, o.ShippingAddress.PostalCode))
                .ToListAsync();
        }
    }
}