using Microsoft.EntityFrameworkCore;
using Todo.Application.Mapping;
using Todo.Domain.Entities;
using Todo.Infrastructure.Persistence.Repositories;
using Todo.Models.Data;

namespace Todo.Application.Tests.TodoLists
{
    public class TodoListItemCountTests
    {
        private readonly DbContextOptions<ApplicationDbContext> _options =
            new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .Options;
        private readonly Guid _listId = Guid.NewGuid();

        public TodoListItemCountTests()
        {
            using var context = new ApplicationDbContext(_options);
            context.TodoLists.Add(new TodoList { Id = _listId, Name = "List", CreatedBy = "owner" });
            context.TodoItems.AddRange(
                Item(completed: true, deleted: false),
                Item(completed: false, deleted: false),
                Item(completed: true, deleted: true));
            context.SaveChanges();
        }

        [Fact]
        public async Task SearchAsync_CountsTheItemsThatAreNotDeleted()
        {
            using var context = new ApplicationDbContext(_options);

            var page = await new TodoListRepository(context).SearchAsync(x => true, null, 1, 10);

            AssertCounts(page.Items.Single());
        }

        [Fact]
        public async Task GetByIdAsync_CountsTheItemsThatAreNotDeleted()
        {
            using var context = new ApplicationDbContext(_options);

            var list = await new TodoListRepository(context).GetByIdAsync(_listId);

            AssertCounts(list!);
        }

        private TodoItem Item(bool completed, bool deleted) => new()
        {
            Id = Guid.NewGuid(), Title = "Task", CreatedBy = "owner",
            TodoListId = _listId, IsCompleted = completed, IsDeleted = deleted
        };

        private static void AssertCounts(TodoList list)
        {
            var response = TodoListMapper.ToResponse(list);
            Assert.Equal(2, response.TotalItems);
            Assert.Equal(1, response.CompletedItems);
        }
    }
}
