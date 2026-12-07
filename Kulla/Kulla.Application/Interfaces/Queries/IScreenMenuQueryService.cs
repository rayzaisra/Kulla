using Kulla.Application.DTOs.General;
using Kulla.Application.DTOs.Screen;

namespace Kulla.Application.Interfaces.Queries;

public interface IScreenMenuQueryService
{
    Task<GeneralListResponseDto<ScreenMenuListItemDto>> GetListAsync(
        DataTableRequestDto request,
        CancellationToken cancellationToken = default);

    Task<ScreenMenuEditDto?> GetAsync(string id, CancellationToken cancellationToken = default);
}
