using Kulla.Application.DTOs.Menu;

namespace Kulla.Shared.Services;

public class MenuService
{
    private readonly ApiService _api;

    public MenuService(ApiService api) => _api = api;

    public async Task<List<MenuItemDto>> GetUserMenuAsync()
    {
        try
        {
            return await _api.GetFromJsonAsync<List<MenuItemDto>>("api/menu", unwrap: true) ?? new List<MenuItemDto>();
        }
        catch
        {
            return new List<MenuItemDto>();
        }
    }
}
