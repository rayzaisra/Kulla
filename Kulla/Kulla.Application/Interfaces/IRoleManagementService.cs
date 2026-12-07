using Kulla.Application.DTOs.General;
using Kulla.Application.DTOs.Role;

namespace Kulla.Application.Interfaces;

public interface IRoleManagementService
{
    Task<GeneralListResponseDto<RoleListItemDto>> GetListAsync(DataTableRequestDto request);
    Task<RoleEditDto?> GetByIdAsync(string userId);
    Task<BaseGeneralResponse> CreateAsync(RoleEditDto dto);
    Task<BaseGeneralResponse> UpdateAsync(string userId, RoleEditDto dto);
    Task<BaseGeneralResponse> DeleteAsync(string userId);
}
