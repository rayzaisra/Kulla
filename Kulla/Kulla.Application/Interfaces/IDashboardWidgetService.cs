using Kulla.Application.DTOs.Dashboard;

namespace Kulla.Application.Interfaces;

public interface IDashboardWidgetService
{
    Task<List<DashboardWidgetDto>> GetForCurrentUserAsync(CancellationToken cancellationToken = default);
}
