using ECommerce.Application.Interfaces.Repositories;
using ECommerce.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Text;

namespace ECommerce.Application.Common
{
    internal static class OrderStockRestorer
    {
        public static async Task RestoreAsync(IUnitOfWork uow, Order order)
        {
            var ids = order.Items.Select(i => i.ProductId).Distinct().ToList();
            var products = (await uow.Products.GetByIdsAsync(ids)).ToDictionary(p => p.Id);

            foreach (var item in order.Items)
                if (products.TryGetValue(item.ProductId, out var product))
                    product.StockQuantity += item.Quantity;
        }
    }
}
