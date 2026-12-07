using Kulla.Application.DTOs.Auth;
using Kulla.Application.Interfaces.Queries;
using Kulla.Domain.Entities;
using Kulla.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Kulla.Infrastructure.Queries;

public class ModuleQueryService : IModuleQueryService
{
    private const string AdministratorGroupId = "00";

    private readonly KullaDbContext _context;

    public ModuleQueryService(KullaDbContext context) => _context = context;

    public async Task<List<WorkspaceModuleDto>> GetModulesForUserAsync(string userId, CancellationToken cancellationToken = default)
    {
        var groupIds = await _context.um_user_group
            .Where(ug => ug.user_id == userId && ug.isActive && !ug.isDeleted)
            .Where(ug => ug.user_id == userId && ug.isActive == true && ug.isDeleted != true)
            .ToListAsync(cancellationToken);

        var modules = await (from gm in _context.um_group_module
                             join m in _context.um_module on gm.module_id equals m.module_id
                             where groupIds.Contains(gm.group_id)
                                  && m.isActive == true && m.isDeleted != true
                             orderby m.order
                             select new WorkspaceModuleDto
                             {
                                 ModuleId = m.module_id,
                                 ModuleCode = m.module_code,
                                 ModuleName = m.module_name,
                                 ModuleIcon = m.module_icon,
                                 ModuleUrl = m.module_url,
                                 Order = m.order,
                             })
            .ToListAsync(cancellationToken);

        // WSP-003: modul SET eksklusif untuk super-admin (group_id = 00).
        if (groupIds.Contains(AdministratorGroupId)
            && !modules.Any(m => m.ModuleCode == "SET"))
        {
            modules.Add(new WorkspaceModuleDto
            {
                ModuleId = "mod-set",
                ModuleCode = "SET",
                ModuleName = "Setting",
                ModuleIcon = "Settings",
                ModuleUrl = "/setting/dashboard",
                Order = 10,
            });
        }

        return modules
            .OrderBy(m => m.Order)
            .ToList();
    }
}
