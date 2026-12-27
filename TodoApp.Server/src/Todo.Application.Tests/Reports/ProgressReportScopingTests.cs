using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Todo.Application.Interfaces;
using Todo.Application.Interfaces.Cache;
using Todo.Application.Interfaces.Reports;
using Todo.Application.Interfaces.Repositories;
using Todo.Domain.Entities;
using Todo.DTOs.Auth;
using Todo.DTOs.Requests;

namespace Todo.Application.Tests.Reports
{
    public class ProgressReportScopingTests
    {
        private static readonly CurrentUserDto UserA = new() { Id = "a", Email = "a@test.com", Roles = new List<string> { "User" } };
        private static readonly CurrentUserDto UserB = new() { Id = "b", Email = "b@test.com", Roles = new List<string> { "User" } };
        private static readonly CurrentUserDto Admin = new() { Id = "admin", Email = "admin@test.com", Roles = new List<string> { "SuperAdmin" } };

        private readonly Mock<ITodoItemRepository> _repository = new();
        private readonly Mock<IUserService> _userService = new();
        private readonly ServiceProvider _provider;

        public ProgressReportScopingTests()
        {
            var items = new List<TodoItem> { OverdueItem("a", "A task"), OverdueItem("b", "B task") };
            _repository.Setup(r => r.GetAllActiveAsync()).ReturnsAsync(items);
            _repository.Setup(r => r.GetActiveByOwnerAsync(It.IsAny<string>()))
                .ReturnsAsync((string ownerId) => items.Where(t => t.CreatedBy == ownerId).ToList());

            var services = new ServiceCollection();
            services.AddApplicationServices();
            services.AddSingleton(typeof(ILogger<>), typeof(NullLogger<>));
            services.AddSingleton(_repository.Object);
            services.AddSingleton(_userService.Object);
            services.AddSingleton<ICacheService, FakeCacheService>();
            _provider = services.BuildServiceProvider();
        }

        [Fact]
        public async Task HandleAsync_RegularUser_ReturnsOnlyOwnData()
        {
            var titles = await TitlesSeenByAsync(UserA);

            Assert.Equal(new[] { "A task" }, titles);
        }

        [Fact]
        public async Task HandleAsync_CachedReport_IsNotSharedBetweenUsers()
        {
            Assert.Equal(new[] { "A task" }, await TitlesSeenByAsync(UserA));
            Assert.Equal(new[] { "B task" }, await TitlesSeenByAsync(UserB));
            Assert.Equal(new[] { "A task" }, await TitlesSeenByAsync(UserA));
        }

        [Fact]
        public async Task HandleAsync_SuperAdmin_SeesAllAndDoesNotShareCacheWithUsers()
        {
            Assert.Equal(new[] { "A task", "B task" }, await TitlesSeenByAsync(Admin));
            Assert.Equal(new[] { "A task" }, await TitlesSeenByAsync(UserA));
        }

        [Fact]
        public async Task HandleAsync_NoCurrentUser_ReturnsErrorEvenWhenCacheIsWarm()
        {
            await TitlesSeenByAsync(Admin);
            SignIn(null);

            var result = await GetReportAsync();

            Assert.False(result.IsSuccess);
            Assert.Null(result.Data);
        }

        [Fact]
        public async Task HandleSystemWideAsync_WithoutCurrentUser_ReportsAllItems()
        {
            await TitlesSeenByAsync(UserA);
            SignIn(null);

            using var scope = _provider.CreateScope();
            var result = await scope.ServiceProvider.GetRequiredService<IGetProgressReportHandler>()
                .HandleSystemWideAsync(new TodoItemReportRequest());

            Assert.True(result.IsSuccess);
            Assert.Equal(2, result.Data!.TotalTasks);
        }

        private async Task<string[]> TitlesSeenByAsync(CurrentUserDto user)
        {
            SignIn(user);
            var result = await GetReportAsync();
            Assert.True(result.IsSuccess);
            Assert.Equal(result.Data!.MostOverdueTasks.Count, result.Data.TotalTasks);
            return result.Data.MostOverdueTasks.Select(t => t.Title).OrderBy(t => t).ToArray();
        }

        private void SignIn(CurrentUserDto? user)
            => _userService.Setup(s => s.GetCurrentUserAsync()).ReturnsAsync(user);

        private async Task<MayNghien.Infrastructures.Models.Responses.AppResponse<DTOs.Responses.TodoItemReportResponse>> GetReportAsync()
        {
            using var scope = _provider.CreateScope();
            return await scope.ServiceProvider.GetRequiredService<IGetProgressReportHandler>()
                .HandleAsync(new TodoItemReportRequest());
        }

        private static TodoItem OverdueItem(string ownerId, string title) => new()
        {
            Id = Guid.NewGuid(),
            Title = title,
            CreatedBy = ownerId,
            CreatedOn = DateTime.UtcNow.AddDays(-5),
            DueDate = DateTime.UtcNow.AddDays(-2)
        };

        // Serializes values like the real cache does, so hits return a copy.
        private sealed class FakeCacheService : ICacheService
        {
            private readonly Dictionary<string, string> _entries = new();

            public Task<T?> GetAsync<T>(string key) where T : class
                => Task.FromResult(_entries.TryGetValue(key, out var json) ? JsonSerializer.Deserialize<T>(json) : null);

            public Task SetAsync<T>(string key, T value, TimeSpan? expiration = null) where T : class
            {
                _entries[key] = JsonSerializer.Serialize(value);
                return Task.CompletedTask;
            }

            public Task RemoveAsync(string key)
            {
                _entries.Remove(key);
                return Task.CompletedTask;
            }

            public Task RemoveByPatternAsync(string pattern)
            {
                _entries.Clear();
                return Task.CompletedTask;
            }

            public Task<bool> ExistsAsync(string key) => Task.FromResult(_entries.ContainsKey(key));
        }
    }
}
