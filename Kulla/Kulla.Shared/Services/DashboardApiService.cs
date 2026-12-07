using Kulla.Application.DTOs.Dashboard;
using Kulla.Application.DTOs.General;

namespace Kulla.Shared.Services;

public sealed class DashboardApiService
{
    private readonly ApiService _api;

    public DashboardApiService(ApiService api)
        => _api = api;

    public async Task<List<DashboardWidgetDto>> GetWidgetsAsync()
        => await _api.GetFromJsonAsync<List<DashboardWidgetDto>>(
               "api/dashboard/widgets",
               unwrap: true)
           ?? new List<DashboardWidgetDto>();
}
