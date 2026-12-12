using ECommerce.Application.Interfaces;
using ECommerce.Application.Interfaces.Repositories;
using ECommerce.Application.Payments;
using ECommerce.Application.Services;
using ECommerce.Infrastructure.Caching;
using ECommerce.Infrastructure.Caching;
using ECommerce.Infrastructure.Email;
using ECommerce.Infrastructure.Identity;
using ECommerce.Infrastructure.Payments;
using ECommerce.Infrastructure.Persistence;
using ECommerce.Infrastructure.Persistence;
using ECommerce.Infrastructure.Queries;
using ECommerce.Infrastructure.Repositories;
using ECommerce.Infrastructure.Storage;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Collections.Generic;
using System.Text;
namespace ECommerce.Infrastructure
{
    public static class DependencyInjection
    {
        public static IServiceCollection AddInfrastructure(
        this IServiceCollection services, IConfiguration configuration)
        {
            services.AddDbContext<ApplicationDbContext>(options =>
                options.UseSqlServer(configuration.GetConnectionString("DefaultConnection")));


            services.AddScoped(typeof(IGenericRepository<>), typeof(GenericRepository<>));
            services.AddScoped<IProductRepository, ProductRepository>();
            services.AddScoped<ICategoryRepository, CategoryRepository>();
            services.AddScoped<IBrandRepository, BrandRepository>();
            services.AddScoped<ICartRepository, CartRepository>();
            services.AddScoped<IOrderRepository, OrderRepository>();
            services.AddScoped<IUnitOfWork, UnitOfWork>();

            services.AddIdentityCore<ApplicationUser>(options =>
            {
                options.User.RequireUniqueEmail = true;

                options.Password.RequiredLength = 8;
                options.Password.RequireDigit = true;
                options.Password.RequireUppercase = true;
                options.Password.RequireLowercase = true;
                options.Password.RequireNonAlphanumeric = false;
                options.Lockout.AllowedForNewUsers = true;
                options.Lockout.MaxFailedAccessAttempts = 5;
                options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
            })
            .AddRoles<IdentityRole<Guid>>()
            .AddEntityFrameworkStores<ApplicationDbContext>().AddDefaultTokenProviders();


            services.Configure<JwtSettings>(configuration.GetSection("Jwt"));
            services.AddScoped<IJwtTokenGenerator, JwtTokenGenerator>();
            services.AddScoped<IAuthService, AuthService>();



            services.Configure<DataProtectionTokenProviderOptions>(o =>
            o.TokenLifespan = TimeSpan.FromHours(1));

            services.Configure<AppSettings>(configuration.GetSection("App"));
            services.Configure<EmailSettings>(configuration.GetSection("Email"));

            if (string.IsNullOrWhiteSpace(configuration["Email:Host"]))
                services.AddScoped<IEmailService, LogEmailService>();
            else
                services.AddScoped<IEmailService, SmtpEmailService>();





            services.AddHostedService<RefreshTokenCleanupService>();


            services.Configure<GoogleSettings>(configuration.GetSection("Google"));
            services.AddScoped<IGoogleTokenValidator, GoogleTokenValidator>();
            var redis = configuration.GetConnectionString("Redis");

            if (!string.IsNullOrWhiteSpace(redis))
            {
                services.AddStackExchangeRedisCache(options =>
                {
                    options.Configuration = redis;
                    options.InstanceName = "ecommerce:v2:";
                });
            }

            services.AddHybridCache();
            services.AddSingleton<ICacheService, HybridCacheService>();
            services.AddScoped<IDashboardQueries, DashboardQueries>();
            services.AddScoped<IUserAdminService, UserAdminService>();
            services.Configure<StorageSettings>(configuration.GetSection("Storage"));
            services.AddSingleton<IFileStorage, LocalFileStorage>();
            services.Configure<StorageSettings>(configuration.GetSection("Storage"));
            services.AddSingleton<IFileStorage, LocalFileStorage>();
            services.AddHealthChecks()
                .AddDbContextCheck<ApplicationDbContext>("database", tags: new[] { "ready" })
                .AddCheck<CacheHealthCheck>("cache", tags: new[] { "ready" });
            services.AddScoped<IAccountService, AccountService>();
            services.AddScoped<IAddressRepository, AddressRepository>();
            services.AddScoped<IUserDirectory, UserDirectory>();
            services.AddSingleton<IAppLinks, AppLinks>();
            services.AddSingleton<EmailQueue>();
            services.AddSingleton<IEmailQueue>(sp => sp.GetRequiredService<EmailQueue>());
            services.AddHostedService<EmailSenderService>();
            services.AddScoped<IWishlistRepository, WishlistRepository>();
            services.AddScoped<IReviewRepository, ReviewRepository>();
            services.AddScoped<IPaymentRepository, PaymentRepository>();

            if (!string.IsNullOrWhiteSpace(configuration["Stripe:SecretKey"]))
            {
                services.Configure<StripeSettings>(configuration.GetSection("Stripe"));
                services.AddSingleton<IPaymentGateway, StripePaymentGateway>();
            }
            else
            {
                services.AddSingleton<IPaymentGateway, DisabledPaymentGateway>();
            }

            services.AddHostedService<PaymentReconciliationService>();
            return services;
        }
    }
}
