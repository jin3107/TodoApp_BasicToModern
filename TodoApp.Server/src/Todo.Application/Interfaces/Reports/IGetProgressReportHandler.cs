using MayNghien.Infrastructures.Models.Responses;
using Todo.DTOs.Requests;
using Todo.DTOs.Responses;

namespace Todo.Application.Interfaces.Reports
{
    public interface IGetProgressReportHandler
    {
        /// <summary>Report scoped to the current user. SuperAdmin gets all items.</summary>
        Task<AppResponse<TodoItemReportResponse>> HandleAsync(TodoItemReportRequest request);

        /// <summary>Report over all items, for background jobs and snapshots.</summary>
        Task<AppResponse<TodoItemReportResponse>> HandleSystemWideAsync(TodoItemReportRequest request);
    }
}
