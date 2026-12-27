using Microsoft.EntityFrameworkCore;
using System.Security.Cryptography;
using System.Text;
using Todo.Application.Interfaces.Repositories;
using Todo.Domain.Entities;
using Todo.Models.Data;

namespace Todo.Infrastructure.Persistence.Repositories
{
    public class BlacklistedTokenRepository : IBlacklistedTokenRepository
    {
        private readonly ApplicationDbContext _context;

        public BlacklistedTokenRepository(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task AddAsync(BlacklistedToken entity)
        {
            entity.CreatedOn ??= DateTime.UtcNow;
            entity.CreatedBy ??= "";
            entity.Token = Hash(entity.Token);
            await _context.BlacklistedTokens.AddAsync(entity);
            await _context.SaveChangesAsync();
        }

        public async Task<bool> IsBlacklistedAsync(string token)
        {
            var hash = Hash(token);
            return await _context.BlacklistedTokens
                .AnyAsync(t => t.Token == hash && t.ExpiresAt > DateTime.UtcNow);
        }

        public async Task ClearExpiredAsync()
        {
            var expired = await _context.BlacklistedTokens
                .Where(t => t.ExpiresAt <= DateTime.UtcNow)
                .ToListAsync();
            _context.BlacklistedTokens.RemoveRange(expired);
            await _context.SaveChangesAsync();
        }

        // Only a SHA-256 of the token is stored: fixed length, and no usable token at rest.
        private static string Hash(string token)
            => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
    }
}
