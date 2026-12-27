using MayNghien.Infrastructures.Models.Responses;
using Microsoft.Extensions.Logging;
using Todo.DTOs.Requests;
using Todo.DTOs.Responses;
using Todo.Application.Interfaces;
using Todo.Application.Interfaces.Cache;
using Todo.Application.Interfaces.Reports;

namespace Todo.Application.Implementations.Reports
{
    public class CachedGetProgressReportHandler : IGetProgressReportHandler
    {
        private readonly IProgressReportBuilder _builder;
        private readonly IUserService _userService;
        private readonly ICacheService _cacheService;
        private readonly ILogger<CachedGetProgressReportHandler> _logger;
        private const string PREFIX = "report:progress:";
        private readonly TimeSpan _expiration = TimeSpan.FromMinutes(30);

        public CachedGetProgressReportHandler(IProgressReportBuilder builder, IUserService userService, ICacheService cacheService, ILogger<CachedGetProgressReportHandler> logger)
        {
            _builder = builder;
            _userService = userService;
            _cacheService = cacheService;
            _logger = logger;
        }

        public async Task<AppResponse<TodoItemReportResponse>> HandleAsync(TodoItemReportRequest request)
        {
            var result = new AppResponse<TodoItemReportResponse>();
            try
            {
                var user = await _userService.GetCurrentUserAsync();
                if (user == null)
                    return result.BuildError("Unauthorized.");

                var ownerId = user.Roles.Contains("SuperAdmin") ? null : user.Id;
                return await GetOrBuildAsync(request, ownerId);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting progress report");
                return result.BuildError("An unexpected error occurred while getting the report.");
            }
        }

        public Task<AppResponse<TodoItemReportResponse>> HandleSystemWideAsync(TodoItemReportRequest request)
            => GetOrBuildAsync(request, ownerId: null);

        private async Task<AppResponse<TodoItemReportResponse>> GetOrBuildAsync(TodoItemReportRequest request, string? ownerId)
        {
            var result = new AppResponse<TodoItemReportResponse>();
            try
            {
                var cacheKey = GenerateCacheKey(request, ownerId);
                var cached = await _cacheService.GetAsync<AppResponse<TodoItemReportResponse>>(cacheKey);
                if (cached != null)
                {
                    _logger.LogInformation("Cache HIT: {CacheKey}", cacheKey);
                    return cached;
                }

                _logger.LogWarning("Cache MISS: {CacheKey}", cacheKey);
                result = await _builder.BuildAsync(request, ownerId);
                if (result.IsSuccess && result.Data != null)
                    await _cacheService.SetAsync(cacheKey, result, _expiration);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting progress report");
                return result.BuildError("An unexpected error occurred while getting the report.");
            }
            return result;
        }

        private string GenerateCacheKey(TodoItemReportRequest request, string? ownerId)
        {
            var start = request.StartDate?.ToString("dd-MM-yyyy") ?? "all";
            var end = request.EndDate?.ToString("dd-MM-yyyy") ?? "all";
            var scope = ownerId == null ? "all" : $"owner:{ownerId}";
            return $"{PREFIX}{scope}:start:{start}:end:{end}";
        }
    }
}
