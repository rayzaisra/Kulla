using Kulla.Domain.Entities;
using Kulla.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Kulla.Infrastructure.Data;

/// <summary>
/// P2-06: seed master 10 modul Workspace (WSP-002).
/// Modul SET di-seed ke um_module tetapi TIDAK PERNAH dipetakan
/// ke um_group_module (WSP-003) - akses SET hanya via group_id = 00.
/// </summary>
public static class ModuleSeeder
{
    private static readonly (string ModuleId, string Code, string Name, string Icon, string Url, int Order)[] Modules =
    [
        ("mod-sls",  "SLS",  "Sales",          "Storefront",         "/sls/dashboard",    1),
        ("mod-prc",  "PRC",  "Procurement",    "LocalShipping",      "/prc/dashboard",    2),
        ("mod-mfg",  "MFG",  "Manufacturing",  "Factory",            "/mfg/dashboard",    3),
        ("mod-qms",  "QMS",  "Quality",        "Verified",           "/qms/dashboard",    4),
        ("mod-dlv",  "DLV",  "Delivery",       "LocalPostOffice",    "/dlv/dashboard",    5),
        ("mod-fin",  "FIN",  "Finance",        "Payments",           "/fin/dashboard",    6),
        ("mod-hris", "HRIS", "Human Resource", "Badge",              "/hris/dashboard",   7),
        ("mod-doc",  "DOC",  "Document",       "Description",        "/doc/dashboard",    8),
        ("mod-adm",  "ADM",  "Administration", "AdminPanelSettings", "/adm/dashboard",    9),
        ("mod-set",  "SET",  "Setting",        "Settings",           "/setting/dashboard", 10),
    ];

    public static async Task SeedAsync(KullaDbContext context, CancellationToken cancellationToken = default)
    {
        var now = DateTime.Now;

        foreach (var m in Modules)
        {
            if (await context.um_module.AnyAsync(e => e.module_id == m.ModuleId, cancellationToken))
            {
                continue;
            }

            await context.um_module.AddAsync(new um_module
            {
                module_id = m.ModuleId,
                module_code = m.Code,
                module_name = m.Name,
                module_icon = m.Icon,
                module_url = m.Url,
                order = m.Order,
                statusApproval = Const.StatusApproval.APPROVED,
                isActive = true,
                isDeleted = false,
                isLocked = false,
                isDefault = false,
                createdBy = "system",
                createdDate = now,
            }, cancellationToken);
        }

        await context.SaveChangesAsync(cancellationToken);
    }
}
