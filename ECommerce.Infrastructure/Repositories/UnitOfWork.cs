using ECommerce.Application.Common.Exceptions;
using ECommerce.Application.Interfaces.Repositories;
using ECommerce.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Text;

namespace ECommerce.Infrastructure.Repositories
{
    public class UnitOfWork : IUnitOfWork
    {
        private readonly ApplicationDbContext _context;

        public IProductRepository Products { get; }
        public ICategoryRepository Categories { get; }
        public IBrandRepository Brands { get; }

        public ICartRepository Carts { get; }
        public IOrderRepository Orders { get; }
        public IAddressRepository Addresses { get; }
        public IWishlistRepository Wishlist { get; }
        public IReviewRepository Reviews { get; }
        public IPaymentRepository Payments { get; }
        public UnitOfWork(ApplicationDbContext context,
        IProductRepository products,
        ICategoryRepository categories,
        IBrandRepository brands,
        ICartRepository carts,
        IOrderRepository orders,
        IAddressRepository addresses,
        IWishlistRepository wishlistItems,
        IReviewRepository reviews,
        IPaymentRepository payments)
        {
            _context = context;
            Products = products;
            Categories = categories;
            Brands = brands;
            Carts = carts;
            Orders = orders;
            Addresses = addresses;
            Wishlist = wishlistItems;
            Reviews = reviews;
            Payments = payments;
        }


        public async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
        {
            try
            {
                return await _context.SaveChangesAsync(cancellationToken);
            }
            catch (DbUpdateConcurrencyException)
            {
                throw new ConflictException(
                    "Some items were just updated by another request. Please review and try again.");
            }
            catch (DbUpdateException ex) when (ex.InnerException is Microsoft.Data.SqlClient.SqlException { Number: 2601 or 2627 })
            {
                throw new ConflictException("This record already exists.");
            }
        }
    }
}
