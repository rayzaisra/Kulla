using Kulla.Application.DTOs.General;
using Kulla.Application.DTOs.Role;

namespace Kulla.Application.Interfaces.Queries;

public interface IRoleQueryService
{
    Task<GeneralListResponseDto<RoleListItemDto>> GetListAsync(
        DataTableRequestDto request,
        CancellationToken cancellationToken = default);
}
