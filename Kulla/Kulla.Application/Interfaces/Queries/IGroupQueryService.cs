using Kulla.Application.DTOs.General;
using Kulla.Application.DTOs.Group;

namespace Kulla.Application.Interfaces.Queries;

public interface IGroupQueryService
{
    Task<GeneralListResponseDto<GroupListItemDto>> GetListAsync(
        DataTableRequestDto request,
        CancellationToken cancellationToken = default);
}
