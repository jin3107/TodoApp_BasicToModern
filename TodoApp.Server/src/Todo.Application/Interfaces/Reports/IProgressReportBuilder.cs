using MayNghien.Infrastructures.Models.Responses;
using Todo.DTOs.Requests;
using Todo.DTOs.Responses;

namespace Todo.Application.Interfaces.Reports
{
    public interface IProgressReportBuilder
    {
        /// <param name="ownerId">Owner whose items are reported, or null for all items.</param>
        Task<AppResponse<TodoItemReportResponse>> BuildAsync(TodoItemReportRequest request, string? ownerId);
    }
}
