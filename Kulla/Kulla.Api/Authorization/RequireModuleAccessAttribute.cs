using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

using Kulla.Api.Helpers;
using Kulla.Application.DTOs.Auth;
using Kulla.Application.Interfaces.Queries;
using Kulla.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Kulla.Api.Authorization;

/// <summary>
/// P2-09 (WSP-004): otorisasi akses modul Workspace.
/// Modul diambil dari um_group_module untuk grup pengguna;
/// modul SET eksklusif untuk grup 00 (WSP-003).
/// 403 membawa kode stabil: MODULE_ACCESS_DENIED / MODULE_NOT_FOUND.
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = false)]
public sealed class RequireModuleAccessAttribute : Attribute, IAsyncAuthorizationFilter
{
    private readonly string _moduleCode;

    public RequireModuleAccessAttribute(string? moduleCode = null) => _moduleCode = moduleCode;

    public async Task OnAuthorizationAsync(AuthorizationFilterContext context)
    {
        if (context.HttpContext.User.Identity?.IsAuthenticated != true)
        {
            context.Result = new UnauthorizedResult();
            return;
        }

        var userId = context.HttpContext.User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value ?? string.Empty;
        var moduleCode = _moduleCode ?? context.RouteData.Values["moduleCode"]?.ToString() ?? string.Empty;
        var db = context.HttpContext.RequestServices.GetRequiredService<KullaDbContext>();

            .FirstOrDefaultAsync(m => m.module_code == moduleCode && m.isActive == true && m.isDeleted != true, context.HttpContext.RequestAborted);
            .AsNoTracking()
            .FirstOrDefaultAsync(m => m.module_code == _moduleCode && m.isActive && !m.isDeleted, context.HttpContext.RequestAborted);

        if (module == null)
        {
            context.Result = Forbidden(context, "MODULE_NOT_FOUND");
            return;
        }

        var userIds = await db.um_user_group
            .AsNoTracking()
            .Where(ug => ug.user_id == userId && ug.isActive == true && ug.isDeleted != true)
            .Select(ug => ug.group_id)
            .ToListAsync(context.HttpContext.RequestAborted);

        var isSuperAdmin = userIds.Contains("00");
        var hasModule = await db.um_group_module
            .AsNoTracking()
            .AnyAsync(gm => gm.module_id == module.module_id && userIds.Contains(gm.group_id), context.HttpContext.RequestAborted);

        if (hasModule || (isSuperAdmin && moduleCode == "SET"))
        {
            return;
        }

        context.Result = Forbidden(context, "MODULE_ACCESS_DENIED");
    }

    private static ObjectResult Forbidden(AuthorizationFilterContext context, string code)
        => new(ApiResponseFactory.Error<string>(code))
        {
            StatusCode = StatusCodes.Status403Forbidden,
        };
}
