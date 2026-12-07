using Kulla.Application.DTOs.General;
using Kulla.Application.DTOs.Screen;

namespace Kulla.Application.Interfaces;

public interface IScreenMenuEditorService
{
    Task<GeneralListResponseDto<ScreenMenuListItemDto>> GetListAsync(DataTableRequestDto request);
    Task<ScreenMenuEditDto?> GetAsync(string id);
    Task<BaseGeneralResponse> StageAsync(ScreenMenuEditDto dto);
}
