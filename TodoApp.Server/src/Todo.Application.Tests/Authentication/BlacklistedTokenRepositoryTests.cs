using Microsoft.EntityFrameworkCore;
using Todo.Domain.Entities;
using Todo.Infrastructure.Persistence.Repositories;
using Todo.Models.Data;

namespace Todo.Application.Tests.Authentication
{
    public class BlacklistedTokenRepositoryTests
    {
        // Longer than the Token column (500), as real access tokens can be.
        private static readonly string LongToken = new('a', 600);

        private readonly ApplicationDbContext _context = new(
            new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .Options);

        [Fact]
        public async Task AddAsync_LongToken_StoresAValueThatFitsTheColumn()
        {
            var repository = new BlacklistedTokenRepository(_context);

            await repository.AddAsync(Entry(LongToken));

            var stored = (await _context.BlacklistedTokens.SingleAsync()).Token;
            Assert.True(stored.Length <= 500, $"Stored {stored.Length} characters.");
        }

        [Fact]
        public async Task IsBlacklistedAsync_MatchesOnlyTheTokenThatWasAdded()
        {
            var repository = new BlacklistedTokenRepository(_context);

            await repository.AddAsync(Entry(LongToken));

            Assert.True(await repository.IsBlacklistedAsync(LongToken));
            Assert.False(await repository.IsBlacklistedAsync(LongToken + "b"));
        }

        private static BlacklistedToken Entry(string token)
            => new() { Token = token, ExpiresAt = DateTime.UtcNow.AddMinutes(5) };
    }
}
