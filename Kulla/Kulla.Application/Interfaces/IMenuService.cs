using Kulla.Application.DTOs.Menu;

namespace Kulla.Application.Interfaces;

public interface IMenuService
{
    Task<List<MenuItemDto>> GetMenuTreeByGroupIdAsync(string groupId);
}
