using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Todo.Application.Implementations.TodoItems;
using Todo.Application.Implementations.TodoLists;
using Todo.Application.Interfaces;
using Todo.Application.Interfaces.Repositories;
using Todo.Domain.Entities;
using Todo.DTOs.Auth;
using Todo.DTOs.Requests;

namespace Todo.Application.Tests.Ownership
{
    public class TodoOwnershipTests
    {
        private readonly Mock<ITodoItemRepository> _items = new();
        private readonly Mock<ITodoListRepository> _lists = new();
        private readonly Mock<IUserService> _userService = new();
        private readonly ServiceProvider _provider;

        private readonly TodoItem _item = new() { Id = Guid.NewGuid(), Title = "Task", CreatedBy = "owner" };
        private readonly TodoList _list = new() { Id = Guid.NewGuid(), Name = "List", CreatedBy = "owner" };

        public TodoOwnershipTests()
        {
            _items.Setup(r => r.GetByIdAsync(_item.Id)).ReturnsAsync(_item);
            _lists.Setup(r => r.GetByIdAsync(_list.Id)).ReturnsAsync(_list);

            var services = new ServiceCollection();
            services.AddSingleton(typeof(ILogger<>), typeof(NullLogger<>));
            services.AddSingleton(_items.Object);
            services.AddSingleton(_lists.Object);
            services.AddSingleton(_userService.Object);
            services.AddTransient<GetTodoItemByIdHandler>();
            services.AddTransient<GetTodoListByIdHandler>();
            services.AddTransient<CreateTodoItemHandler>();
            _provider = services.BuildServiceProvider();
        }

        [Theory]
        [InlineData("owner", "User", true)]
        [InlineData("intruder", "User", false)]
        [InlineData("admin", "SuperAdmin", true)]
        public async Task GetItemById_IsLimitedToOwnerAndSuperAdmin(string userId, string role, bool allowed)
        {
            SignInAs(userId, role);

            var result = await _provider.GetRequiredService<GetTodoItemByIdHandler>().HandleAsync(_item.Id);

            Assert.Equal(allowed, result.IsSuccess);
            Assert.Equal(allowed, result.Data != null);
        }

        [Theory]
        [InlineData("owner", "User", true)]
        [InlineData("intruder", "User", false)]
        [InlineData("admin", "SuperAdmin", true)]
        public async Task GetListById_IsLimitedToOwnerAndSuperAdmin(string userId, string role, bool allowed)
        {
            SignInAs(userId, role);

            var result = await _provider.GetRequiredService<GetTodoListByIdHandler>().HandleAsync(_list.Id);

            Assert.Equal(allowed, result.IsSuccess);
            Assert.Equal(allowed, result.Data != null);
        }

        [Theory]
        [InlineData("owner", "User", true)]
        [InlineData("intruder", "User", false)]
        [InlineData("admin", "SuperAdmin", true)]
        public async Task CreateItem_InAList_IsLimitedToListOwnerAndSuperAdmin(string userId, string role, bool allowed)
        {
            SignInAs(userId, role);

            Assert.Equal(allowed, await CreateItemAsync(_list.Id));

            VerifyItemsAdded(allowed ? Times.Once() : Times.Never());
        }

        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public async Task CreateItem_InAMissingOrDeletedList_IsRejected(bool deleted)
        {
            SignInAs("owner", "User");
            _list.IsDeleted = deleted;

            Assert.False(await CreateItemAsync(deleted ? _list.Id : Guid.NewGuid()));

            VerifyItemsAdded(Times.Never());
        }

        [Fact]
        public async Task CreateItem_WithoutAList_IsAccepted()
        {
            SignInAs("owner", "User");

            Assert.True(await CreateItemAsync(null));

            VerifyItemsAdded(Times.Once());
        }

        private void SignInAs(string userId, string role)
            => _userService.Setup(s => s.GetCurrentUserAsync())
                .ReturnsAsync(new CurrentUserDto { Id = userId, Email = $"{userId}@test.com", Roles = new List<string> { role } });

        private async Task<bool> CreateItemAsync(Guid? listId)
        {
            var result = await _provider.GetRequiredService<CreateTodoItemHandler>()
                .HandleAsync(new TodoItemRequest { Title = "Task", TodoListId = listId });
            return result.IsSuccess;
        }

        private void VerifyItemsAdded(Times times)
            => _items.Verify(r => r.AddAsync(It.IsAny<TodoItem>()), times);
    }
}
