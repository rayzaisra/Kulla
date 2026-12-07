using Kulla.Application.DTOs.Auth;

namespace Kulla.Application.Interfaces.Queries;

public interface IModuleQueryService
{
    /// <summary>
    /// P2-08 (WSP-002): modul yang di-map ke grup pengguna via um_group_module.
    /// SET tidak pernah ada di um_group_module (WSP-003) dan hanya disuntik
    /// untuk pengguna grup 00.
    /// </summary>
    Task<List<WorkspaceModuleDto>> GetModulesForUserAsync(string userId, CancellationToken cancellationToken = default);
}
