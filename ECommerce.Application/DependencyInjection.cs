using ECommerce.Application.Interfaces;
using ECommerce.Application.Services;
using ECommerce.Application.Validators.Brands;
using ECommerce.Application.Validators.Categories;
using ECommerce.Application.Validators.Products;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Collections.Generic;
using System.Text;

namespace ECommerce.Application
{
    public static class DependencyInjection
    {
        public static IServiceCollection AddApplication(this IServiceCollection services)
        {
            services.AddScoped<IProductService, ProductService>();
            services.AddScoped<ICategoryService, CategoryService>();
            services.AddScoped<IBrandService, BrandService>();
            services.AddScoped<ICartService, CartService>();
            services.AddScoped<IOrderService, OrderService>();
            services.AddValidatorsFromAssemblyContaining<CreateProductDtoValidator>();
            services.AddScoped<IDashboardService, DashboardService>();
            services.AddScoped<IProductImageService, ProductImageService>();
            services.AddScoped<IAddressService, AddressService>();
            services.AddScoped<IAddressService, AddressService>();
            services.AddScoped<IWishlistService, WishlistService>();
            services.AddScoped<IReviewService, ReviewService>();
            services.AddScoped<IPaymentService, PaymentService>();
            services.AddScoped<IOrderExportService, OrderExportService>();
            return services;
        }
    }
}
