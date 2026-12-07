using Kulla.Application.DTOs.General;
using Kulla.Application.DTOs.User;

namespace Kulla.Application.Interfaces.Queries;

public interface IUserQueryService
{
    Task<GeneralListResponseDto<UserListItemDto>> GetListAsync(
        DataTableRequestDto request,
        CancellationToken cancellationToken = default);

    Task<GeneralListResponseDto<UserFlagDto>> GetUserFlagListAsync(
        DataTableRequestDto request,
        CancellationToken cancellationToken = default);
}
