using ECommerce.Application.Common.Models;
using ECommerce.Application.Interfaces;
using ECommerce.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Text;

namespace ECommerce.Infrastructure.Identity
{
    public class UserDirectory : IUserDirectory
    {
        private readonly ApplicationDbContext _db;
        public UserDirectory(ApplicationDbContext db) => _db = db;

        public Task<UserContact?> GetContactAsync(Guid userId, CancellationToken ct = default)
            => _db.Users.AsNoTracking()
                .Where(u => u.Id == userId)
                .Select(u => new UserContact(u.Id, u.FullName, u.Email ?? "", u.EmailConfirmed))
                .FirstOrDefaultAsync(ct);

      
    }
}
