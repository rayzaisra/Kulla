using Kulla.Application.DTOs.Email;
using Kulla.Application.DTOs.General;

namespace Kulla.Application.Interfaces.Queries;

public interface IEmailProviderQueryService
{
    Task<(List<EmailProviderDto> Data, int TotalCount)> GetListAsync(
        DataTableRequestDto request,
        CancellationToken cancellationToken = default);
}
