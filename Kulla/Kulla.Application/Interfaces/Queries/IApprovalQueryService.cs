using Kulla.Application.DTOs.Approval;
using Kulla.Application.DTOs.General;

namespace Kulla.Application.Interfaces.Queries;

public interface IApprovalQueryService
{
    Task<GeneralListResponseDto<UserApprovalListItemDto>> GetPendingUsersAsync(
        DataTableRequestDto request,
        CancellationToken cancellationToken = default);

    Task<GeneralListResponseDto<GroupApprovalListItemDto>> GetPendingGroupsAsync(
        DataTableRequestDto request,
        CancellationToken cancellationToken = default);

    Task<GeneralListResponseDto<RoleApprovalListItemDto>> GetPendingRolesAsync(
        DataTableRequestDto request,
        CancellationToken cancellationToken = default);

    Task<GeneralListResponseDto<MenuApprovalListItemDto>> GetPendingMenusAsync(
        DataTableRequestDto request,
        CancellationToken cancellationToken = default);
}
