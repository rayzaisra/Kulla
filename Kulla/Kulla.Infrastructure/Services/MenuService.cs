using Kulla.Application.DTOs.Menu;
using Kulla.Application.Interfaces;
using Kulla.Application.Interfaces.Queries;

namespace Kulla.Infrastructure.Services;

public class MenuService : IMenuService
{
    private readonly IMenuQueryService _queryService;

    public MenuService(IMenuQueryService queryService) => _queryService = queryService;

    public Task<List<MenuItemDto>> GetMenuTreeByGroupIdAsync(string groupId)
        => _queryService.GetMenuTreeByGroupIdAsync(groupId);
}
